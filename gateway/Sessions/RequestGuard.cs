using System.Security.Cryptography;
using System.Text;

namespace Pageway.Explorer.Sessions;

internal static class RequestGuard
{
    public const string CsrfHeader = "X-Pageway-CSRF";

    public static IResult Error(string code, int status) => Results.Json(new { error = code }, statusCode: status);

    public static bool SameOrigin(HttpRequest request)
    {
        var origin = request.Headers.Origin;
        return origin.Count == 1 && string.Equals(origin[0], SessionStore.OriginOf(request), StringComparison.OrdinalIgnoreCase);
    }

    public static bool CrossSite(HttpRequest request)
    {
        var site = request.Headers["Sec-Fetch-Site"];
        return site.Count > 0 && site[0] is not ("same-origin" or "none");
    }

    public static void UseApiGuard(this WebApplication app) => app.Use((context, next) =>
    {
        if (!context.Request.Path.StartsWithSegments("/api")) return next(context);
        context.Response.Headers.CacheControl = "no-store";
        return CrossSite(context.Request) ? Error("origin", StatusCodes.Status403Forbidden).ExecuteAsync(context) : next(context);
    });

    public static ExplorerSession Session(this HttpContext context) => (ExplorerSession)context.Items[typeof(ExplorerSession)]!;

    // Every authenticated request carries the CSRF token; state-changing requests must also present the exact Origin.
    public static RouteGroupBuilder RequireSession(this RouteGroupBuilder group) => group.AddEndpointFilter(async (invocation, next) =>
    {
        var context = invocation.HttpContext;
        var request = context.Request;
        var store = context.RequestServices.GetRequiredService<SessionStore>();
        var session = store.Find(request);
        if (session is null) return Error("session", StatusCodes.Status401Unauthorized);
        if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method) && !SameOrigin(request))
            return Error("origin", StatusCodes.Status403Forbidden);
        var csrf = request.Headers[CsrfHeader];
        if (csrf.Count != 1 || !TokenEquals(csrf[0], session.CsrfToken)) return Error("csrf", StatusCodes.Status403Forbidden);
        using var lease = session.TryAcquire(store.Now);
        if (lease is null) return Error("session", StatusCodes.Status401Unauthorized);
        context.Items[typeof(ExplorerSession)] = session;
        return await next(invocation);
    });

    private static bool TokenEquals(string? supplied, string expected) =>
        supplied is not null && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(supplied), Encoding.ASCII.GetBytes(expected));
}
