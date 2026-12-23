using System.Text;
using System.Text.Json;
using ECommerce.Application;
using ECommerce.Cli.Core;
using ECommerce.Core.Logging;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.WarehouseContext;

namespace ECommerce.Tests;

/// <summary>Логирование: форматы (Адаптер), переключение целей (Прокси), работа с файлом.</summary>
internal class FourthScenario : Scenario
{
    private const string LogFile = "logs.json";

    private readonly ShopCommandParser _parser = CommandChain.CreateParser();
    private ShopFacade _shop = null!;

    public override void Run()
    {
        Console.WriteLine("\n=== Сценарий 4: логирование ===");
        File.Delete(LogFile);

        using var logger = new LoggingProxy();
        _shop = new ShopFacade(Warehouse.Create([], 100), OrderManager.Create(), logger);

        Console.WriteLine("\n--- Пример 1. Консоль, текст ---");
        Do("set_logger console");
        Do("set_format text");
        Do("add product smartphone \"Phone\" 100 2 0.2");
        var phone = _shop.Warehouse.Last().Id;
        Do($"create order \"Client\" {phone}:1 courier");
        var order = _shop.Orders.Orders.Last().Id;

        Console.WriteLine("\n--- Пример 2. Файл, JSON ---");
        Do($"set_logger file {LogFile}");
        Do("set_format json");
        Do($"change price {phone} 850");

        Console.WriteLine("\n--- Пример 3. Ошибка, отключение и включение ---");
        Do($"ship order {order}");
        Do("set_logger null");
        CheckLogFile();
        Do($"cancel order {order}");
        Do("set_logger console");
        Do("set_format text");
        Do("status");

        Console.WriteLine("\n--- Пример 4. Переключение форматов ---");
        Do("set_format csv");
        Do("show warehouse main");
        Do("set_format text");
        Do("show warehouse main");

        Console.WriteLine("\n--- Ошибка записи и строковое представление ---");
        Do("set_logger file missing-directory/shop.log");
        CheckParsing(phone, order);
        Console.WriteLine("\n=== Все проверки сценария 4 пройдены ===");
    }

    private void Do(string input)
    {
        Console.WriteLine($"> {input}");
        try
        {
            Console.WriteLine(_shop.ProcessInput(input, _parser.Parse));
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException)
        {
            Console.WriteLine($"Ошибка: {exception.Message}");
        }
    }

    private static void CheckLogFile()
    {
        // FileShare.None откроет файл только после его закрытия прокси.
        using var stream = new FileStream(LogFile, FileMode.Open, FileAccess.Read, FileShare.None);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        Console.WriteLine($"Содержимое {LogFile}:");
        var sources = new HashSet<string>();
        while (reader.ReadLine() is { } line)
        {
            Console.WriteLine(line);

            // Команда set_format json записывается ещё в прежнем (текстовом) формате.
            if (line.StartsWith('{'))
            {
                using var json = JsonDocument.Parse(line);
                sources.Add(json.RootElement.GetProperty("source").GetString()!);
            }
        }

        Check(sources.IsSupersetOf(["USER", "PRICE", "WAREHOUSE", "ERROR"]), "файл закрыт, записи в формате JSON");
    }

    private void CheckParsing(ProductId phone, OrderId order)
    {
        var product = _shop.Warehouse.FindById(phone)!;
        Check(Product.Parse(product.ToString()).Name == product.Name, "Product читается из строки");
        Check(Order.Parse(_shop.Orders.GetOrderById(order).ToString()!).Id == order.Value, "Order читается из строки");
        Check(Warehouse.Parse(_shop.Warehouse.ToString()).Size == 1, "Warehouse читается из строки");
        Check(!Product.TryParse("не товар", out _), "неверная строка отклоняется");
    }

    private static void Check(bool condition, string description)
    {
        if (!condition)
        {
            throw new InvalidOperationException($"Проверка не пройдена: {description}");
        }

        Console.WriteLine($"[OK] {description}");
    }
}
