using System.IO.Enumeration;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Principal;
using Microsoft.Win32;
using Pageway.Explorer.Files;

namespace Pageway.Explorer.Windows;

// Every file system call runs under the signed-in user's token, so Windows ACLs and SMB credentials decide access.
[SupportedOSPlatform("windows")]
internal sealed partial class WindowsFileSystemSession(WindowsIdentity identity, WindowsPaths paths) : IFileSystemSession
{
    private const int BatchSize = 256;
    private const int ResourceTypeDisk = 1;
    private const int ErrorSuccess = 0;
    private const int ErrorNotConnected = 2250;

    private static readonly EnumerationOptions Enumeration = new()
    {
        IgnoreInaccessible = false,
        AttributesToSkip = 0,
        RecurseSubdirectories = false,
        ReturnSpecialDirectories = false,
        MatchType = MatchType.Win32,
        BufferSize = 64 * 1024,
    };

    // Share connections are per logon session: every record here was created by this session and is torn down with it.
    private readonly Lock connectionsLock = new();
    private readonly List<ShareConnection> connections = [];

    public string UserName => identity.Name;

    public bool SupportsShareConnections => true;

    public void Dispose()
    {
        lock (connectionsLock)
        {
            foreach (var connection in connections)
                try
                {
                    WindowsIdentity.RunImpersonated(identity.AccessToken, () => WNetCancelConnection2(connection.Remote, 0, false));
                }
                catch
                {
                    // Best effort: closing the last token handle destroys the logon session and its connections anyway.
                }
            connections.Clear();
        }
        identity.Dispose();
    }

    public async Task<IReadOnlyList<LocationEntry>> GetLocationsAsync(CancellationToken cancellationToken)
    {
        var profile = ProfilePath(identity.User);
        return await Task.Run(() => WindowsIdentity.RunImpersonated(identity.AccessToken, () => Locations(profile)), cancellationToken);
    }

    public Task ListDirectoryAsync(string path, IDirectorySink sink, CancellationToken cancellationToken)
    {
        var full = paths.Normalize(path);
        return WindowsIdentity.RunImpersonatedAsync(identity.AccessToken, async () =>
        {
            using var entries = Open(full);
            var more = Next(entries);
            await sink.StartAsync(new DirectoryHeader(full, Path.GetDirectoryName(full)), cancellationToken);
            var batch = new List<FileEntry>(BatchSize);
            while (more)
            {
                batch.Add(entries.Current);
                if (batch.Count == BatchSize)
                {
                    await sink.ItemsAsync(batch, cancellationToken);
                    batch = new List<FileEntry>(BatchSize);
                }
                more = Next(entries);
            }
            if (batch.Count > 0) await sink.ItemsAsync(batch, cancellationToken);
        });
    }

    public Task<IReadOnlyList<ShareConnectionEntry>> GetShareConnectionsAsync(CancellationToken cancellationToken)
    {
        lock (connectionsLock)
            return Task.FromResult<IReadOnlyList<ShareConnectionEntry>>(connections.Select(c => c.Describe()).ToArray());
    }

    public Task<ShareConnectionEntry> ConnectShareAsync(string remote, string? userName, string? password, CancellationToken cancellationToken)
    {
        var normalized = NormalizeShare(remote);
        lock (connectionsLock)
        {
            var existing = connections.FirstOrDefault(c => string.Equals(c.Remote, normalized, StringComparison.OrdinalIgnoreCase));
            if (existing is not null) return Task.FromResult(existing.Describe());
        }
        var user = userName?.Trim();
        return Task.Run(() => WindowsIdentity.RunImpersonated(identity.AccessToken, () => Connect(normalized, user, password)), cancellationToken);
    }

    public Task DisconnectShareAsync(string remote, CancellationToken cancellationToken)
    {
        var normalized = NormalizeShare(remote);
        return Task.Run(() => WindowsIdentity.RunImpersonated(identity.AccessToken, () =>
        {
            var code = WNetCancelConnection2(normalized, 0, false);
            if (code != ErrorSuccess && code != ErrorNotConnected) throw MapCode(code);
            lock (connectionsLock)
                connections.RemoveAll(c => string.Equals(c.Remote, normalized, StringComparison.OrdinalIgnoreCase));
        }), cancellationToken);
    }

    private ShareConnectionEntry Connect(string remote, string? userName, string? password)
    {
        var remotePtr = Marshal.StringToHGlobalUni(remote);
        try
        {
            var resource = new NetResource { Type = ResourceTypeDisk, RemoteName = remotePtr };
            var code = WNetAddConnection2(ref resource, password, userName, 0);
            if (code != ErrorSuccess) throw MapCode(code);
        }
        finally
        {
            Marshal.FreeHGlobal(remotePtr);
        }
        var connection = new ShareConnection(remote, userName);
        lock (connectionsLock)
        {
            // The endpoint may have timed out while the connection was still being established; record it once.
            var existing = connections.FirstOrDefault(c => string.Equals(c.Remote, remote, StringComparison.OrdinalIgnoreCase));
            if (existing is not null) return existing.Describe();
            connections.Add(connection);
        }
        return connection.Describe();
    }

    private string NormalizeShare(string? remote)
    {
        var full = paths.Normalize(remote);
        if (!full.StartsWith(@"\\", StringComparison.Ordinal)) throw FileOperationException.InvalidPath();
        if (full[2..].Split('\\').Length != 2) throw FileOperationException.InvalidPath();
        return full;
    }

    internal static FileOperationException? Map(Exception error) => error switch
    {
        FileOperationException mapped => mapped,
        UnauthorizedAccessException => FileOperationException.AccessDenied(),
        DirectoryNotFoundException or FileNotFoundException or DriveNotFoundException => FileOperationException.NotFound(),
        PathTooLongException => FileOperationException.InvalidPath(),
        IOException io => MapCode(io.HResult & 0xffff),
        _ => null,
    };

    internal static FileOperationException MapCode(int code) => code switch
    {
        2 or 3 or 15 => FileOperationException.NotFound(),
        5 or 1920 => FileOperationException.AccessDenied(),
        123 or 161 => FileOperationException.InvalidPath(),
        267 or 87 => FileOperationException.NotDirectory(),
        21 => new FileOperationException("device-not-ready", StatusCodes.Status503ServiceUnavailable),
        32 or 33 => new FileOperationException("in-use", StatusCodes.Status409Conflict),
        51 or 53 or 59 or 64 or 67 or 1203 or 1222 or 1231 or 1232 => new FileOperationException("network-unavailable", StatusCodes.Status502BadGateway),
        1219 => new FileOperationException("credential-conflict", StatusCodes.Status409Conflict),
        86 or 1244 or 1272 or 1326 => new FileOperationException("network-auth", StatusCodes.Status403Forbidden),
        _ => new FileOperationException("io-error", StatusCodes.Status500InternalServerError),
    };

    private static IEnumerator<FileEntry> Open(string path)
    {
        try
        {
            return Enumerate(path).GetEnumerator();
        }
        catch (Exception error) when (Map(error) is not null)
        {
            throw Map(error)!;
        }
    }

    private static bool Next(IEnumerator<FileEntry> entries)
    {
        try
        {
            return entries.MoveNext();
        }
        catch (Exception error) when (Map(error) is not null)
        {
            throw Map(error)!;
        }
    }

    private static FileSystemEnumerable<FileEntry> Enumerate(string path) => new(path, static (ref FileSystemEntry entry) =>
    {
        var attributes = entry.Attributes;
        var directory = entry.IsDirectory;
        return new FileEntry(
            entry.FileName.ToString(),
            directory,
            directory ? null : entry.Length,
            entry.LastWriteTimeUtc.ToUnixTimeMilliseconds(),
            Hidden: attributes.HasFlag(FileAttributes.Hidden),
            System: attributes.HasFlag(FileAttributes.System),
            ReadOnly: attributes.HasFlag(FileAttributes.ReadOnly),
            Link: attributes.HasFlag(FileAttributes.ReparsePoint));
    }, Enumeration);

    private static List<LocationEntry> Locations(string? profile)
    {
        var locations = new List<LocationEntry>();
        if (profile is not null && Directory.Exists(profile))
            locations.Add(new LocationEntry(profile, Path.GetFileName(profile), "home", null, null, null));
        foreach (var drive in DriveInfo.GetDrives())
        {
            string? label = null;
            long? total = null, free = null;
            try
            {
                if (drive.IsReady)
                {
                    label = drive.VolumeLabel;
                    total = drive.TotalSize;
                    free = drive.AvailableFreeSpace;
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
            }
            var kind = drive.DriveType switch
            {
                DriveType.Fixed or DriveType.Ram => "fixed",
                DriveType.Removable => "removable",
                DriveType.Network => "network",
                DriveType.CDRom => "optical",
                _ => "other",
            };
            locations.Add(new LocationEntry(drive.RootDirectory.FullName, drive.Name.TrimEnd('\\'), kind,
                string.IsNullOrEmpty(label) ? null : label, total, free));
        }
        return locations;
    }

    private static string? ProfilePath(SecurityIdentifier? user)
    {
        if (user is null) return null;
        using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = root.OpenSubKey($@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\{user.Value}");
        return key?.GetValue("ProfileImagePath") is string path ? Environment.ExpandEnvironmentVariables(path) : null;
    }

    private sealed record ShareConnection(string Remote, string? User)
    {
        public ShareConnectionEntry Describe() => new(Remote, User);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NetResource
    {
        public int Scope;
        public int Type;
        public int DisplayType;
        public int Usage;
        public nint LocalName;
        public nint RemoteName;
        public nint Comment;
        public nint Provider;
    }

    [LibraryImport("mpr.dll", EntryPoint = "WNetAddConnection2W", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int WNetAddConnection2(ref NetResource resource, string? password, string? userName, int flags);

    [LibraryImport("mpr.dll", EntryPoint = "WNetCancelConnection2W", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int WNetCancelConnection2(string name, int flags, [MarshalAs(UnmanagedType.Bool)] bool force);
}
