using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging;

public sealed class ConsoleLogger : ILogger
{
    private ILogFormatter _formatter;

    public ConsoleLogger(ILogFormatter? formatter = null) => _formatter = formatter ?? new TextFormatter();

    public void SetFormatter(ILogFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        _formatter = formatter;
    }

    public void Log(LogEvent entry) => Write(_formatter.Format(entry));

    public void Write(string formattedEntry) => Console.WriteLine(formattedEntry);
}
