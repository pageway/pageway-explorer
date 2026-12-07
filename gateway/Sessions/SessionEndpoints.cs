namespace Pageway.Explorer.Sessions;

internal static class SessionEndpoints
{
    private const int MaxUserNameLength = 512;
    private const int MaxPasswordLength = 1024;

    public sealed record LoginRequest(string? UserName, string? Password);

    public static void MapSessionEndpoints(this WebApplication app)
    {
        app.MapGet("/api/platform", (IAccountAuthenticator authenticator) =>
            Results.Json(new { platform = authenticator.Platform }));

        app.MapGet("/api/session", (HttpContext context, SessionStore store, IAccountAuthenticator authenticator) =>
        {
            var session = store.Find(context.Request);
            return session is null
                ? RequestGuard.Error("session", StatusCodes.Status401Unauthorized)
                : Results.Json(Describe(session, authenticator, store));
        });

        app.MapPost("/api/session", LoginAsync);

        app.MapGroup("/api/session").RequireSession().MapDelete("", (HttpContext context, SessionStore store) =>
        {
            store.Remove(context.Session());
            context.Response.Cookies.Delete(SessionStore.CookieName(context.Request), CookieOptions(context.Request));
            return Results.NoContent();
        });
    }

    private static async Task<IResult> LoginAsync(
        HttpContext context, SessionStore store, IAccountAuthenticator authenticator, LoginThrottle throttle, ILogger<LoginRequest> logger)
    {
        var request = context.Request;
        if (!RequestGuard.SameOrigin(request)) return RequestGuard.Error("origin", StatusCodes.Status403Forbidden);
        var client = context.Connection.RemoteIpAddress;
        if (throttle.RetryAfter(client) is { } retry)
        {
            context.Response.Headers.RetryAfter = Math.Ceiling(retry.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return RequestGuard.Error("throttled", StatusCodes.Status429TooManyRequests);
        }
        if (!request.HasJsonContentType()) return RequestGuard.Error("invalid-request", StatusCodes.Status415UnsupportedMediaType);
        LoginRequest? body;
        try
        {
            body = await request.ReadFromJsonAsync<LoginRequest>(context.RequestAborted);
        }
        catch (Exception error) when (error is System.Text.Json.JsonException or BadHttpRequestException)
        {
            return RequestGuard.Error("invalid-request", StatusCodes.Status400BadRequest);
        }
        var userName = body?.UserName?.Trim();
        var password = body?.Password;
        if (string.IsNullOrEmpty(userName) || userName.Length > MaxUserNameLength || password is null || password.Length > MaxPasswordLength)
            return RequestGuard.Error("invalid-request", StatusCodes.Status400BadRequest);

        if (!await throttle.Concurrency.WaitAsync(TimeSpan.FromSeconds(15), context.RequestAborted))
            return RequestGuard.Error("busy", StatusCodes.Status503ServiceUnavailable);
        AuthenticationResult result;
        try
        {
            result = await authenticator.AuthenticateAsync(userName, password, context.RequestAborted);
        }
        finally
        {
            throttle.Concurrency.Release();
        }
        if (result.Session is null)
        {
            if (result.InvalidCredentials) throttle.Failed(client);
            logger.LogInformation("Sign-in failed with {Error} from {Client}", result.Error, client);
            return RequestGuard.Error(result.Error ?? "logon-failed", result.Status);
        }
        throttle.Succeeded(client);

        if (store.Find(request) is { } previous) store.Remove(previous);
        var created = store.Create(result.Session, SessionStore.OriginOf(request));
        if (created is null)
        {
            result.Session.Dispose();
            return RequestGuard.Error("too-many-sessions", StatusCodes.Status503ServiceUnavailable);
        }
        var (session, token) = created.Value;
        context.Response.Cookies.Append(SessionStore.CookieName(request), token, CookieOptions(request));
        logger.LogInformation("Signed in {User} from {Client}", session.Files.UserName, client);
        return Results.Json(Describe(session, authenticator, store));
    }

    private static object Describe(ExplorerSession session, IAccountAuthenticator authenticator, SessionStore store) => new
    {
        user = session.Files.UserName,
        platform = authenticator.Platform,
        csrf = session.CsrfToken,
        expires = (session.Created + store.Lifetime).ToUnixTimeMilliseconds(),
    };

    private static CookieOptions CookieOptions(HttpRequest request) => new()
    {
        HttpOnly = true,
        Secure = request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        IsEssential = true,
    };
}
