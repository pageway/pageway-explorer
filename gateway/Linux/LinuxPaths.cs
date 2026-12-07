using Pageway.Explorer.Files;

namespace Pageway.Explorer.Linux;

// Lexical normalization for SFTP absolute paths: resolves "." and ".." without touching
// symbolic links, so the signed-in user's view is never resolved outside what they sent.
internal sealed class LinuxPaths
{
    public const int MaxLength = 4096;

    public string Normalize(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > MaxLength || value.Contains('\0'))
            throw FileOperationException.InvalidPath();
        if (value[0] != '/') throw FileOperationException.InvalidPath();
        var stack = new List<string>();
        foreach (var segment in value.Split('/'))
        {
            if (segment.Length == 0 || segment == ".") continue;
            if (segment == "..")
            {
                if (stack.Count > 0) stack.RemoveAt(stack.Count - 1);
                continue;
            }
            stack.Add(segment);
        }
        return stack.Count == 0 ? "/" : "/" + string.Join('/', stack);
    }

    public static string? Parent(string fullPath) =>
        fullPath == "/" ? null : fullPath[..fullPath.LastIndexOf('/')] is { Length: > 0 } parent ? parent : "/";
}
