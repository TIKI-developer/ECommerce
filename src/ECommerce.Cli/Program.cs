using ECommerce.Application;
using ECommerce.Cli.Core;
using ECommerce.Cli.Core.Errors;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.WarehouseContext;

namespace ECommerce.Cli;

internal class Program
{
    private static void Main()
    {
        var facade = new ShopFacade(Warehouse.Create([], 100), OrderManager.Create());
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
                Console.WriteLine(facade.Execute(parser.Parse(input)));
            }
            catch (InputException exception)
            {
                Console.WriteLine(exception.Message);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException
                or KeyNotFoundException or OverflowException)
            {
                Console.WriteLine($"Ошибка: {exception.Message}");
            }
        }
    }
}
