using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging
{
    public sealed class ConsoleLogger : ILogger
    {
        public void Log(string source, string message)
            => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{source,-8}] {message}");
    }
}
