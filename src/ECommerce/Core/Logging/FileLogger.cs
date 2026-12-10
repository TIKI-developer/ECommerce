using System.Text;
using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging;

public sealed class FileLogger : ILogger, IDisposable
{
    private readonly object _sync = new();
    private readonly ILogFormatter _formatter;
    private StreamWriter? _writer;
    private bool _disposed;

    public string FilePath { get; }

    public FileLogger(string filePath, ILogFormatter? formatter = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        FilePath = filePath;
        _formatter = formatter ?? new TextFormatter();
        _writer = new StreamWriter(filePath, append: true, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
        {
            AutoFlush = true
        };
    }

    public void Log(LogEvent entry) => Write(_formatter.Format(entry));

    public void Write(string formattedEntry)
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _writer!.WriteLine(formattedEntry);
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _writer?.Dispose();
            _writer = null;
            _disposed = true;
        }

        GC.SuppressFinalize(this);
    }
}
