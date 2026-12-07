using System.IO.Pipelines;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Https;

namespace Pageway.Explorer.Hosting;

internal static class DualProtocol
{
    private const byte TlsHandshakeRecord = 0x16;
    private static readonly TimeSpan FirstByteTimeout = TimeSpan.FromSeconds(10);

    // HTTP and HTTPS share one port: the first byte of a TLS connection is a handshake record.
    public static void Configure(ListenOptions listen, X509Certificate2 certificate)
    {
        listen.Protocols = HttpProtocols.Http1AndHttp2;
        ConnectionDelegate? plaintext = null;
        // Kestrel builds middleware in reverse order, so the capture below runs before this factory.
        listen.Use(tls =>
        {
            var plain = plaintext ?? throw new InvalidOperationException("Plain HTTP pipeline was not captured.");
            return connection => RouteAsync(connection, tls, plain);
        });
        listen.UseHttps(new HttpsConnectionAdapterOptions
        {
            ServerCertificate = certificate,
            SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
            HandshakeTimeout = TimeSpan.FromSeconds(10),
        });
        listen.Use(next =>
        {
            plaintext = next;
            return next;
        });
    }

    private static async Task RouteAsync(ConnectionContext connection, ConnectionDelegate tls, ConnectionDelegate plain)
    {
        var input = connection.Transport.Input;
        ReadResult result;
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(connection.ConnectionClosed))
        {
            timeout.CancelAfter(FirstByteTimeout);
            try
            {
                result = await input.ReadAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
        if (result.Buffer.IsEmpty)
        {
            input.AdvanceTo(result.Buffer.End);
            return;
        }
        var isTls = result.Buffer.FirstSpan[0] == TlsHandshakeRecord;
        input.AdvanceTo(result.Buffer.Start);
        await (isTls ? tls : plain)(connection);
    }
}
