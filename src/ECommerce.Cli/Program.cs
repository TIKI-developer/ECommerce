using ECommerce.Application.Integration;
using ECommerce.Application.Integration.Input;
using ECommerce.Application.OrderContext;
using ECommerce.Application.WarehouseContext;
using ECommerce.Core.Chain;
using ECommerce.Core.Errors;

namespace ECommerce.Cli;

internal class Program
{
    private static void Main(string[] args)
    {
        var warehouse = Warehouse.Create([], 100);
        using var facade = new ShopFacade(warehouse, OrderManager.Create());
        var parser = new ShopCommandParser(HandlerChain.Build<ECommerce.Core.Parsing.CommandLine, IShopCommand>(
            new LoggingInputHandler(),
            new ProductInputHandler(),
            new OrderInputHandler(),
            new InformationInputHandler()));

        Console.WriteLine("Магазин и склад. Введите help для списка команд, exit для выхода.");
        while (true)
        {
            Console.Write("> ");
            var input = Console.ReadLine();
            if (input is null || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            try
            {
                var command = parser.Parse(input);
                Console.WriteLine(facade.Execute(command, input));
            }
            catch (UnknownCommandException exception)
            {
                facade.LogError(exception);
                Console.WriteLine(exception.Message);
            }
            catch (InvalidCommandArgumentsException exception)
            {
                facade.LogError(exception);
                Console.WriteLine(exception.Message);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or KeyNotFoundException or IOException or UnauthorizedAccessException)
            {
                facade.LogError(exception);
                Console.WriteLine($"Ошибка предметной области: {exception.Message}");
            }
            catch (Exception exception)
            {
                facade.LogError(exception);
                Console.WriteLine("Внутренняя ошибка. Подробности записаны в лог.");
            }
        }
    }
}
