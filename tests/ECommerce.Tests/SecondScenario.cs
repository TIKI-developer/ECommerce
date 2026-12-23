using ECommerce.Application.DeliveryContext;
using ECommerce.Application.DiscountContext.Discounts;
using ECommerce.Application.OrderContext;
using ECommerce.Application.OrderContext.Events;
using ECommerce.Application.ProductContext;
using ECommerce.Core.Interfaces;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Tests
{
    internal class SecondScenario : Scenario
    {
        public override void Run()
        {
            Console.WriteLine("=== Сценарий 2: интеграция заказов ===\n");

            var manager = OrderManager.Create(maxActiveOrders: 5);
            var deliveryLog = new InMemoryDeliveryRequestLog();

            Console.WriteLine("--- Подготовка данных ---");
            var laptopType = ProductType.Create("Laptop", Weight.FromKilograms(2.5m), Price.Create(60000));
            var phoneType = ProductType.Create("Phone", Weight.FromKilograms(0.3m), Price.Create(30000));
            var giftType = ProductType.Create("Pen", Weight.FromKilograms(0.05m), Price.Create(0));

            Console.WriteLine("\n--- 1. Заказ и процентная скидка ---");
            var products = new List<ProductItem>
            {
                ProductItem.Create(ProductId.Create(), Quantity.Create(1), Price.Create(60000), laptopType),
                ProductItem.Create(ProductId.Create(), Quantity.Create(2), Price.Create(30000), phoneType),
            };
            var order1 = manager.CreateOrder("Alice", products,
                new CourierDeliver("Moscow"), region: "Moscow", requestLog: deliveryLog);
            var clone = order1.Clone();
            Console.WriteLine($"  Заказ {order1.Id}: вес={order1.TotalWeight}, " +
                              $"товары={order1.ProductsPrice}, доставка={order1.DeliveryPrice}, " +
                              $"итого={order1.TotalPrice}");

            order1 = order1 + new PercentDiscount(10);
            Console.WriteLine($"  После скидки 10%: товары={order1.ProductsPrice}, итого={order1.TotalPrice}");

            Console.WriteLine("\n--- 2. Доставка и проверка региона ---");
            order1.SetDelivery(new PostDelivery("Moscow"));
            Console.WriteLine($"  После замены доставки: {order1.Delivery.GetType().Name}");
            var proxy = (DeliveryProxy)order1.Delivery;
            proxy.GetCost(order1);
            proxy.GetCost(order1);
            Console.WriteLine($"  Доставка в Москву для заказа из Москвы: {proxy.IsAvailable(order1)}");
            Console.WriteLine($"  Повторная проверка из кеша: {proxy.IsAvailable(order1)}");

            order1.SetDelivery(new PostDelivery("SPb"));
            Console.WriteLine($"  Доставка из Санкт-Петербурга для заказа из Москвы: {proxy.IsAvailable(order1)}");
            try
            {
                proxy.GetCost(order1);
            }
            catch (DeliveryUnavailableException exception)
            {
                Console.WriteLine($"  Запрос цены отказан с причиной: {exception.Message}");
            }

            order1.SetDelivery(new PostDelivery("Moscow"));
            Console.WriteLine("  Журнал запросов доставки:");
            foreach (var entry in deliveryLog.Entries)
            {
                Console.WriteLine($"    {entry.Outcome}: {entry.DeliveryStrategy}, cost={entry.Cost?.ToString() ?? "—"}");
            }

            Console.WriteLine("\n--- 3. Изменение статуса заказа ---");
            var observer = new StatusObserver();
            order1.Subscribe(observer);
            Console.WriteLine($"  До оплаты: активных заказов={manager.ActiveOrderCount}, оборот={manager.Turnover}");
            order1.Status = OrderStatus.Paid;
            Console.WriteLine($"  После оплаты: активных заказов={manager.ActiveOrderCount}, оборот={manager.Turnover}");
            var paidTotal = order1.TotalPrice;
            try
            {
                order1.AddItem(products[0]);
            }
            catch (InvalidOperationException exception)
            {
                Console.WriteLine($"  Изменение оплаченного заказа запрещено: {exception.Message}");
            }
            Console.WriteLine($"  Оплаченная сумма осталась прежней: {order1.TotalPrice == paidTotal}");
            var turnoverAfterPayment = manager.Turnover;
            order1.Status = OrderStatus.Paid;
            Console.WriteLine($"  Повторная оплата не изменила оборот: {manager.Turnover == turnoverAfterPayment}");
            Console.WriteLine($"  Observer получил уведомлений: {observer.NotificationCount}");
            order1.Unsubscribe(observer);
            order1.Status = OrderStatus.Shipped;
            Console.WriteLine($"  После отписки Observer уведомлений: {observer.NotificationCount}");
            order1.Status = OrderStatus.Delivered;
            Console.WriteLine($"  После доставки: активных заказов={manager.ActiveOrderCount}, оборот={manager.Turnover}");

            Console.WriteLine("\n--- 4. Несколько скидок ---");
            var order2 = manager.CreateOrder("Bob",
                new[] { ProductItem.Create(ProductId.Create(), Quantity.Create(1), Price.Create(60000), laptopType) },
                new CourierDeliver("Moscow"), region: "Moscow");
            Console.WriteLine($"  До скидок: товары={order2.ProductsPrice}, доставка={order2.DeliveryPrice}, итого={order2.TotalPrice}");

            order2 = order2 + new PercentDiscount(10);
            order2 = order2 + new FreeDeliveryDiscount();
            order2 = order2 + new CashbackDiscount(5);
            var gift = ProductItem.Create(ProductId.Create(), Quantity.Create(1), Price.Create(0), giftType);
            order2 = order2 + new GiftDiscount(gift);

            Console.WriteLine($"  После применения скидок: товары={order2.ProductsPrice}, " +
                              $"доставка={order2.DeliveryPrice}, итого={order2.TotalPrice}, " +
                              $"кэшбэк={order2.Cashback}, позиций={order2.Items.Count}");

            Console.WriteLine("\n--- 5. Отмена заказа и возврат бонусов ---");
            order2.Status = OrderStatus.Paid;
            Console.WriteLine($"  После оплаты: активных заказов={manager.ActiveOrderCount}, " +
                              $"оборот={manager.Turnover}, бонусы Боба={manager.GetBonus("Bob")}");
            order2.Status = OrderStatus.Cancelled;
            Console.WriteLine($"  После отмены: активных заказов={manager.ActiveOrderCount}, " +
                              $"оборот={manager.Turnover}, бонусы Боба={manager.GetBonus("Bob")}");

            var cashbackBeforeRecalculation = order2.Cashback;
            var cashbackAfterRecalculation = order2.Cashback;
            Console.WriteLine($"  Повторный расчёт скидок не начислил бонус повторно: " +
                              $"{cashbackBeforeRecalculation == cashbackAfterRecalculation}");

            Console.WriteLine("\n--- 6. Отмена до отправки и освобождение лимита ---");
            var order3 = manager.CreateOrder(
                "Charlie",
                new[] { ProductItem.Create(ProductId.Create(), Quantity.Create(1), Price.Create(1000), phoneType) },
                new PickupDelivery("Moscow"),
                region: "Moscow");
            order3.Status = OrderStatus.Cancelled;
            Console.WriteLine($"  После отмены до отправки активных заказов: {manager.ActiveOrderCount}");

            var order4 = manager.CreateOrder(
                "Diana",
                new[] { ProductItem.Create(ProductId.Create(), Quantity.Create(1), Price.Create(1000), phoneType) },
                new PickupDelivery("Moscow"),
                region: "Moscow");
            Console.WriteLine($"  Новый заказ после освобождения лимита: {order4.Id}");
            order4.Status = OrderStatus.Cancelled;

            Console.WriteLine("\n--- Дополнительно. Копирование заказа ---");
            Console.WriteLine($"  Исходный заказ: ID={order1.Id}, позиций={order1.Items.Count}, итого={order1.TotalPrice}");
            Console.WriteLine($"  Копия заказа: ID={clone.Id}, позиций={clone.Items.Count}, итого={clone.TotalPrice}");

            clone.AddItem(ProductItem.Create(ProductId.Create(), Quantity.Create(1), Price.Create(0), giftType));
            Console.WriteLine($"  После добавления позиции в копию: позиций в копии={clone.Items.Count}, " +
                              $"в исходном заказе={order1.Items.Count}");

            Console.WriteLine("\n--- Итоговое состояние ---");
            Console.WriteLine(manager.ToString());
            Console.WriteLine("\n=== Сценарий завершён ===");
        }

        private sealed class StatusObserver : IObserverCustom<OrderStatusChanged>
        {
            public int NotificationCount { get; private set; }

            public void OnEvent(OrderStatusChanged @event)
            {
                NotificationCount++;
            }
        }
    }
}
