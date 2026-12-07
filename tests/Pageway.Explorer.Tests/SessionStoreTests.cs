using Microsoft.AspNetCore.Http;
using Pageway.Explorer.Files;
using Pageway.Explorer.Hosting;
using Pageway.Explorer.Sessions;

namespace Pageway.Explorer.Tests;

public sealed class SessionStoreTests : IDisposable
{
    private const string Origin = "https://my-pc:7174";
    private readonly ManualTime time = new();
    private readonly SessionStore store;

    public SessionStoreTests() => store = new SessionStore(new ExplorerOptions { MaxSessions = 2 }, time);

    public void Dispose() => store.Dispose();

    [Fact]
    public void FindsSessionOnlyWithMatchingCookieAndOrigin()
    {
        var (session, token) = store.Create(new FakeFiles(), Origin)!.Value;
        Assert.Same(session, store.Find(Request("https", "my-pc:7174", SessionStore.HttpsCookie, token)));
        Assert.Same(session, store.Find(Request("https", "MY-PC:7174", SessionStore.HttpsCookie, token)));
        Assert.Null(store.Find(Request("https", "192.168.1.2:7174", SessionStore.HttpsCookie, token)));
        Assert.Null(store.Find(Request("http", "my-pc:7174", SessionStore.HttpCookie, token)));
        Assert.Null(store.Find(Request("https", "my-pc:7174", SessionStore.HttpCookie, token)));
        Assert.Null(store.Find(Request("https", "my-pc:7174", SessionStore.HttpsCookie, token + "x")));
    }

    [Fact]
    public void IdleSessionExpiresButActivityExtendsIt()
    {
        var (_, token) = store.Create(new FakeFiles(), Origin)!.Value;
        time.Advance(TimeSpan.FromMinutes(29));
        var session = store.Find(Request("https", "my-pc:7174", SessionStore.HttpsCookie, token))!;
        session.Touch(store.Now);
        time.Advance(TimeSpan.FromMinutes(29));
        Assert.NotNull(store.Find(Request("https", "my-pc:7174", SessionStore.HttpsCookie, token)));
        time.Advance(TimeSpan.FromMinutes(1));
        Assert.Null(store.Find(Request("https", "my-pc:7174", SessionStore.HttpsCookie, token)));
        Assert.Equal(0, store.Count);
    }

    [Fact]
    public void RunningOperationDefersIdleExpiryButNotLifetime()
    {
        var files = new FakeFiles();
        var (session, token) = store.Create(files, Origin)!.Value;
        using var lease = session.TryAcquire(store.Now)!;
        time.Advance(TimeSpan.FromHours(2));
        Assert.NotNull(store.Find(Request("https", "my-pc:7174", SessionStore.HttpsCookie, token)));
        time.Advance(TimeSpan.FromHours(10));
        Assert.Null(store.Find(Request("https", "my-pc:7174", SessionStore.HttpsCookie, token)));
        Assert.True(session.Closing.IsCancellationRequested);
        Assert.Equal(0, files.Disposed);
        lease.Dispose();
        Assert.Equal(1, files.Disposed);
    }

    [Fact]
    public void ClosingWaitsForLeasesAndDisposesOnce()
    {
        var files = new FakeFiles();
        var (session, _) = store.Create(files, Origin)!.Value;
        var first = session.TryAcquire(store.Now)!;
        var second = session.TryAcquire(store.Now)!;
        store.Remove(session);
        Assert.Null(session.TryAcquire(store.Now));
        first.Dispose();
        first.Dispose();
        Assert.Equal(0, files.Disposed);
        second.Dispose();
        store.Remove(session);
        Assert.Equal(1, files.Disposed);
    }

    [Fact]
    public void CapacityIsEnforcedAfterSweepingExpiredSessions()
    {
        Assert.NotNull(store.Create(new FakeFiles(), Origin));
        Assert.NotNull(store.Create(new FakeFiles(), Origin));
        Assert.Null(store.Create(new FakeFiles(), Origin));
        time.Advance(TimeSpan.FromMinutes(30));
        Assert.NotNull(store.Create(new FakeFiles(), Origin));
        Assert.Equal(1, store.Count);
    }

    [Fact]
    public void OriginIsNormalized()
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("My-PC", 7174);
        Assert.Equal("https://my-pc:7174", SessionStore.OriginOf(context.Request));
        Assert.Equal(SessionStore.HttpsCookie, SessionStore.CookieName(context.Request));
        context.Request.Scheme = "http";
        Assert.Equal(SessionStore.HttpCookie, SessionStore.CookieName(context.Request));
    }

    private static HttpRequest Request(string scheme, string host, string cookie, string token)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = scheme;
        context.Request.Host = new HostString(host);
        context.Request.Headers.Cookie = $"{cookie}={token}";
        return context.Request;
    }

    private sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(TimeSpan value) => now += value;
    }

    private sealed class FakeFiles : IFileSystemSession
    {
        public int Disposed;
        public string UserName => "tester";
        public Task<IReadOnlyList<LocationEntry>> GetLocationsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task ListDirectoryAsync(string path, IDirectorySink sink, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Dispose() => Disposed++;
    }
}
