using System.Text;
using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging;

public sealed class FileLogger : ILogger, IDisposable
{
    private readonly object _sync = new();
    private ILogFormatter _formatter;
    private StreamWriter? _writer;
    private bool _disposed;

    public string FilePath { get; }

    public FileLogger(string filePath, ILogFormatter? formatter = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        filePath = filePath.Trim();
        if (filePath.Length >= 2 && filePath[0] == '"' && filePath[^1] == '"')
        {
            filePath = filePath[1..^1];
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Имя файла логирования не может быть пустым.", nameof(filePath));
        }

        if (Directory.Exists(filePath))
        {
            throw new ArgumentException(
                $"Путь '{filePath}' является каталогом. Для file укажите полный путь к файлу, например '{Path.Combine(filePath, "shop.log")}'.",
                nameof(filePath));
        }

        FilePath = filePath;
        _formatter = formatter ?? new TextFormatter();
        _writer = new StreamWriter(filePath, append: true, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
        {
            AutoFlush = true
        };
    }

    public void SetFormatter(ILogFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        _formatter = formatter;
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

            try
            {
                _writer?.Dispose();
            }
            finally
            {
                _writer = null;
                _disposed = true;
            }
        }

        GC.SuppressFinalize(this);
    }
}
