using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Pageway.Explorer.Files;
using Pageway.Explorer.Hosting;

namespace Pageway.Explorer.Sessions;

public sealed class ExplorerSession
{
    private readonly CancellationTokenSource closing = new();
    private long lastSeenTicks;
    private int leases;
    private int closed;
    private int disposed;

    internal ExplorerSession(string key, string csrfToken, string origin, IFileSystemSession files, DateTimeOffset now)
    {
        Key = key;
        CsrfToken = csrfToken;
        Origin = origin;
        Files = files;
        Created = now;
        lastSeenTicks = now.UtcTicks;
    }

    public string Key { get; }
    public string CsrfToken { get; }
    public string Origin { get; }
    public IFileSystemSession Files { get; }
    public DateTimeOffset Created { get; }
    public CancellationToken Closing => closing.Token;
    public SemaphoreSlim IoGate { get; } = new(4, 4);
    internal DateTimeOffset LastSeen => new(Interlocked.Read(ref lastSeenTicks), TimeSpan.Zero);
    internal bool Busy => Volatile.Read(ref leases) > 0;
    internal bool IsClosed => Volatile.Read(ref closed) == 1;

    public void Touch(DateTimeOffset now) => Interlocked.Exchange(ref lastSeenTicks, now.UtcTicks);

    // A lease keeps the platform identity alive until running file operations finish.
    public Lease? TryAcquire(DateTimeOffset now)
    {
        Interlocked.Increment(ref leases);
        if (IsClosed)
        {
            Release();
            return null;
        }
        Touch(now);
        return new Lease(this);
    }

    internal void Close()
    {
        if (Interlocked.Exchange(ref closed, 1) == 1) return;
        closing.Cancel();
        if (Volatile.Read(ref leases) == 0) DisposeResources();
    }

    private void Release()
    {
        if (Interlocked.Decrement(ref leases) == 0 && IsClosed) DisposeResources();
    }

    private void DisposeResources()
    {
        if (Interlocked.Exchange(ref disposed, 1) == 1) return;
        Files.Dispose();
    }

    public sealed class Lease(ExplorerSession session) : IDisposable
    {
        private int released;
        public ExplorerSession Session { get; } = session;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref released, 1) == 0) Session.Release();
        }
    }
}

public sealed class SessionStore : IDisposable
{
    public const string HttpsCookie = "__Host-pageway-explorer";
    public const string HttpCookie = "pageway-explorer-http";

    private readonly ConcurrentDictionary<string, ExplorerSession> sessions = new(StringComparer.Ordinal);
    private readonly TimeProvider time;
    private readonly TimeSpan idle;
    private readonly TimeSpan lifetime;
    private readonly int capacity;
    private readonly ITimer sweeper;

    public SessionStore(ExplorerOptions options, TimeProvider time)
    {
        this.time = time;
        idle = TimeSpan.FromMinutes(options.SessionIdleMinutes);
        lifetime = TimeSpan.FromHours(options.SessionLifetimeHours);
        capacity = options.MaxSessions;
        sweeper = time.CreateTimer(_ => Sweep(), null, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
    }

    public int Count => sessions.Count;
    public TimeSpan Lifetime => lifetime;
    public DateTimeOffset Now => time.GetUtcNow();

    public static string CookieName(HttpRequest request) => request.IsHttps ? HttpsCookie : HttpCookie;
    public static string OriginOf(HttpRequest request) => $"{request.Scheme}://{request.Host.Value}".ToLowerInvariant();

    public (ExplorerSession Session, string Token)? Create(IFileSystemSession files, string origin)
    {
        if (sessions.Count >= capacity) Sweep();
        if (sessions.Count >= capacity) return null;
        var token = Base64Url(RandomNumberGenerator.GetBytes(32));
        var session = new ExplorerSession(Hash(token), Base64Url(RandomNumberGenerator.GetBytes(32)), origin, files, Now);
        sessions[session.Key] = session;
        return (session, token);
    }

    public ExplorerSession? Find(HttpRequest request)
    {
        var token = request.Cookies[CookieName(request)];
        if (string.IsNullOrEmpty(token) || token.Length > 64) return null;
        if (!sessions.TryGetValue(Hash(token), out var session)) return null;
        if (Expired(session, Now))
        {
            Remove(session);
            return null;
        }
        return session.Origin == OriginOf(request) ? session : null;
    }

    public void Remove(ExplorerSession session)
    {
        sessions.TryRemove(new KeyValuePair<string, ExplorerSession>(session.Key, session));
        session.Close();
    }

    public void Sweep()
    {
        var now = Now;
        foreach (var session in sessions.Values)
            if (Expired(session, now)) Remove(session);
    }

    private bool Expired(ExplorerSession session, DateTimeOffset now) =>
        session.IsClosed || now - session.Created >= lifetime || !session.Busy && now - session.LastSeen >= idle;

    public void Dispose()
    {
        sweeper.Dispose();
        foreach (var session in sessions.Values) Remove(session);
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(token)));

    private static string Base64Url(byte[] value) => System.Buffers.Text.Base64Url.EncodeToString(value);
}
