using Pageway.Explorer.Linux;

namespace Pageway.Explorer.Tests;

public sealed class SshEndpointTests
{
    [Theory]
    [InlineData("", 22)]
    [InlineData("#Port 2222\n", 22)]
    [InlineData("Port 22\n", 22)]
    [InlineData("Port 2222\n", 2222)]
    [InlineData("Port 22\nPort 7173\n", 7173)]
    [InlineData("port 2200 # trailing comment\n", 2200)]
    [InlineData("Port 0\n", 22)]
    [InlineData("Port 65536\n", 22)]
    [InlineData("Port notanumber\n", 22)]
    public void ParsesSshdPort(string config, int expected)
    {
        Assert.Equal(expected, SshEndpoint.ParseSshdPort(config));
    }

    [Fact]
    public void ParsesHostKeyLine()
    {
        var key = SshEndpoint.ParseHostKeyLine("ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIEJCQkJCQkJCQkJCQkJCQkJCQkJCQkJCQkJCQkJCQkJC example@host");
        Assert.NotNull(key);
        Assert.Equal("ssh-ed25519", key.Algorithm);
        Assert.Equal(51, key.Blob.Length);
        Assert.Equal("ssh-ed25519", System.Text.Encoding.ASCII.GetString(key.Blob, 4, 11));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ssh-ed25519")]
    [InlineData("ssh-ed25519 notbase64! comment")]
    public void RejectsMalformedHostKeyLines(string line)
    {
        Assert.Null(SshEndpoint.ParseHostKeyLine(line));
    }
}
