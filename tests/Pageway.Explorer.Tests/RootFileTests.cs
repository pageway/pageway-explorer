using System.Net;
using Microsoft.AspNetCore.Http;
using Pageway.Explorer.Hosting;

namespace Pageway.Explorer.Tests;

public sealed class RootFileTests
{
    [Theory]
    [InlineData("https", "192.168.1.20", "", "index.html")]
    [InlineData("http", "127.0.0.1", "", "index.html")]
    [InlineData("http", "::1", "", "index.html")]
    [InlineData("http", "::ffff:127.0.0.1", "", "index.html")]
    [InlineData("http", "192.168.1.20", "", "trust.html")]
    [InlineData("http", "::ffff:192.168.1.20", "", "trust.html")]
    [InlineData("http", "192.168.1.20", "?limited=1", "index.html")]
    [InlineData("http", "192.168.1.20", "?lang=en&limited=1", "index.html")]
    [InlineData("http", "192.168.1.20", "?limited=10", "trust.html")]
    [InlineData("http", "192.168.1.20", "?limited", "trust.html")]
    public void ChoosesTrustPageOnlyForRemoteHttp(string scheme, string remote, string query, string expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = scheme;
        context.Request.QueryString = new QueryString(query);
        context.Connection.RemoteIpAddress = IPAddress.Parse(remote);
        Assert.Equal(expected, WebEndpoints.RootFile(context));
    }
}
