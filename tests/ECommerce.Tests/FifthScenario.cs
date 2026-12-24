using ECommerce.Application;
using ECommerce.Cli.Core;
using ECommerce.Core.Logging;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.WarehouseContext;
using ECommerce.Persistence;

namespace ECommerce.Tests;

/// <summary>Сериализация полного состояния магазина: сохранение, загрузка и повреждённый файл.</summary>
internal sealed class FifthScenario : Scenario
{
    private const string SaveFile = "lab5-state.sav";
    private readonly ShopCommandParser _parser = CommandChain.CreateParser();
    private ShopFacade _shop = null!;

    public override void Run()
    {
        Console.WriteLine("\n=== Сценарий 5: сохранение и загрузка состояния ===");
        File.Delete(SaveFile);

        using var logger = new LoggingProxy(new NullLogger());
        _shop = new ShopFacade(Warehouse.Create([], 100), OrderManager.Create(), logger);

        Console.WriteLine("\n--- 1. Сохранение каталога и активного заказа ---");
        Do("add product smartphone \"Phone\" 1000 5 0.2");
        var productId = _shop.Warehouse.Single().Id;
        Do($"create order \"Ivan\" {productId}:1 courier percent:10 cashback:5");
        var orderId = _shop.Orders.Orders.Single().Id;
        Do($"confirm payment {orderId}");
        var paidTotal = _shop.Orders.GetOrderById(orderId).TotalPrice.Value;
        Check(paidTotal == 1400m, "процентная скидка и доставка учтены в оплате");
        Check(_shop.Orders.GetBonus("Ivan") == 45m, "кэшбэк начислен клиенту");
        var memento = _shop.CreateMemento();
        Check(memento.ActiveDiscounts.Count == 2, "активные скидки включены в снимок");
        var exposedOrder = memento.OrdersData.Single();
        var savedLinePrice = exposedOrder.Items[0].PriceAtOrder;
        exposedOrder.Items[0] = exposedOrder.Items[0] with { PriceAtOrder = savedLinePrice + 1m };
        Check(memento.OrdersData.Single().Items[0].PriceAtOrder == savedLinePrice,
            "вложенные данные снимка защищены независимым глубоким копированием");
        Do($"save {SaveFile}");
        Check(File.Exists(SaveFile) && FileValidator.Validate(SaveFile), "файл сохранён и прошёл проверку целостности");

        Console.WriteLine("\n--- 2. Загрузка и полная замена состояния ---");
        Do($"change price {productId} 2500");
        Do("add product bread \"Bread\" 50 2 0.3");
        Do($"load {SaveFile}");
        Check(_shop.Warehouse.Count == 1, "каталог заменён данными из снимка");
        Check(_shop.Warehouse.FindById(productId)!.Price.Value == 1000m, "цена товара восстановлена");
        Check(_shop.Orders.GetOrderById(orderId).Status == OrderStatus.Paid, "история и статус заказа восстановлены");
        Check(_shop.Orders.GetOrderById(orderId).TotalPrice.Value == paidTotal, "зафиксированная сумма оплаты и скидка восстановлены");
        Check(_shop.CreateMemento().ActiveDiscounts.Count == 2, "активные скидки восстановлены");
        Check(_shop.Orders.GetBonus("Ivan") == 45m, "баланс кэшбэка восстановлен");
        Check(_shop.Orders.ActiveOrderCount == 1, "счётчик активных заказов восстановлен");

        Console.WriteLine("\n--- 3. Сохранение нескольких складов ---");
        Do($"cancel order {orderId}");
        Do("add warehouse secondary 10");
        Do($"transfer product {productId} secondary");
        Do($"save {SaveFile}");
        Do("transfer product " + productId + " main");
        Do($"load {SaveFile}");
        Check(_shop.ShowProducts("secondary").Contains("Phone", StringComparison.Ordinal), "остаток и размещение на втором складе восстановлены");

        Console.WriteLine("\n--- 4. Повреждённый файл не меняет рабочую модель ---");
        var previousSecondaryView = _shop.ShowProducts("secondary");
        var bytes = File.ReadAllBytes(SaveFile);
        bytes[^1] ^= 0x01;
        File.WriteAllBytes(SaveFile, bytes);
        Check(!FileValidator.Validate(SaveFile), "контрольная сумма повреждённого файла отклонена");

        try
        {
            Do($"load {SaveFile}");
            throw new InvalidOperationException("Повреждённый файл неожиданно загрузился.");
        }
        catch (ArgumentException)
        {
            Check(
                _shop.ShowProducts("secondary") == previousSecondaryView,
                "после ошибки загрузки рабочее состояние осталось без изменений");
        }

        File.Delete(SaveFile);
        Console.WriteLine("\n=== Все проверки сценария 5 пройдены ===");
    }

    private void Do(string input)
    {
        Console.WriteLine($"> {input}");
        Console.WriteLine(_shop.ProcessInput(input, _parser.Parse));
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
