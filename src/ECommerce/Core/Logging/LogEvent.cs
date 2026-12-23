namespace ECommerce.Core.Logging;

public enum LogLevel
{
    Info,
    Warning,
    Error,
    Alert
}

public readonly record struct LogEvent
{
    public DateTimeOffset Timestamp { get; }
    public LogLevel Level { get; }
    public string Source { get; }
    public string Message { get; }

    public LogEvent(LogLevel level, string source, string message, DateTimeOffset? timestamp = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentNullException.ThrowIfNull(message);
        Timestamp = timestamp ?? DateTimeOffset.UtcNow;
        Level = level;
        Source = source;
        Message = message;
    }

    /// <summary>Текущее время в формате ISO 8601.</summary>
    public static string GetCurrentTimestamp() => DateTimeOffset.Now.ToString("yyyy-MM-dd'T'HH:mm:ss");

    public static LogEvent Info(string source, string message) => new(LogLevel.Info, source, message);
    public static LogEvent Error(string source, string message) => new(LogLevel.Error, source, message);

    public override string ToString() => $"{Timestamp:O};{Level};{Source};{Message}";
}
