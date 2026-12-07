using Pageway.Explorer.Sessions;

namespace Pageway.Explorer.Files;

internal static class ShareEndpoints
{
    private const int MaxUserNameLength = 512;
    private const int MaxPasswordLength = 1024;
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(45);

    public sealed record ShareRequest(string? Remote, string? UserName, string? Password);

    public static void MapShareEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api").RequireSession();

        api.MapGet("/shares", async (HttpContext context) =>
        {
            var session = context.Session();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, session.Closing);
            await session.IoGate.WaitAsync(cancellation.Token);
            try
            {
                return Results.Json(await session.Files.GetShareConnectionsAsync(cancellation.Token));
            }
            catch (FileOperationException error)
            {
                return RequestGuard.Error(error.Code, error.Status);
            }
            finally
            {
                session.IoGate.Release();
            }
        });

        api.MapPost("/shares", ConnectAsync);

        api.MapDelete("/shares", async (HttpContext context, string? remote) =>
        {
            var session = context.Session();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, session.Closing);
            await session.IoGate.WaitAsync(cancellation.Token);
            try
            {
                await session.Files.DisconnectShareAsync(remote ?? "", cancellation.Token);
                return Results.NoContent();
            }
            catch (OperationCanceledException)
            {
                return RequestGuard.Error("session", StatusCodes.Status401Unauthorized);
            }
            catch (FileOperationException error)
            {
                return RequestGuard.Error(error.Code, error.Status);
            }
            finally
            {
                session.IoGate.Release();
            }
        });
    }

    private static async Task<IResult> ConnectAsync(HttpContext context, LoginThrottle throttle)
    {
        var session = context.Session();
        if (!session.Files.SupportsShareConnections)
            return RequestGuard.Error("unsupported", StatusCodes.Status404NotFound);
        var client = context.Connection.RemoteIpAddress;
        if (throttle.RetryAfter(client) is { } retry)
        {
            context.Response.Headers.RetryAfter = Math.Ceiling(retry.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return RequestGuard.Error("throttled", StatusCodes.Status429TooManyRequests);
        }
        ShareRequest? body;
        try
        {
            body = await context.Request.ReadFromJsonAsync<ShareRequest>(context.RequestAborted);
        }
        catch (Exception error) when (error is System.Text.Json.JsonException or BadHttpRequestException)
        {
            return RequestGuard.Error("invalid-request", StatusCodes.Status400BadRequest);
        }
        var remote = body?.Remote?.Trim();
        var userName = body?.UserName?.Trim();
        var password = body?.Password;
        if (string.IsNullOrEmpty(remote) || userName is { Length: > MaxUserNameLength } || password is { Length: > MaxPasswordLength })
            return RequestGuard.Error("invalid-request", StatusCodes.Status400BadRequest);

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, session.Closing);
        await session.IoGate.WaitAsync(cancellation.Token);
        try
        {
            // The connect task runs to completion even after the endpoint times out, so the late connection is still recorded.
            var entry = await session.Files
                .ConnectShareAsync(remote, userName, password, session.Closing)
                .WaitAsync(ConnectTimeout, cancellation.Token);
            throttle.Succeeded(client);
            return Results.Json(entry);
        }
        catch (TimeoutException)
        {
            return RequestGuard.Error("unreachable", StatusCodes.Status504GatewayTimeout);
        }
        catch (OperationCanceledException)
        {
            return RequestGuard.Error("session", StatusCodes.Status401Unauthorized);
        }
        catch (FileOperationException error)
        {
            if (error.Code is "network-auth" or "network-unavailable") throttle.Failed(client);
            return RequestGuard.Error(error.Code, error.Status);
        }
        finally
        {
            session.IoGate.Release();
        }
    }
}
