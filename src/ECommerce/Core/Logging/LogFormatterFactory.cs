using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging;

public static class LogFormatterFactory
{
    public static ILogFormatter Create(string format) => format.ToLowerInvariant() switch
    {
        "text" => new TextFormatter(),
        "json" => new JsonFormatter(),
        "csv" => new CsvFormatter(),
        _ => throw new ArgumentException($"Неизвестный формат логирования: {format}.", nameof(format))
    };
}
