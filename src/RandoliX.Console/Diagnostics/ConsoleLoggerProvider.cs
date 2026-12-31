using Microsoft.Extensions.Logging;

namespace RandoliX.Console.Diagnostics;

public sealed class ConsoleLoggerProvider : ILoggerProvider
{
    private readonly TextWriter _standardOutput;
    private readonly TextWriter _standardError;
    private readonly object _sync = new();

    public ConsoleLoggerProvider()
        : this(System.Console.Out, System.Console.Error)
    {
    }

    public ConsoleLoggerProvider(TextWriter standardOutput, TextWriter standardError)
    {
        ArgumentNullException.ThrowIfNull(standardOutput);
        ArgumentNullException.ThrowIfNull(standardError);

        _standardOutput = standardOutput;
        _standardError = standardError;
    }

    public ILogger CreateLogger(string categoryName)
    {
        ArgumentNullException.ThrowIfNull(categoryName);
        return new ConsoleLogger(_standardOutput, _standardError, _sync);
    }

    public void Dispose()
    {
    }

    private sealed class ConsoleLogger(
        TextWriter standardOutput,
        TextWriter standardError,
        object sync) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);

            if (!IsEnabled(logLevel))
            {
                return;
            }

            var message = formatter(state, exception);
            if (exception is not null)
            {
                message = string.IsNullOrEmpty(message)
                    ? exception.ToString()
                    : $"{message}{Environment.NewLine}{exception}";
            }

            var writer = logLevel >= LogLevel.Warning ? standardError : standardOutput;
            lock (sync)
            {
                writer.WriteLine(message);
                writer.Flush();
            }
        }
    }
}
