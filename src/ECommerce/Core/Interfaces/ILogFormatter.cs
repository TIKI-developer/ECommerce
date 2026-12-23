using ECommerce.Core.Logging;

namespace ECommerce.Core.Interfaces;

public interface ILogFormatter
{
    string Format(LogEvent entry);
}
