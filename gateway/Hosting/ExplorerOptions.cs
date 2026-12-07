using System.Net;

namespace Pageway.Explorer.Hosting;

public sealed class ExplorerOptions
{
    public const int DefaultPort = 7174;

    public string Listen { get; set; } = $"*:{DefaultPort}";
    public string? DataDirectory { get; set; }
    public string? WebRoot { get; set; }
    public string? LogFile { get; set; }
    public int SessionIdleMinutes { get; set; } = 30;
    public int SessionLifetimeHours { get; set; } = 12;
    public int MaxSessions { get; set; } = 64;

    public string ResolveDataDirectory()
    {
        if (!string.IsNullOrWhiteSpace(DataDirectory)) return Path.GetFullPath(DataDirectory);
        if (OperatingSystem.IsWindows())
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Pageway Explorer");
        return "/var/lib/pageway-explorer";
    }

    public string ResolveWebRoot() =>
        Path.GetFullPath(string.IsNullOrWhiteSpace(WebRoot) ? Path.Combine(AppContext.BaseDirectory, "web") : WebRoot);

    public (IPAddress? Address, int Port) ParseListen()
    {
        var value = Listen.Trim();
        var separator = value.LastIndexOf(':');
        if (separator <= 0 || !int.TryParse(value[(separator + 1)..], out var port) || port is < 1 or > 65535)
            throw new InvalidOperationException($"Invalid listen address '{Listen}'. Use host:port, for example *:{DefaultPort}.");
        var host = value[..separator].Trim('[', ']');
        if (host is "*" or "") return (null, port);
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return (IPAddress.Loopback, port);
        if (!IPAddress.TryParse(host, out var address))
            throw new InvalidOperationException($"Invalid listen address '{Listen}'. Use an IP address or *.");
        return (address, port);
    }
}
