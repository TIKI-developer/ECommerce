using ECommerce.Core.Logging;

namespace ECommerce.Core.Interfaces
{
    public interface ILogger
    {
        void Log(LogEvent entry);

        void Log(string source, string message) => Log(LogEvent.Info(source, message));

        void Write(string formattedEntry);

        void SetFormatter(ILogFormatter formatter);
    }
}
