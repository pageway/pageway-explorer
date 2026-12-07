using System.Net.Sockets;
using Pageway.Explorer.Files;
using Renci.SshNet;
using Renci.SshNet.Common;
using Renci.SshNet.Sftp;

namespace Pageway.Explorer.Linux;

// Every page session owns one SFTP connection to the machine's own loopback sshd, signed in
// with the credentials the user supplied. Host keys are pinned at startup (see SshEndpoint).
internal sealed class SftpFileSystemSession(SftpClient client, LinuxPaths paths, string userName, string home) : IFileSystemSession
{
    private const int BatchSize = 256;

    public string UserName => userName;

    public void Dispose() => client.Dispose();

    public Task<IReadOnlyList<LocationEntry>> GetLocationsAsync(CancellationToken cancellationToken)
    {
        var locations = new List<LocationEntry>(2)
        {
            new(home, home == "/" ? "/" : home[(home.LastIndexOf('/') + 1)..], "home", null, null, null),
            new("/", "/", "fixed", null, null, null),
        };
        return Task.FromResult<IReadOnlyList<LocationEntry>>(locations);
    }

    public async Task ListDirectoryAsync(string path, IDirectorySink sink, CancellationToken cancellationToken)
    {
        var full = paths.Normalize(path);
        await sink.StartAsync(new DirectoryHeader(full, LinuxPaths.Parent(full)), cancellationToken);
        var batch = new List<FileEntry>(BatchSize);
        try
        {
            await foreach (var entry in client.ListDirectoryAsync(full, cancellationToken))
            {
                if (entry.Name is "." or "..") continue;
                batch.Add(Describe(entry));
                if (batch.Count == BatchSize)
                {
                    await sink.ItemsAsync(batch, cancellationToken);
                    batch = new List<FileEntry>(BatchSize);
                }
            }
        }
        catch (Exception error) when (Map(error) is not null)
        {
            throw Map(error)!;
        }
        if (batch.Count > 0) await sink.ItemsAsync(batch, cancellationToken);
    }

    private static FileEntry Describe(ISftpFile entry)
    {
        var directory = entry.IsDirectory;
        return new FileEntry(
            entry.Name,
            directory,
            directory ? null : entry.Length,
            new DateTimeOffset(entry.LastWriteTimeUtc).ToUnixTimeMilliseconds(),            Hidden: entry.Name.StartsWith('.'),
            ReadOnly: !directory && !entry.OwnerCanWrite,
            Link: entry.IsSymbolicLink);
    }

    private static FileOperationException? Map(Exception error) => error switch
    {
        FileOperationException mapped => mapped,
        SftpPathNotFoundException => FileOperationException.NotFound(),
        SftpPermissionDeniedException => FileOperationException.AccessDenied(),
        SshConnectionException or SshOperationTimeoutException or SocketException => new FileOperationException("network-unavailable", StatusCodes.Status502BadGateway),
        SshException => new FileOperationException("io-error", StatusCodes.Status500InternalServerError),
        _ => null,
    };
}
