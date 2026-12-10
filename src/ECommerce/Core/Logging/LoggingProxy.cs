using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging;

public sealed class LoggingProxy : ILogger, IDisposable
{
    private ILogger _currentLogger;
    private ILogFormatter _formatter;
    private bool _disposed;

    public LoggingProxy(ILogger? logger = null, ILogFormatter? formatter = null)
    {
        _currentLogger = logger ?? new ConsoleLogger();
        _formatter = formatter ?? new TextFormatter();
    }

    public ILogger CurrentLogger => _currentLogger;
    public ILogFormatter Formatter => _formatter;

    public void Log(LogEvent entry)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _currentLogger.Write(_formatter.Format(entry));
    }

    public void Write(string formattedEntry)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _currentLogger.Write(formattedEntry);
    }

    public void SetLogger(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (ReferenceEquals(_currentLogger, logger))
        {
            return;
        }

        if (_currentLogger is IDisposable disposable)
        {
            disposable.Dispose();
        }

        _currentLogger = logger;
    }

    public void SetFormatter(ILogFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        ObjectDisposedException.ThrowIf(_disposed, this);
        _formatter = formatter;
    }

    public void SetLoggerFromString(string type, string? filePath = null)
    {
        ILogger logger = type.ToLowerInvariant() switch
        {
            "console" => new ConsoleLogger(),
            "null" => new NullLogger(),
            "file" when !string.IsNullOrWhiteSpace(filePath) => new FileLogger(filePath),
            "file" => throw new ArgumentException("Для file требуется имя файла.", nameof(filePath)),
            _ => throw new ArgumentException($"Неизвестный тип логгера: {type}.", nameof(type))
        };
        SetLogger(logger);
    }

    public void SetFormatterFromString(string format) => SetFormatter(LogFormatterFactory.Create(format));

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_currentLogger is IDisposable disposable)
        {
            disposable.Dispose();
        }

        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
