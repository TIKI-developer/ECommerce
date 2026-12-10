using ECommerce.Application.Integration;
using ECommerce.Application.OrderContext;
using ECommerce.Application.WarehouseContext;

namespace ECommerce.Cli;

internal class Program
{
    private static void Main(string[] args)
    {
        var warehouse = Warehouse.Create([], 100);
        var facade = new ShopFacade(warehouse, OrderManager.Create());
        var chain = new CommandChain([
            new LoggingCommandHandler(),
            new ProductCommandHandler(),
            new OrderCommandHandler(),
            new InformationCommandHandler()
        ]);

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
                var command = chain.Create(input);
                Console.WriteLine(facade.Execute(command, input));
            }
            catch (Exception exception) when (exception is FormatException or ArgumentException or InvalidOperationException or KeyNotFoundException or IOException or UnauthorizedAccessException)
            {
                facade.LogError(exception);
                Console.WriteLine($"Ошибка: {exception.Message}");
            }
        }
    }
}
