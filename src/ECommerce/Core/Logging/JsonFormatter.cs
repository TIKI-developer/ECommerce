using System.Text.Json;
using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging;

public sealed class JsonFormatter : ILogFormatter
{
    public string Format(LogEvent entry) => JsonSerializer.Serialize(new
    {
        timestamp = entry.Timestamp,
        level = entry.Level.ToString().ToUpperInvariant(),
        source = entry.Source,
        message = entry.Message
    });
}
