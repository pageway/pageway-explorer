using System.Net;
using Microsoft.Extensions.FileProviders;

namespace Pageway.Explorer.Hosting;

internal static class WebEndpoints
{
    private const string ContentSecurityPolicy =
        "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; " +
        "connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

    public static void UseSecurityHeaders(this WebApplication app) => app.Use((context, next) =>
    {
        var headers = context.Response.Headers;
        headers.ContentSecurityPolicy = ContentSecurityPolicy;
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        headers["Cross-Origin-Resource-Policy"] = "same-origin";
        return next(context);
    });

    public static void UseWebFiles(this WebApplication app, string webRoot)
    {
        if (!Directory.Exists(webRoot)) return;
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(webRoot),
            OnPrepareResponse = context =>
            {
                var immutable = context.Context.Request.Path.StartsWithSegments("/assets");
                context.Context.Response.Headers.CacheControl = immutable ? "public, max-age=31536000, immutable" : "no-cache";
            },
        });
    }

    public static void MapWebEndpoints(this WebApplication app, string webRoot, TrustInfo trust)
    {
        app.MapGet("/", async (HttpContext context) =>
        {
            var file = Path.Combine(webRoot, RootFile(context));
            if (!File.Exists(file))
                return Results.Text("Pageway Explorer web files are unavailable.", statusCode: StatusCodes.Status503ServiceUnavailable);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Text(await File.ReadAllTextAsync(file, context.RequestAborted), "text/html; charset=utf-8");
        });
        app.MapGet("/pageway/ping", () => Results.NoContent());
        app.MapGet("/pageway/trust.json", () => Results.Json(new { host = trust.Host, fingerprint = trust.Fingerprint }));
        app.MapGet("/pageway/ca.der", () => Download(trust.CaDer, "application/x-x509-ca-cert", "Pageway-Explorer.cer"));
        app.MapGet("/pageway/ca.cer", () => Download(System.Text.Encoding.ASCII.GetBytes(trust.CaPem), "application/x-x509-ca-cert", "Pageway-Explorer.cer"));
        app.MapGet("/pageway/ca.cmd", () => Download(System.Text.Encoding.ASCII.GetBytes(trust.WindowsCommand()), "application/octet-stream", "Pageway-Explorer-Trust.cmd"));
        app.MapGet("/pageway/ca.mobileconfig", () => Download(System.Text.Encoding.UTF8.GetBytes(trust.MobileConfig()), "application/x-apple-aspen-config", "Pageway-Explorer.mobileconfig"));
    }

    internal static string RootFile(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        var loopback = remote is not null && IPAddress.IsLoopback(remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4() : remote);
        var limited = context.Request.QueryString.HasValue
            && context.Request.QueryString.Value!.TrimStart('?').Split('&').Contains("limited=1");
        return !context.Request.IsHttps && !loopback && !limited ? "trust.html" : "index.html";
    }

    private static IResult Download(byte[] body, string contentType, string fileName) =>
        Results.File(body, contentType, fileName);
}
