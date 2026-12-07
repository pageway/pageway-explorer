using System.Runtime.Versioning;
using Pageway.Explorer.Windows;

namespace Pageway.Explorer.Tests;

[SupportedOSPlatform("windows")]
public sealed class WindowsUserNameTests
{
    [Theory]
    [InlineData("alice", "alice", ".")]
    [InlineData(@".\alice", "alice", ".")]
    [InlineData(@"CORP\bob", "bob", "CORP")]
    [InlineData("bob@corp.example", "bob@corp.example", null)]
    public void ParsesSupportedForms(string input, string user, string? domain)
    {
        Assert.True(WindowsAuthenticator.TryParseUserName(input, out var parsedUser, out var parsedDomain));
        Assert.Equal(user, parsedUser);
        Assert.Equal(domain, parsedDomain);
    }

    [Theory]
    [InlineData("")]
    [InlineData(@"\bob")]
    [InlineData(@"CORP\")]
    [InlineData(@"a\b\c")]
    [InlineData("@corp.example")]
    [InlineData("bob@")]
    [InlineData("a@b@c")]
    public void RejectsMalformedNames(string input) =>
        Assert.False(WindowsAuthenticator.TryParseUserName(input, out _, out _));
}
