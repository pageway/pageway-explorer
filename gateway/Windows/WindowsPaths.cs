using System.Runtime.Versioning;
using Pageway.Explorer.Files;

namespace Pageway.Explorer.Windows;

[SupportedOSPlatform("windows")]
internal sealed class WindowsPaths(IEnumerable<string> protectedRoots)
{
    private readonly string[] protectedRoots = protectedRoots.Select(root => Path.TrimEndingDirectorySeparator(Path.GetFullPath(root))).ToArray();

    // Accepts drive paths (C:\...) and UNC shares (\\server\share\...); device, NT and stream syntax is rejected.
    public string Normalize(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 32_000 || value.Contains('\0')) throw FileOperationException.InvalidPath();
        var path = value.Replace('/', '\\');
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal)
            || path.StartsWith(@"\??\", StringComparison.Ordinal))
            throw FileOperationException.InvalidPath();
        var drive = path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] == '\\';
        var unc = path.Length > 2 && path.StartsWith(@"\\", StringComparison.Ordinal);
        if (!drive && !unc) throw FileOperationException.InvalidPath();
        if (path.IndexOf(':', drive ? 2 : 0) >= 0) throw FileOperationException.InvalidPath();
        string full;
        try
        {
            full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw FileOperationException.InvalidPath();
        }
        if (unc)
        {
            var parts = full[2..].Split('\\');
            if (parts.Length < 2 || parts[0].Length == 0 || parts[1].Length == 0) throw FileOperationException.InvalidPath();
        }
        if (IsProtected(full)) throw FileOperationException.Protected();
        return full;
    }

    public bool IsProtected(string fullPath) => protectedRoots.Any(root =>
        fullPath.Equals(root, StringComparison.OrdinalIgnoreCase)
        || fullPath.StartsWith(root + '\\', StringComparison.OrdinalIgnoreCase));
}
