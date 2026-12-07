using System.Text.Json.Serialization;

namespace Pageway.Explorer.Files;

public interface IFileSystemSession : IDisposable
{
    string UserName { get; }
    bool SupportsShareConnections => false;
    Task<IReadOnlyList<LocationEntry>> GetLocationsAsync(CancellationToken cancellationToken);
    Task ListDirectoryAsync(string path, IDirectorySink sink, CancellationToken cancellationToken);
    Task<IReadOnlyList<ShareConnectionEntry>> GetShareConnectionsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    Task<ShareConnectionEntry> ConnectShareAsync(string remote, string? userName, string? password, CancellationToken cancellationToken) => throw new NotSupportedException();
    Task DisconnectShareAsync(string remote, CancellationToken cancellationToken) => throw new NotSupportedException();
}

public interface IDirectorySink
{
    Task StartAsync(DirectoryHeader header, CancellationToken cancellationToken);
    Task ItemsAsync(IReadOnlyList<FileEntry> items, CancellationToken cancellationToken);
}

public sealed record LocationEntry(string Path, string Name, string Kind, string? Label, long? TotalBytes, long? FreeBytes);

public sealed record ShareConnectionEntry(string Remote, string? User);

public sealed record DirectoryHeader(string Path, string? Parent);

public sealed record FileEntry(
    string Name,
    bool Directory,
    long? Size,
    long? Modified,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Hidden = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool System = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool ReadOnly = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Link = false);

public sealed class FileOperationException(string code, int status) : Exception(code)
{
    public string Code { get; } = code;
    public int Status { get; } = status;

    public static FileOperationException InvalidPath() => new("invalid-path", StatusCodes.Status400BadRequest);
    public static FileOperationException Protected() => new("protected", StatusCodes.Status403Forbidden);
    public static FileOperationException AccessDenied() => new("access-denied", StatusCodes.Status403Forbidden);
    public static FileOperationException NotFound() => new("not-found", StatusCodes.Status404NotFound);
    public static FileOperationException NotDirectory() => new("not-directory", StatusCodes.Status409Conflict);
    public static FileOperationException NotConnected() => new("not-connected", StatusCodes.Status404NotFound);
}
