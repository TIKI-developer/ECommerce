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
        WriteFormatted(_formatter.Format(entry));
    }

    public void Write(string formattedEntry)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        WriteFormatted(formattedEntry);
    }

    public void SetLogger(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (ReferenceEquals(_currentLogger, logger))
        {
            return;
        }

        logger.SetFormatter(_formatter);
        DisposeTarget(_currentLogger);
        _currentLogger = logger;
    }

    public void SetFormatter(ILogFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        ObjectDisposedException.ThrowIf(_disposed, this);
        _currentLogger.SetFormatter(formatter);
        _formatter = formatter;
    }

    public void SetLoggerFromString(string type, string? filePath = null)
    {
        // Повторное открытие уже открытого файла не требуется.
        if (type.Equals("file", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(filePath)
            && _currentLogger is FileLogger current
            && Path.GetFullPath(current.FilePath) == Path.GetFullPath(filePath))
        {
            return;
        }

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

        _disposed = true;
        try
        {
            DisposeTarget(_currentLogger);
        }
        finally
        {
            GC.SuppressFinalize(this);
        }
    }

    private void WriteFormatted(string formattedEntry)
    {
        try
        {
            _currentLogger.Write(formattedEntry);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            var failedLogger = _currentLogger;
            _currentLogger = new ConsoleLogger();
            Console.Error.WriteLine($"Не удалось записать лог в текущую цель: {exception.Message}");
            DisposeTarget(failedLogger);
            _currentLogger.Write(formattedEntry);
        }
    }

    private static void DisposeTarget(ILogger logger)
    {
        if (logger is not IDisposable disposable)
        {
            return;
        }

        try
        {
            disposable.Dispose();
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Не удалось закрыть цель логирования: {exception.Message}");
        }
    }
}
