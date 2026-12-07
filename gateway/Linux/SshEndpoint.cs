using System.Net;
using System.Net.Sockets;

namespace Pageway.Explorer.Linux;

// Discovers the machine's own loopback OpenSSH endpoint from /etc/ssh/sshd_config and loads
// the host public keys that connections must present. Anything unexpected fails startup.
internal sealed class SshEndpoint
{
    private const string SshdConfigPath = "/etc/ssh/sshd_config";
    private const string HostKeyDirectory = "/etc/ssh";

    public string Host { get; }
    public int Port { get; }
    public IReadOnlyList<SshHostKey> HostKeys { get; }

    private SshEndpoint(string host, int port, IReadOnlyList<SshHostKey> hostKeys)
    {
        Host = host;
        Port = port;
        HostKeys = hostKeys;
    }

    public static SshEndpoint Discover()
    {
        var port = ReadSshdPort();
        var host = FindLoopbackHost(port);
        var keys = LoadHostKeys();
        if (keys.Count == 0)
            throw new InvalidOperationException($"No SSH host keys found in {HostKeyDirectory}/ssh_host_*_key.pub; install or configure openssh-server first.");
        return new SshEndpoint(host, port, keys);
    }

    public bool MatchesHostKey(string algorithm, byte[] blob) =>
        HostKeys.Any(key => key.Algorithm == algorithm && key.Blob.AsSpan().SequenceEqual(blob));

    private static int ReadSshdPort()
    {
        if (!File.Exists(SshdConfigPath))
            throw new InvalidOperationException($"{SshdConfigPath} not found; install openssh-server first.");
        return ParseSshdPort(File.ReadAllText(SshdConfigPath));
    }

    internal static int ParseSshdPort(string config)
    {
        int? port = null;
        foreach (var rawLine in config.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length >= 2 && parts[0].Equals("Port", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(parts[1], out var parsed) && parsed is > 0 and <= 65535)
                port = parsed;
        }
        return port ?? 22;
    }

    private static string FindLoopbackHost(int port)
    {
        foreach (var address in new[] { IPAddress.Loopback, IPAddress.IPv6Loopback })
        {
            try
            {
                using var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(1500));
                socket.ConnectAsync(new IPEndPoint(address, port), timeout.Token).AsTask().GetAwaiter().GetResult();
                return address.AddressFamily == AddressFamily.InterNetworkV6 ? "::1" : "127.0.0.1";
            }
            catch (Exception error) when (error is SocketException or ObjectDisposedException or OperationCanceledException)
            {
            }
        }
        throw new InvalidOperationException($"No SSH server listening on the loopback interface (port {port}); install or start openssh-server first.");
    }

    private static List<SshHostKey> LoadHostKeys()
    {
        var keys = new List<SshHostKey>();
        foreach (var algorithm in new[] { "ed25519", "ecdsa", "rsa" })
        {
            var path = Path.Combine(HostKeyDirectory, $"ssh_host_{algorithm}_key.pub");
            if (!File.Exists(path)) continue;
            string line;
            try
            {
                line = File.ReadAllText(path);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                continue;
            }
            if (ParseHostKeyLine(line) is { } key) keys.Add(key);
        }
        return keys;
    }

    internal static SshHostKey? ParseHostKeyLine(string line)
    {
        var parts = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2) return null;
        try
        {
            return new SshHostKey(parts[0], Convert.FromBase64String(parts[1]));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}

internal sealed record SshHostKey(string Algorithm, byte[] Blob);
