using System.Text;

namespace Pageway.Explorer.Hosting;

public static class FileLogging
{
    public static void AddFile(this ILoggingBuilder logging, string path) =>
        logging.AddProvider(new FileLoggerProvider(path));

    public static void AddFile(this ILoggerFactory factory, string path) =>
        factory.AddProvider(new FileLoggerProvider(path));

    private sealed class FileLoggerProvider : ILoggerProvider
    {
        private readonly StreamWriter writer;
        private readonly object gate = new();

        public FileLoggerProvider(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
        }

        public ILogger CreateLogger(string categoryName) => new Logger(categoryName, this);

        public void Dispose() => writer.Dispose();

        private void Write(string message)
        {
            lock (gate) writer.WriteLine(message);
        }

        private sealed class Logger : ILogger
        {
            private readonly string category;
            private readonly FileLoggerProvider owner;

            public Logger(string category, FileLoggerProvider owner)
            {
                this.category = category;
                this.owner = owner;
            }

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{logLevel}] {category}: {formatter(state, exception)}";
                if (exception is not null) line += Environment.NewLine + exception;
                owner.Write(line);
            }
        }
    }
}
