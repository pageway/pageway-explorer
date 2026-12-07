using Pageway.Explorer.Files;

namespace Pageway.Explorer.Sessions;

public interface IAccountAuthenticator
{
    string Platform { get; }
    Task<AuthenticationResult> AuthenticateAsync(string userName, string password, CancellationToken cancellationToken);
}

public sealed record AuthenticationResult(IFileSystemSession? Session, string? Error, int Status)
{
    public static AuthenticationResult Success(IFileSystemSession session) => new(session, null, StatusCodes.Status200OK);
    public static AuthenticationResult Failure(string error, int status = StatusCodes.Status401Unauthorized) => new(null, error, status);
    public bool InvalidCredentials => Error == "invalid-credentials";
}
