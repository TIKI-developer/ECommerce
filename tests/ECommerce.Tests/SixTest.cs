using ECommerce.Application.Simulation;

namespace ECommerce.Tests;

internal sealed class SixTest : Test
{
    public override void Run()
    {
        Console.WriteLine("=== Сценарий 6: параметризованная симуляция магазина ===\n");

        DemonstrateRetailWorkflow();
        DemonstrateWholesaleOperators();

        Console.WriteLine("\n=== Демонстрация симуляции завершена ===\n");
    }

    private static void DemonstrateRetailWorkflow()
    {
        Console.WriteLine("--- B2C: один оператор и полный цикл заказа ---");
        var rules = new B2CRules();
        var shop = ShopSystem<B2CRules>.ResetSession(rules, participantCount: 1);
        var sameSession = ShopSystem<B2CRules>.GetInstance(rules, participantCount: 1);
        Console.WriteLine($"Singleton возвращает ту же сессию: {ReferenceEquals(shop, sameSession)}");
        Console.WriteLine(shop.ProcessAction("start_simulation"));
        Console.WriteLine($"Ассортимент: {shop.Facade.Warehouse.Count} товаров; " +
                          $"бюджет: {shop.RemainingBudget:C}; " +
                          $"цель: {rules.TargetOrders} заказов.");

        var product = shop.Facade.Warehouse.Products.First(item => item.Name == "Bread");
        Console.WriteLine($"Создаём заказ на {product.Name} (ID {product.Id}).");
        Console.WriteLine(shop.ProcessAction($"create order Покупатель {product.Id}:1 pickup Default"));
        var order = shop.Facade.Orders.Orders.Single();
        PrintOrderState(order.State.GetName());

        foreach (var action in new[] { $"pay {order.Id}", $"pack {order.Id}", $"ship {order.Id}", $"deliver {order.Id}" })
        {
            Console.WriteLine(shop.ProcessAction(action));
            PrintOrderState(order.State.GetName());
        }

        var score = shop.GetOperatorScore(1);
        Console.WriteLine($"Оператор {score.Operator}: заказов={score.Orders}, " +
                          $"оплаченный оборот={score.Turnover:C}; " +
                          $"статус симуляции: {(shop.IsVictory() ? "победа" : shop.IsDefeat() ? "поражение" : "продолжается")}.");
    }

    private static void DemonstrateWholesaleOperators()
    {
        Console.WriteLine("\n--- B2B: два оператора, разделение действий и цель по обороту ---");
        var rules = new B2BRules();
        var shop = ShopSystem<B2BRules>.ResetSession(rules, participantCount: 2);
        Console.WriteLine(shop.ProcessAction("start_simulation"));
        Console.WriteLine($"Ассортимент: {shop.Facade.Warehouse.Count} товаров; " +
                          $"бюджет: {shop.RemainingBudget:C}; " +
                          $"цель оборота: {rules.TargetTurnover:C}; " +
                          $"доставка: {rules.CreateDelivery().GetType().Name}.");

        var phones = shop.Facade.Warehouse.Products.First(item => item.Name == "Wholesale phones");
        Console.WriteLine($"Оператор {shop.CurrentOperator} создаёт небольшой заказ.");
        Console.WriteLine(shop.ProcessAction($"create order Оптовик {phones.Id}:1 post Default"));
        var firstOrder = shop.Facade.Orders.Orders.Last();

        Console.WriteLine(shop.ProcessAction("next_turn"));
        Console.WriteLine($"Оператор {shop.CurrentOperator} оплачивает заказ.");
        Console.WriteLine(shop.ProcessAction($"pay {firstOrder.Id}"));

        Console.WriteLine($"Оператор {shop.CurrentOperator} создаёт крупный заказ на 20 телефонов.");
        Console.WriteLine(shop.ProcessAction($"create order КрупныйОптовик {phones.Id}:20 post Default"));
        var bulkOrder = shop.Facade.Orders.Orders.Last();

        Console.WriteLine($"Текущий оператор: {shop.CurrentOperator}; оплачиваем крупный заказ.");
        Console.WriteLine(shop.ProcessAction($"pay {bulkOrder.Id}"));
        Console.WriteLine($"Итог: оборот={shop.Turnover:C}, остаток бюджета={shop.RemainingBudget:C}, " +
                          $"результат={(shop.IsVictory() ? "ПОБЕДА" : shop.IsDefeat() ? "ПОРАЖЕНИЕ" : "симуляция продолжается")}.");

        for (var operatorNumber = 1; operatorNumber <= shop.ParticipantCount; operatorNumber++)
        {
            var score = shop.GetOperatorScore(operatorNumber);
            Console.WriteLine($"Оператор {score.Operator}: создано заказов={score.Orders}, " +
                              $"оплаченный оборот={score.Turnover:C}.");
        }
    }

    private static void PrintOrderState(string state) =>
        Console.WriteLine($"  Состояние заказа: {state}");
}
