using ECommerce.Application;
using ECommerce.Cli.Core;
using ECommerce.Cli.Core.Errors;
using ECommerce.Core.Logging;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.WarehouseContext;

namespace ECommerce.Cli;

internal class Program
{
    private static void Main()
    {
        // using закрывает файл журнала при выходе и при исключении.
        using var logger = new LoggingProxy();
        var facade = new ShopFacade(Warehouse.Create([], 100), OrderManager.Create(), logger);
        var parser = CommandChain.CreateParser();

        Console.WriteLine("Магазин и склад. Введите help для списка команд, exit для выхода.");

        while (true)
        {
            Console.Write("> ");
            var input = Console.ReadLine()?.Trim();

            if (input is null || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            if (input.Length == 0)
            {
                continue;
            }

            try
            {
                Console.WriteLine(facade.ProcessInput(input, parser.Parse));
            }
            catch (InputException exception)
            {
                Console.WriteLine(exception.Message);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException
                or KeyNotFoundException or OverflowException or IOException or UnauthorizedAccessException)
            {
                Console.WriteLine($"Ошибка: {exception.Message}");
            }
        }
    }
}
