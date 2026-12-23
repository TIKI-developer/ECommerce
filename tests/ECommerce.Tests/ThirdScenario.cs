using ECommerce.Application;
using ECommerce.Application.Integration;
using ECommerce.Cli.Core;
using ECommerce.Cli.Core.Errors;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.WarehouseContext;

namespace ECommerce.Tests;

/// <summary>Интеграция: текст → цепочка → команда → фасад → посредник. С проверками.</summary>
internal class ThirdScenario : Scenario
{
    private readonly ShopFacade _shop = new(Warehouse.Create([], 100), OrderManager.Create());
    private readonly ShopCommandParser _parser = CommandChain.CreateParser();

    public override void Run()
    {
        Console.WriteLine("\n=== Сценарий 3: фасад, посредник, команды, цепочка ===");

        var (phone, milk) = ShowProductsAndPayment();
        ShowCancellationAndAtomicity(phone, milk);
        ShowErrorsAndUnavailableDelivery(phone);

        Console.WriteLine("\n=== Все проверки сценария 3 пройдены ===");
    }

    private (ProductId Phone, ProductId Milk) ShowProductsAndPayment()
    {
        Console.WriteLine("\n--- A. Товары, заказ, оплата, отправка ---");
        var phone = AddProduct("add product smartphone \"Учебный телефон\" 1000.00 3 0.2");
        var milk = AddProduct("add product milk \"Молоко\" 100 1 1");
        Do("show products");
        Do($"create order \"Покупатель\" {phone}:2 courier percent:10 cashback:5");
        var order = LastOrderId();
        Check(Stock(phone) == 1, "при создании зарезервированы 2 единицы");
        Fails($"create order \"Другой\" {phone}:2 pickup");
        Fails($"remove product {phone}");
        Fails($"ship order {order}");

        Do($"confirm payment {order}");
        var turnover = _shop.Orders.Turnover;
        var total = _shop.Orders.GetOrderById(order).TotalPrice;
        Do($"confirm payment {order}");
        Do($"change price {phone} 2000");
        Do($"change quantity {phone} 2");
        Check(_shop.Orders.Turnover == turnover && Stock(phone) == 3, "повторная оплата ничего не меняет");
        Check(_shop.Orders.GetOrderById(order).TotalPrice == total, "оплаченная сумма неизменна");
        Fails($"change quantity {phone} -100");

        Do($"ship order {order}");
        Do($"deliver order {order}");
        Check(_shop.Orders.ActiveOrderCount == 0, "доставленный заказ не активен");
        return (phone, milk);
    }

    private void ShowCancellationAndAtomicity(ProductId phone, ProductId milk)
    {
        Console.WriteLine("\n--- B. Отмена и заказ из нескольких позиций ---");
        var before = Stock(phone);
        Fails($"create order \"Анна\" {phone}:1 {milk}:5 post");
        Check(Stock(phone) == before && Stock(milk) == 1, "первая позиция не списана");

        Do($"create order \"Анна\" {phone}:1 {milk}:1 post free-delivery");
        var order = LastOrderId();
        Do($"confirm payment {order}");
        var turnover = _shop.Orders.Turnover;
        Do($"cancel order {order}");
        Do($"cancel order {order}");
        Check(Stock(phone) == before && Stock(milk) == 1, "остаток возвращён ровно один раз");
        Check(_shop.Orders.Turnover < turnover, "оборот уменьшен на возврат");
        Do("add warehouse reserve 10");
        Do($"transfer product {milk} reserve");
        Do("show warehouse reserve");
        Do($"transfer product {milk} main");
        Do("show orders");
        Do("show statistics");
        Do("show settings");
    }

    private void ShowErrorsAndUnavailableDelivery(ProductId phone)
    {
        Console.WriteLine("\n--- C. Ошибки и недоступная доставка ---");
        Fails("abracadabra");
        Fails("add product smartphone");
        Fails($"change price {phone} -5");
        Fails("confirm payment 999999");
        Fails("remove product 999999");
        var heavy = AddProduct("add product laptop \"Сервер\" 5000 1 25");
        Fails($"create order \"Олег\" {heavy}:1 courier");

        var delivery = new ToggleDelivery();
        var order = _shop.CreateOrder("Олег", [new OrderLineRequest(phone, 1)], delivery, []);
        _shop.ConfirmPayment(order.Id);
        delivery.Enabled = false;
        Fails($"ship order {order.Id}");
        Check(order.Status == OrderStatus.Paid, "после отказа заказ остаётся оплаченным");
        delivery.Enabled = true;
        Do($"ship order {order.Id}");
    }

    private void Do(string input)
    {
        Console.WriteLine($"> {input}");
        Console.WriteLine(_shop.Execute(_parser.Parse(input)));
    }

    private void Fails(string input)
    {
        try
        {
            Do(input);
        }
        catch (Exception exception) when (exception is InputException or ArgumentException
            or InvalidOperationException or KeyNotFoundException)
        {
            Console.WriteLine($"Отклонено: {exception.Message}");
            return;
        }

        throw new InvalidOperationException($"Ожидалась ошибка: {input}");
    }

    private ProductId AddProduct(string input)
    {
        Do(input);
        return _shop.Warehouse.Last().Id;
    }

    private OrderId LastOrderId() => _shop.Orders.Orders.Last().Id;

    private int Stock(ProductId id) => _shop.Warehouse.FindById(id)!.Quantity.Value;

    private static void Check(bool condition, string description)
    {
        if (!condition)
        {
            throw new InvalidOperationException($"Проверка не пройдена: {description}");
        }

        Console.WriteLine($"[OK] {description}");
    }
}
