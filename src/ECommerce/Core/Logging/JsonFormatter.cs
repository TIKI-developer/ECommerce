using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging;

public sealed class JsonFormatter : ILogFormatter
{
    // Кириллица пишется как есть, спецсимволы экранирует сериализатор.
    private static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string Format(LogEvent entry) => JsonSerializer.Serialize(new
    {
        timestamp = entry.Timestamp.ToLocalTime().ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
        level = entry.Level.ToString().ToUpperInvariant(),
        source = entry.Source,
        message = entry.Message
    }, Options);
}
