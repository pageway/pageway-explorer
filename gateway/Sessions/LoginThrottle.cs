using System.Net;

namespace Pageway.Explorer.Sessions;

public sealed class LoginThrottle(TimeProvider time)
{
    private const int MaxFailures = 10;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);
    private readonly Dictionary<IPAddress, Queue<DateTimeOffset>> failures = [];
    private readonly Lock gate = new();

    public SemaphoreSlim Concurrency { get; } = new(4, 4);

    public TimeSpan? RetryAfter(IPAddress? client)
    {
        if (client is null) return null;
        lock (gate)
        {
            if (!failures.TryGetValue(client, out var queue)) return null;
            Trim(queue, time.GetUtcNow());
            if (queue.Count == 0) failures.Remove(client);
            return queue.Count >= MaxFailures ? queue.Peek() + Window - time.GetUtcNow() : null;
        }
    }

    public void Failed(IPAddress? client)
    {
        if (client is null) return;
        lock (gate)
        {
            if (failures.Count > 4096) failures.Clear();
            if (!failures.TryGetValue(client, out var queue)) failures[client] = queue = new Queue<DateTimeOffset>();
            queue.Enqueue(time.GetUtcNow());
            Trim(queue, time.GetUtcNow());
        }
    }

    public void Succeeded(IPAddress? client)
    {
        if (client is null) return;
        lock (gate) failures.Remove(client);
    }

    private static void Trim(Queue<DateTimeOffset> queue, DateTimeOffset now)
    {
        while (queue.Count > 0 && now - queue.Peek() >= Window) queue.Dequeue();
        while (queue.Count > MaxFailures) queue.Dequeue();
    }
}
