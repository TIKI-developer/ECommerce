using System.Globalization;
using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging;

public sealed class TextFormatter : ILogFormatter
{
    public string Format(LogEvent entry) =>
        $"[{entry.Timestamp.ToLocalTime():yyyy-MM-dd HH:mm:ss}] [{entry.Level.ToString().ToUpperInvariant()}] [{entry.Source}] {entry.Message}";
}
