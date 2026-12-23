using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;

namespace ECommerce.Application;

/// <summary>Единое место регистрации ошибок.</summary>
public sealed class ErrorHandler(ILogger logger)
{
    public void ReportError(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        logger.Log(LogEvent.Error("ERROR", exception.Message));
    }
}
