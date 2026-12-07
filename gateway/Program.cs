using System.Text.Json.Serialization;
using Pageway.Explorer.Files;
using Pageway.Explorer.Hosting;
using Pageway.Explorer.Linux;
using Pageway.Explorer.Sessions;
using Pageway.Explorer.Windows;

if (args.Length >= 1 && args[0] == "--print-urls")
{
    if (args.Length < 2 || !int.TryParse(args[1], out var printPort) || printPort is < 1 or > 65535)
    {
        Console.Error.WriteLine("--print-urls needs a port from 1 to 65535");
        return 1;
    }
    foreach (var address in AccessUrls.AccessAddresses())
        Console.WriteLine($"http://{address}:{printPort}/");
    return 0;
}

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});
builder.Configuration.AddCommandLine(args, new Dictionary<string, string>
{
    ["--listen"] = "Explorer:Listen",
    ["--data-dir"] = "Explorer:DataDirectory",
    ["--web-root"] = "Explorer:WebRoot",
    ["--log"] = "Explorer:LogFile",
});
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
if (OperatingSystem.IsWindows()) builder.Host.UseWindowsService();

var options = builder.Configuration.GetSection("Explorer").Get<ExplorerOptions>() ?? new ExplorerOptions();
var dataDirectory = options.ResolveDataDirectory();
var webRoot = options.ResolveWebRoot();
using var bootstrapLogging = LoggerFactory.Create(logging =>
{
    logging.AddConsole();
    if (options.LogFile is { Length: > 0 } logFile) logging.AddFile(logFile);
});
using var tls = WebTls.LoadOrCreate(dataDirectory, bootstrapLogging.CreateLogger("Pageway.Explorer.Tls"));
if (options.LogFile is { Length: > 0 } builderLogFile) builder.Logging.AddFile(builderLogFile);

builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = 64 * 1024;
    kestrel.Limits.MaxRequestHeaderCount = 64;
    kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(10);
    var (address, port) = options.ParseListen();
    if (address is null) kestrel.ListenAnyIP(port, listen => DualProtocol.Configure(listen, tls.ServerCertificate));
    else kestrel.Listen(address, port, listen => DualProtocol.Configure(listen, tls.ServerCertificate));
});
builder.Services.ConfigureHttpJsonOptions(json => json.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull);
builder.Services.AddSingleton(options);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<SessionStore>();
builder.Services.AddSingleton<LoginThrottle>();
if (OperatingSystem.IsWindows())
{
    builder.Services.AddSingleton(new WindowsPaths([dataDirectory]));
    builder.Services.AddSingleton<IAccountAuthenticator, WindowsAuthenticator>();
}
else
{
    var endpoint = SshEndpoint.Discover();
    builder.Services.AddSingleton(endpoint);
    builder.Services.AddSingleton(new LinuxPaths());
    builder.Services.AddSingleton<IAccountAuthenticator, SshAuthenticator>();
}

var app = builder.Build();
app.UseSecurityHeaders();
app.UseApiGuard();
app.UseWebFiles(webRoot);
app.MapWebEndpoints(webRoot, tls.Trust);
app.MapSessionEndpoints();
app.MapFileEndpoints();
app.MapShareEndpoints();
app.Run();
return 0;
