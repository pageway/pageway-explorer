using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;

namespace Pageway.Explorer.Hosting;

internal static class PrivateStorage
{
    public static void EnsureDirectory(string path)
    {
        if (OperatingSystem.IsWindows()) EnsureWindowsDirectory(path);
        else EnsureUnixDirectory(path);
    }

    public static void WriteNew(string path, string content) => Write(path, content, FileMode.CreateNew);

    public static void Replace(string path, string content)
    {
        var temporary = path + ".tmp";
        Write(temporary, content, FileMode.Create);
        File.Move(temporary, path, overwrite: true);
    }

    private static void Write(string path, string content, FileMode mode)
    {
        var options = new FileStreamOptions { Mode = mode, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using var stream = new FileStream(path, options);
        stream.Write(Encoding.UTF8.GetBytes(content));
        stream.Flush(flushToDisk: true);
    }

    [UnsupportedOSPlatform("windows")]
    private static void EnsureUnixDirectory(string path)
    {
        if (!Directory.Exists(path)) Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var mode = File.GetUnixFileMode(path);
        const UnixFileMode shared = UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
            | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;
        if ((mode & shared) != 0) throw new InvalidOperationException($"{path} must be private to the service user.");
    }

    [SupportedOSPlatform("windows")]
    private static void EnsureWindowsDirectory(string path)
    {
        var directory = new DirectoryInfo(path);
        var owners = TrustedSids();
        if (!directory.Exists)
        {
            Directory.CreateDirectory(directory.Parent!.FullName);
            var security = new DirectorySecurity();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            foreach (var sid in owners)
                security.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            directory.Create(security);
            return;
        }
        var creatorOwner = new SecurityIdentifier(WellKnownSidType.CreatorOwnerSid, null);
        var rules = directory.GetAccessControl().GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier));
        foreach (FileSystemAccessRule rule in rules)
        {
            if (rule.AccessControlType != AccessControlType.Allow) continue;
            var sid = (SecurityIdentifier)rule.IdentityReference;
            if (owners.Contains(sid) || sid == creatorOwner) continue;
            if ((rule.FileSystemRights & (FileSystemRights.ReadData | FileSystemRights.ReadPermissions | FileSystemRights.WriteData)) != 0)
                throw new InvalidOperationException($"{path} must only be accessible to SYSTEM, Administrators and the service account; found access for {sid.Value}.");
        }
    }

    [SupportedOSPlatform("windows")]
    private static HashSet<SecurityIdentifier> TrustedSids()
    {
        using var current = WindowsIdentity.GetCurrent();
        return
        [
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            current.User!,
        ];
    }
}
