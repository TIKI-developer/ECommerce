using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging;

public sealed class NullLogger : ILogger
{
    public void Log(LogEvent entry) { }
    public void Write(string formattedEntry) { }
    public void SetFormatter(ILogFormatter formatter) { }
}
