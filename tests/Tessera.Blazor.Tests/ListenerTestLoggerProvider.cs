using Microsoft.Extensions.Logging;

namespace Tessera.Blazor.Tests;

internal sealed class ListenerTestLoggerProvider : ILoggerProvider
{
    public List<string> Errors { get; } = [];
    public ILogger CreateLogger(string categoryName) => new ListenerTestLogger(Errors);
    public void Dispose() { }

    private sealed class ListenerTestLogger(List<string> errors) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (level >= LogLevel.Error) errors.Add(formatter(state, exception) + " " + exception);
        }
    }
}
