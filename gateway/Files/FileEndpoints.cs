using System.Buffers;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Pageway.Explorer.Sessions;

namespace Pageway.Explorer.Files;

internal static class FileEndpoints
{
    public static void MapFileEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api").RequireSession();

        api.MapGet("/locations", async (HttpContext context) =>
        {
            var session = context.Session();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, session.Closing);
            await session.IoGate.WaitAsync(cancellation.Token);
            try
            {
                return Results.Json(await session.Files.GetLocationsAsync(cancellation.Token));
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

        // Streams newline-delimited JSON so large directories render while enumeration continues.
        api.MapGet("/directory", async (HttpContext context, string? path, IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions> json) =>
        {
            var session = context.Session();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, session.Closing);
            var sink = new NdjsonSink(context.Response, json.Value.SerializerOptions);
            await session.IoGate.WaitAsync(cancellation.Token);
            try
            {
                await session.Files.ListDirectoryAsync(path ?? "", sink, cancellation.Token);
                await sink.WriteAsync(new { type = "end", count = sink.Count }, cancellation.Token);
                return Results.Empty;
            }
            catch (FileOperationException error)
            {
                if (!sink.Started) return RequestGuard.Error(error.Code, error.Status);
                await sink.WriteAsync(new { type = "error", error = error.Code }, cancellation.Token);
                return Results.Empty;
            }
            finally
            {
                session.IoGate.Release();
            }
        });
    }

    private sealed class NdjsonSink(HttpResponse response, JsonSerializerOptions options) : IDirectorySink
    {
        public bool Started { get; private set; }
        public int Count { get; private set; }

        public async Task StartAsync(DirectoryHeader header, CancellationToken cancellationToken)
        {
            response.ContentType = "application/x-ndjson; charset=utf-8";
            Started = true;
            await WriteAsync(new { type = "start", path = header.Path, parent = header.Parent }, cancellationToken);
        }

        public async Task ItemsAsync(IReadOnlyList<FileEntry> items, CancellationToken cancellationToken)
        {
            Count += items.Count;
            await WriteAsync(new { type = "items", items }, cancellationToken);
        }

        public async Task WriteAsync(object value, CancellationToken cancellationToken)
        {
            using (var writer = new Utf8JsonWriter(response.BodyWriter))
                JsonSerializer.Serialize(writer, value, options);
            response.BodyWriter.Write("\n"u8);
            await response.BodyWriter.FlushAsync(cancellationToken);
        }
    }
}
