using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using Pageway.Explorer.Sessions;

namespace Pageway.Explorer.Windows;

[SupportedOSPlatform("windows")]
internal sealed partial class WindowsAuthenticator(WindowsPaths paths) : IAccountAuthenticator
{
    private const int LogonNetworkCleartext = 8;
    private const int ProviderDefault = 0;

    public string Platform => "windows";

    public Task<AuthenticationResult> AuthenticateAsync(string userName, string password, CancellationToken cancellationToken) =>
        Task.Run(() => Authenticate(userName, password), cancellationToken);

    // Plain names are local accounts; domain accounts must be written as DOMAIN\user or a UPN.
    internal static bool TryParseUserName(string value, out string user, out string? domain)
    {
        user = value;
        domain = ".";
        var separator = value.IndexOf('\\');
        if (separator >= 0)
        {
            domain = value[..separator];
            user = value[(separator + 1)..];
            return domain.Length > 0 && user.Length > 0 && !user.Contains('\\');
        }
        if (value.Contains('@'))
        {
            domain = null;
            return value.IndexOf('@') > 0 && value.IndexOf('@') == value.LastIndexOf('@') && !value.EndsWith('@');
        }
        return value.Length > 0;
    }

    private AuthenticationResult Authenticate(string userName, string password)
    {
        if (!TryParseUserName(userName, out var user, out var domain))
            return AuthenticationResult.Failure("invalid-user-name", StatusCodes.Status400BadRequest);
        if (!LogonUser(user, domain, password, LogonNetworkCleartext, ProviderDefault, out var handle))
            return Failure(Marshal.GetLastPInvokeError());
        using var token = new SafeAccessTokenHandle(handle);
        var identity = new WindowsIdentity(token.DangerousGetHandle());
        return AuthenticationResult.Success(new WindowsFileSystemSession(identity, paths));
    }

    private static AuthenticationResult Failure(int error) => error switch
    {
        1326 => AuthenticationResult.Failure("invalid-credentials"),
        1327 => AuthenticationResult.Failure("account-restricted", StatusCodes.Status403Forbidden),
        1328 => AuthenticationResult.Failure("logon-hours", StatusCodes.Status403Forbidden),
        1329 => AuthenticationResult.Failure("workstation-restricted", StatusCodes.Status403Forbidden),
        1330 => AuthenticationResult.Failure("password-expired", StatusCodes.Status403Forbidden),
        1907 => AuthenticationResult.Failure("password-must-change", StatusCodes.Status403Forbidden),
        1331 => AuthenticationResult.Failure("account-disabled", StatusCodes.Status403Forbidden),
        1793 => AuthenticationResult.Failure("account-expired", StatusCodes.Status403Forbidden),
        1909 => AuthenticationResult.Failure("account-locked", StatusCodes.Status403Forbidden),
        1385 => AuthenticationResult.Failure("logon-type-denied", StatusCodes.Status403Forbidden),
        1311 or 1787 or 1788 or 1789 => AuthenticationResult.Failure("domain-unavailable", StatusCodes.Status503ServiceUnavailable),
        _ => AuthenticationResult.Failure("logon-failed", StatusCodes.Status500InternalServerError),
    };

    [LibraryImport("advapi32.dll", EntryPoint = "LogonUserW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool LogonUser(string user, string? domain, string password, int logonType, int provider, out IntPtr token);
}
