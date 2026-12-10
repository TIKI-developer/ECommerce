using ECommerce.Core.Interfaces;

namespace ECommerce.Core.Logging
{
    public static class LoggingFacade
    {
        public static ILogger Logger { get; set; } = new ConsoleLogger();

        public static void Order(string message) => Logger.Log("ORDER", message);
        public static void Delivery(string message) => Logger.Log("DELIVERY", message);
        public static void Discount(string message) => Logger.Log("DISCOUNT", message);
        public static void Manager(string message) => Logger.Log("MANAGER", message);
    }
}
