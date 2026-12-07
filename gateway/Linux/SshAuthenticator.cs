using System.Net.Sockets;
using Pageway.Explorer.Files;
using Pageway.Explorer.Sessions;
using Renci.SshNet;
using Renci.SshNet.Common;
using AuthenticationResult = Pageway.Explorer.Sessions.AuthenticationResult;
using ConnectionInfo = Renci.SshNet.ConnectionInfo;

namespace Pageway.Explorer.Linux;

// Signs in local system accounts over the machine's own loopback sshd. Host keys are pinned
// strictly: a connection presenting any other key is rejected as a host identity change.
internal sealed class SshAuthenticator(SshEndpoint endpoint, LinuxPaths paths) : IAccountAuthenticator
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);

    public string Platform => "linux";

    public Task<AuthenticationResult> AuthenticateAsync(string userName, string password, CancellationToken cancellationToken) =>
        Task.Run(() => Authenticate(userName, password), cancellationToken);

    private AuthenticationResult Authenticate(string userName, string password)
    {
        if (string.IsNullOrWhiteSpace(userName) || userName.Length > 256 || userName.Contains('\0') || userName.Contains('/'))
            return AuthenticationResult.Failure("invalid-ssh-user-name", StatusCodes.Status400BadRequest);

        var passwordMethod = new PasswordAuthenticationMethod(userName, password);
        var keyboardMethod = new KeyboardInteractiveAuthenticationMethod(userName);
        keyboardMethod.AuthenticationPrompt += (_, prompt) =>
        {
            foreach (var entry in prompt.Prompts) entry.Response = password;
        };
        var connection = new ConnectionInfo(endpoint.Host, endpoint.Port, userName, passwordMethod, keyboardMethod)
        {
            Timeout = ConnectTimeout,
        };
        var hostKeyMismatch = false;
        var client = new SftpClient(connection);
        client.HostKeyReceived += (_, hostKey) =>
        {
            hostKey.CanTrust = endpoint.MatchesHostKey(hostKey.HostKeyName, hostKey.HostKey);
            if (!hostKey.CanTrust) hostKeyMismatch = true;
        };
        try
        {
            client.Connect();
        }
        catch (SshAuthenticationException)
        {
            client.Dispose();
            return AuthenticationResult.Failure("invalid-credentials");
        }
        catch (Exception error) when (error is SshConnectionException or SshOperationTimeoutException or SocketException)
        {
            client.Dispose();
            return hostKeyMismatch
                ? AuthenticationResult.Failure("host-key-mismatch", StatusCodes.Status502BadGateway)
                : AuthenticationResult.Failure("endpoint-unavailable", StatusCodes.Status503ServiceUnavailable);
        }
        return AuthenticationResult.Success(new SftpFileSystemSession(client, paths, userName, ResolveHome(client, userName)));
    }

    // The SFTP server starts in the account's home directory, but SFTP reports no absolute path
    // for it. Probe the conventional locations; fall back to the server root when access fails.
    private static string ResolveHome(SftpClient client, string userName)
    {
        var candidates = userName == "root" ? new[] { "/root" } : new[] { $"/home/{userName}" };
        foreach (var candidate in candidates)
        {
            try
            {
                if (client.GetAttributes(candidate).IsDirectory) return candidate;
            }
            catch (Exception error) when (error is SshException or SocketException)
            {
            }
        }
        return "/";
    }
}
