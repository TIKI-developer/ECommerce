using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging;

public sealed class CsvFormatter : ILogFormatter
{
    public string Format(LogEvent entry) => string.Join(';',
        entry.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
        entry.Level.ToString().ToUpperInvariant(),
        Clean(entry.Source),
        Clean(entry.Message));

    private static string Clean(string value) => value.Replace(';', ' ').Replace('\r', ' ').Replace('\n', ' ');
}
