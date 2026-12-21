using System.Text.Json;
using ECommerce.Application.DeliveryContext;
using ECommerce.Application.DiscountContext;
using ECommerce.Application.Integration;
using ECommerce.Application.Integration.Input;
using ECommerce.Application.OrderContext;
using ECommerce.Application.OrderContext.Events;
using ECommerce.Application.Persistence;
using ECommerce.Application.Simulation;
using ECommerce.Application.ProductContext;
using ECommerce.Application.ProductContext.Dto;
using ECommerce.Application.ProductContext.Factories;
using ECommerce.Application.WarehouseContext;
using ECommerce.Core.Chain;
using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;
using ECommerce.Core.Parsing;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Tests;

internal sealed class RegressionTest : Test
{
    private static int _assertions;

    public override void Run()
    {
        TestWarehouseOwnership();
        TestProductHierarchyAndFactories();
        TestOrderCopiesAndDiscountStrategies();
        TestOrderManagerAndObserver();
        TestDeliveryProxyCache();
        TestMediatorAndCommands();
        TestSerialization();
        TestCommandUndo();
        TestLogFormattersAndFileLifecycle();
        TestSimulationAndStateTransitions();
        Console.WriteLine($"Regression checks passed: {_assertions}");
    }

    private static void TestSimulationAndStateTransitions()
    {
        var retailRules = new B2CRules();
        var retail = ShopSystem<B2CRules>.ResetSession(retailRules, 1);
        True(ReferenceEquals(retail, ShopSystem<B2CRules>.GetInstance(retailRules, 1)),
            "singleton returns the same session for an unchanged configuration");
        Throws<InvalidOperationException>(
            () => ShopSystem<B2CRules>.GetInstance(new B2CRules(), 1),
            "singleton rejects a silent rules reconfiguration");
        Throws<ArgumentOutOfRangeException>(
            () => ShopSystem<B2CRules>.ResetSession(new B2CRules(), 3),
            "simulation validates the supported participant count");

        retail.ProcessAction("start_simulation");
        Equal(10, retail.Facade.Warehouse.Count, "B2C setup creates a broad assortment");
        True(retail.Facade.Warehouse.Products.All(product => product.Quantity.Value is >= 1 and <= 3),
            "B2C inventory starts in small batches");
        True(retailRules.CreateDelivery() is CourierDeliver, "B2C rules provide fast courier delivery");
        var product = retail.Facade.Warehouse.Products.First(item => item.Quantity.Value > 0);
        retail.ProcessAction($"create order Buyer {product.Id}:1 pickup Default");
        var order = retail.Facade.Orders.Orders.Single();
        Equal("Created", order.State.GetName(), "new orders start in Created state");
        retail.ProcessAction($"pay {order.Id}");
        Equal("Paid", order.State.GetName(), "payment transitions through the State pattern");
        retail.ProcessAction($"pack {order.Id}");
        Equal(OrderStatus.Packed, order.Status, "paid orders can be packed");
        var packedSnapshot = retail.Facade.CreateMemento();
        retail.Facade.Restore(packedSnapshot);
        order = retail.Facade.Orders.GetOrderById(order.Id);
        Equal("Packed", order.State.GetName(), "Memento restore recreates the Packed State");
        retail.ProcessAction($"ship {order.Id}");
        Equal(OrderStatus.Shipped, order.Status, "packed orders ship through delivery proxy validation");
        retail.ProcessAction($"deliver {order.Id}");
        Equal("Delivered", order.State.GetName(), "shipped orders can be delivered");
        True(!order.HandleAction("cancel"), "terminal delivered state rejects actions");

        var cancelProduct = retail.Facade.Warehouse.Products.First(item => item.Quantity.Value > 0);
        var availableBefore = cancelProduct.Quantity.Value;
        retail.ProcessAction($"create order Buyer {cancelProduct.Id}:1 pickup Default");
        var cancellable = retail.Facade.Orders.Orders.Last();
        Equal(availableBefore - 1, retail.Facade.Warehouse.FindById(cancelProduct.Id).Quantity.Value,
            "new order reserves one item");
        retail.Facade.Restore(retail.Facade.CreateMemento());
        cancellable = retail.Facade.Orders.GetOrderById(cancellable.Id);
        True(cancellable.HandleAction("cancel"), "Created state accepts cancellation after restore");
        Equal(availableBefore, retail.Facade.Warehouse.FindById(cancelProduct.Id).Quantity.Value,
            "state cancellation restores its reservation");
        True(!cancellable.HandleAction("cancel"), "cancellation is terminal and does not repeat its effect");

        while (!retail.IsVictory())
        {
            var nextProduct = retail.Facade.Warehouse.Products.First(item => item.Quantity.Value > 0);
            retail.ProcessAction($"create order Buyer {nextProduct.Id}:1 pickup Default");
        }
        Equal(20, retail.CompletedOrderCount, "B2C rules win after 20 non-cancelled orders");

        var wholesaleRules = new B2BRules();
        var wholesale = ShopSystem<B2BRules>.ResetSession(wholesaleRules, 2);
        wholesale.Run();
        Equal(4, wholesale.Facade.Warehouse.Count, "B2B setup uses a limited assortment");
        True(wholesale.Facade.Warehouse.Products.All(item => item.Quantity.Value >= 10),
            "B2B setup uses wholesale-sized batches");
        True(wholesaleRules.CreateDelivery() is PostDelivery, "B2B rules provide slow post delivery");
        var wholesaleProduct = wholesale.Facade.Warehouse.Products.First();
        wholesale.ProcessAction($"create order Buyer {wholesaleProduct.Id}:1 post Default");
        var wholesaleOrder = wholesale.Facade.Orders.Orders.Single();
        wholesale.NextTurn();
        Equal(2, wholesale.GetCurrentOperator(), "two operators take alternating turns");
        wholesale.ProcessAction($"pay {wholesaleOrder.Id}");
        Equal(1, wholesale.GetOperatorScore(1).Orders, "first operator receives individual order credit");
        Equal(wholesaleOrder.TotalPrice.Value, wholesale.GetOperatorScore(2).Turnover,
            "second operator receives individual turnover credit");
        True(wholesale.IsActive, "B2B victory is controlled by its configured turnover target");

        var bulkPhones = wholesale.Facade.Warehouse.Products.First(item => item.Name == "Wholesale phones");
        wholesale.ProcessAction($"create order Retailer {bulkPhones.Id}:20 post Default");
        var bulkOrder = wholesale.Facade.Orders.Orders.Last();
        wholesale.ProcessAction($"pay {bulkOrder.Id}");
        True(wholesale.IsVictory(), "B2B rules win after turnover reaches 500,000 rubles");

        var exhausted = ShopSystem<B2CRules>.ResetSession(new B2CRules { StartingBudget = 0m }, 1);
        exhausted.Run();
        True(exhausted.IsDefeat(), "B2C rules detect budget exhaustion");
    }

    private static void TestWarehouseOwnership()
    {
        var original = Smartphone.Create(
            "Phone", Price.Create(100), Quantity.Create(5), Weight.Create(1, WeightMeasure.Kilogram));
        var warehouse = Warehouse.Create([original], 10, new NullLogger());
        original.Quantity.Decrement();
        Equal(5, warehouse.FindById(original.Id).Quantity.Value, "warehouse takes an independent product copy");

        var copy = warehouse.Clone();
        copy.FindById(original.Id).Quantity.Decrement();
        Equal(5, warehouse.FindById(original.Id).Quantity.Value, "warehouse clone owns independent quantity");

        foreach (var product in warehouse)
        {
            product.Quantity.Decrement();
        }

        Equal(5, warehouse.FindById(original.Id).Quantity.Value, "enumeration returns independent snapshots");
        warehouse.FindByCategory(ProductCategory.Electronics).Single().Quantity.Decrement();
        Equal(5, warehouse.FindById(original.Id).Quantity.Value, "search results do not expose owned products");

        var target = Warehouse.Create([], 5, new NullLogger());
        warehouse.TransferTo(original.Id, target);
        Equal(0, warehouse.Count, "transfer removes from source");
        target.FindById(original.Id).Quantity.Decrement(2);
        Equal(3, target.FindById(original.Id).Quantity.Value, "target owns transferred copy");
        Equal(4, original.Quantity.Value, "transfer does not mutate caller-owned product");
    }

    private static void TestProductHierarchyAndFactories()
    {
        var dto = new CreateProductDto
        {
            Name = "Factory product",
            Price = Price.Create(100),
            Quantity = Quantity.Create(1),
            Weight = Weight.Create(1, WeightMeasure.Kilogram)
        };
        (ProductFactory Factory, Type ProductType)[] factories =
        [
            (new SmartphoneFactory(), typeof(Smartphone)),
            (new LaptopFactory(), typeof(Laptop)),
            (new TShirtFactory(), typeof(TShirt)),
            (new JacketFactory(), typeof(Jacket)),
            (new MilkFactory(), typeof(Milk)),
            (new BreadFactory(), typeof(Bread))
        ];

        foreach (var (factory, expectedType) in factories)
        {
            IProduct product = factory.CreateProduct(dto);
            Equal(expectedType, product.GetType(), $"factory creates {expectedType.Name}");
            True(product.Clone().GetType() == expectedType, $"interface clone preserves {expectedType.Name}");
        }
    }

    private static void TestOrderCopiesAndDiscountStrategies()
    {
        var delivery = new CountingDelivery("Default", Price.Create(10), true);
        var order = Order.Create("Buyer", [CreateItem(2, 100, 1)], delivery, logger: new NullLogger());
        order += new PercentDiscount(10);
        order += new FreeDeliveryDiscount();
        order += new CashbackDiscount(5);
        order += new GiftDiscount(CreateItem(1, 0, 0.1m));

        Equal(180m, order.ProductsPrice.Value, "percent and gift strategies update product total");
        Equal(0m, order.DeliveryPrice.Value, "free delivery strategy updates delivery total");
        Equal(180m, order.TotalPrice.Value, "order total includes strategy results");
        Equal(9m, order.Cashback.Value, "cashback strategy uses discounted total");

        var clone = order.Clone();
        clone.AddItem(CreateItem(1, 50, 0.2m));
        Equal(3, clone.Items.Count, "cloned order can be changed independently");
        Equal(2, order.Items.Count, "order clone does not share its item collection");
        var copiedQuantity = clone.Items.First().Quantity;
        copiedQuantity.Decrement();
        Equal(2, clone.Items.First().Quantity.Value, "order items do not expose mutable quantity references");
    }

    private static void TestOrderManagerAndObserver()
    {
        Throws<ArgumentOutOfRangeException>(
            () => new OrderManager(0, new NullLogger()), "manager validates active order limit");

        var manager = new OrderManager(1, new NullLogger());
        var order = manager.CreateOrder(
            "Customer",
            [CreateItem(1, 100, 1)],
            new PickupDelivery(),
            "Default");
        order += new PercentDiscount(10);
        order += new CashbackDiscount(5);
        var observer = new CountingObserver();
        order.Subscribe(observer);

        Throws<InvalidOperationException>(
            () => manager.CreateOrder("Other", [CreateItem(1, 1, 1)], new PickupDelivery()),
            "manager enforces active order limit");

        order.Status = OrderStatus.Paid;
        order.Status = OrderStatus.Paid;
        Equal(90m, manager.Turnover, "repeated payment does not duplicate turnover");
        Equal(4.5m, manager.GetBonus("customer"), "cashback is tracked for customer");
        Equal(1, observer.Count, "observer receives one notification per transition");

        order.Status = OrderStatus.Cancelled;
        order.Status = OrderStatus.Cancelled;
        Equal(0m, manager.Turnover, "cancellation reverses the paid snapshot once");
        Equal(0m, manager.GetBonus("CUSTOMER"), "cancellation reverses cashback once");
        Equal(0, manager.ActiveOrderCount, "terminal order releases active limit");
        Equal(2, observer.Count, "observer sees cancellation once");
        Throws<InvalidOperationException>(() => order.Status = OrderStatus.Shipped, "illegal transition is rejected");
    }

    private static void TestDeliveryProxyCache()
    {
        var delivery = new CountingDelivery("Default", Price.Create(12), true);
        var order = Order.Create("Buyer", [CreateItem(1, 100, 1)], delivery, logger: new NullLogger());
        var proxy = (DeliveryProxy)order.Delivery;

        proxy.GetCost(order);
        proxy.GetCost(order);
        Equal(1, delivery.CostCalls, "delivery cost is cached for an unchanged order");
        proxy.IsAvailable(order);
        proxy.IsAvailable(order);
        Equal(1, delivery.AvailabilityCalls, "availability is cached for an unchanged order");

        order.AddItem(CreateItem(1, 20, 1));
        proxy.GetCost(order);
        Equal(2, delivery.CostCalls, "basket changes invalidate the previous cache key");

        order.RegisterDiscount(new PercentDiscount(10));
        proxy.GetCost(order);
        Equal(3, delivery.CostCalls, "price changes invalidate the previous cache key");

        var replacement = new CountingDelivery("Default", Price.Create(25), true);
        proxy.RealDelivery = replacement;
        Equal(25m, proxy.GetCost(order).Value, "delivery replacement clears cached cost");
        Equal(1, replacement.CostCalls, "replacement delivery receives the request");
    }

    private static void TestMediatorAndCommands()
    {
        using var facade = new ShopFacade(
            Warehouse.Create([], 20, new NullLogger()),
            OrderManager.Create(5, new NullLogger()),
            new NullLogger());
        var parser = CreateParser();

        facade.Execute(parser.Parse("add product smartphone \"CLI phone\" 50000 3 0.3"),
            "add product smartphone \"CLI phone\" 50000 3 0.3");
        var phone = facade.Warehouse.Products.Single();
        Equal(500m, phone.Price.Value, "CLI converts kopecks to rubles");

        facade.Execute(parser.Parse($"change price {phone.Id} 55000"), $"change price {phone.Id} 55000");
        Equal(550m, facade.Warehouse.FindById(phone.Id).Price.Value, "CLI price command uses documented unit");

        facade.Execute(parser.Parse("add warehouse reserve 5"), "add warehouse reserve 5");
        facade.Execute(parser.Parse($"transfer product {phone.Id} reserve"), $"transfer product {phone.Id} reserve");
        Equal(0, facade.Warehouse.Count, "transfer command delegates through facade and mediator");
        Equal(1, facade.Mediator.GetWarehouse("reserve").Count, "named warehouse owns transferred product");

        var bread = Bread.Create("Bread", Price.Create(100), Quantity.Create(3), Weight.Create(400, WeightMeasure.Gram));
        facade.AddProduct(bread);
        var createText = $"create order Buyer {bread.Id}:2 pickup Default";
        facade.Execute(parser.Parse(createText), createText);
        var order = facade.Orders.Orders.Single();
        Equal(1, facade.Warehouse.FindById(bread.Id).Quantity.Value, "order creation reserves stock");
        Throws<InvalidOperationException>(
            () => facade.ChangeQuantity(bread.Id, 1), "reserved stock cannot be edited");
        Throws<InvalidOperationException>(
            () => facade.RemoveProduct(bread.Id), "reserved stock cannot be removed");
        facade.Execute(parser.Parse($"cancel order {order.Id}"), $"cancel order {order.Id}");
        Equal(3, facade.Warehouse.FindById(bread.Id).Quantity.Value, "cancellation restores reserved stock");
        facade.CancelOrder(order.Id);
        Equal(3, facade.Warehouse.FindById(bread.Id).Quantity.Value, "repeated cancellation does not restore twice");

        var insufficientOrder = $"create order Buyer {bread.Id}:4 pickup Default";
        Throws<InvalidOperationException>(
            () => facade.Execute(parser.Parse(insufficientOrder), insufficientOrder),
            "insufficient order is rejected");
        Equal(3, facade.Warehouse.FindById(bread.Id).Quantity.Value, "failed order does not change stock");

        facade.Execute(parser.Parse("set_format json"), "set_format json");
        True(((LoggingProxy)facade.Logger).Formatter is JsonFormatter, "format command switches formatter");
        facade.Execute(parser.Parse("set_logger null"), "set_logger null");
        True(((LoggingProxy)facade.Logger).CurrentLogger is NullLogger, "logger command switches target without client changes");
    }

    private static void TestSerialization()
    {
        var parser = CreateParser();
        var filename = Path.Combine(Path.GetTempPath(), $"shop-{Guid.NewGuid():N}.sav");
        var damagedFilename = filename + ".damaged";
        using var facade = new ShopFacade(
            Warehouse.Create([], 20, new NullLogger()),
            OrderManager.Create(5, new NullLogger()),
            new NullLogger());

        try
        {
            var phone = Smartphone.Create(
                "Snapshot phone", Price.Create(100), Quantity.Create(4), Weight.Create(300, WeightMeasure.Gram),
                storageGb: 256);
            var bread = Bread.Create(
                "Snapshot bread", Price.Create(25), Quantity.Create(6),
                Weight.Create(400, WeightMeasure.Gram), containsGluten: false);
            facade.AddProduct(phone);
            facade.AddProduct(bread);
            var removedProduct = Milk.Create("Removed product", Price.Create(1), Quantity.Create(1),
                Weight.Create(1, WeightMeasure.Kilogram));
            facade.AddProduct(removedProduct);
            facade.RemoveProduct(removedProduct.Id);
            facade.AddWarehouse("reserve", 8);
            facade.TransferProduct(bread.Id, "reserve");
            var order = facade.CreateOrder("Buyer", [new OrderLineRequest(phone.Id, 1)],
                new CourierDeliver("Default"), new PercentDiscount(10));
            order += new CashbackDiscount(5);
            order += new FreeDeliveryDiscount();
            facade.ConfirmPayment(order.Id);
            var turnoverAtPayment = facade.Orders.Turnover;
            var bonusAtPayment = facade.Orders.GetBonus("Buyer");
            order += new PercentDiscount(5);
            var totalPriceAtSave = order.TotalPrice.Value;
            var snapshot = facade.CreateMemento();
            Equal(2, snapshot.ProductsData.Count, "snapshot includes catalog entries across warehouses");
            Equal(2, snapshot.WarehouseStock.Count, "snapshot includes each warehouse stock row");
            Equal(1, snapshot.OrdersData.Count, "snapshot includes orders");
            Equal(4, snapshot.ActiveDiscounts.Count, "snapshot includes active order discounts");
            Equal(5, snapshot.ShopSettings.MaxActiveOrders, "snapshot includes active-order setting");
            Equal(8, snapshot.ShopSettings.WarehouseCapacities["reserve"], "snapshot includes named warehouse capacity");
            True(snapshot.ProductIdCounter >= removedProduct.Id.Value, "snapshot preserves product ID high-water mark");
            True(snapshot.OrderIdCounter >= order.Id.Value, "snapshot preserves order ID high-water mark");
            True(!string.IsNullOrWhiteSpace(snapshot.Checksum), "snapshot has a deterministic checksum");
            Equal(snapshot.Checksum, facade.CreateMemento().Checksum, "identical state produces identical checksum");
            var notifications = 0;
            facade.StateRestored += (_, _) => notifications++;
            snapshot.OrdersData[0].Items.Clear();
            Equal(1, facade.CreateMemento().OrdersData[0].Items.Count, "memento nested data is independent");

            facade.Execute(parser.Parse($"save \"{filename}\""), $"save \"{filename}\"");
            True(FileValidator.Validate(filename), "saved file passes signature, version, structure and checksum validation");
            facade.ChangePrice(phone.Id, Price.Create(999));
            facade.AddProduct(Milk.Create("Temporary milk", Price.Create(50), Quantity.Create(2),
                Weight.Create(1, WeightMeasure.Kilogram)));
            facade.Execute(parser.Parse($"load \"{filename}\""), $"load \"{filename}\"");

            Equal(1, notifications, "successful restore notifies process-local observers once");
            Equal(2, facade.Mediator.Warehouses.Count, "loading restores named warehouses");
            Equal(typeof(Smartphone), facade.Warehouse.FindById(phone.Id).GetType(), "loading restores concrete product type and ID");
            Equal(100m, facade.Warehouse.FindById(phone.Id).Price.Value, "loading restores catalog price");
            Equal(3, facade.Warehouse.FindById(phone.Id).Quantity.Value, "loading restores reserved stock quantity");
            var restoredBread = facade.Mediator.GetWarehouse("reserve").FindById(bread.Id);
            Equal(false, ((Bread)restoredBread).ContainsGluten, "loading restores product characteristics");
            var restoredOrder = facade.Orders.Orders.Single();
            Equal(order.Id, restoredOrder.Id, "loading preserves order ID");
            Equal(OrderStatus.Paid, restoredOrder.Status, "loading preserves order status");
            Equal(totalPriceAtSave, restoredOrder.TotalPrice.Value, "loading restores applied discounts and delivery");
            Equal(100m, restoredOrder.Items.Single(item => item.Id == phone.Id).PriceAtOrder.Value,
                "order line preserves its historical price");
            Equal(turnoverAtPayment, facade.Orders.Turnover, "loading preserves the original payment turnover snapshot");
            Equal(bonusAtPayment, facade.Orders.GetBonus("Buyer"), "loading preserves the original cashback balance");
            Equal(1, facade.Orders.ActiveOrderCount, "loading rebuilds active-order accounting");
            facade.CancelOrder(order.Id);
            Equal(4, facade.Warehouse.FindById(phone.Id).Quantity.Value,
                "restored reservation cancellation updates owned warehouse stock");
            Equal(0m, facade.Orders.Turnover, "restored order observer reverses turnover on cancellation");
            Equal(0m, facade.Orders.GetBonus("Buyer"), "restored order observer reverses cashback on cancellation");

            var bytes = File.ReadAllBytes(filename);
            bytes[^1] ^= 1;
            File.WriteAllBytes(damagedFilename, bytes);
            True(!FileValidator.Validate(damagedFilename), "modified payload fails checksum validation");
            facade.ChangePrice(phone.Id, Price.Create(222));
            Throws<ArgumentException>(() => facade.LoadShop(damagedFilename),
                "corrupt file is rejected before state replacement");
            Equal(222m, facade.Warehouse.FindById(phone.Id).Price.Value,
                "failed load leaves the current model unchanged");
        }
        finally
        {
            if (File.Exists(filename))
            {
                File.Delete(filename);
            }

            if (File.Exists(damagedFilename))
            {
                File.Delete(damagedFilename);
            }
        }
    }

    private static void TestCommandUndo()
    {
        var parser = CreateParser();
        using var facade = new ShopFacade(
            Warehouse.Create([], 10, new NullLogger()),
            OrderManager.Create(5, new NullLogger()),
            new NullLogger());

        Equal("Нет команд для отмены.", facade.Execute(parser.Parse("undo")), "undo reports empty history");

        var phone = Smartphone.Create(
            "Undo phone", Price.Create(100), Quantity.Create(3), Weight.Create(1, WeightMeasure.Kilogram));
        facade.AddProduct(phone);
        facade.Execute(new ChangePriceCommand(phone.Id, Price.Create(150)));
        facade.Execute(new ChangeQuantityCommand(phone.Id, 2));
        facade.Execute(new ShowProductsCommand());
        facade.Execute(parser.Parse("undo"));
        Equal(3, facade.Warehouse.FindById(phone.Id).Quantity.Value, "undo reverses the latest quantity change");
        facade.Execute(parser.Parse("undo"));
        Equal(100m, facade.Warehouse.FindById(phone.Id).Price.Value, "undo follows LIFO order for price change");

        Throws<InvalidOperationException>(
            () => facade.Execute(new ChangeQuantityCommand(phone.Id, -100)),
            "failed command is rejected");
        Equal("Нет команд для отмены.", facade.Undo(), "failed command is not added to history");

        facade.Execute(new AddProductCommand("bread", "Undo bread", 2500, 2, 0.4m));
        var addedBreadId = facade.Warehouse.Products.Single(product => product.Name == "Undo bread").Id;
        facade.Undo();
        True(facade.Warehouse.Products.All(product => product.Id != addedBreadId), "undo removes a newly added product");

        facade.Execute(new ChangePriceCommand(phone.Id, Price.Create(175)));
        facade.Execute(new CreateOrderCommand(
            "Buyer", [new OrderLineRequest(phone.Id, 1)], "pickup", "Default", null));
        Equal("Нет команд для отмены.", facade.Undo(), "irreversible order creation clears undo history");

        using var transferFacade = new ShopFacade(
            Warehouse.Create([], 5, new NullLogger()),
            OrderManager.Create(5, new NullLogger()),
            new NullLogger());
        var transferredProduct = Bread.Create(
            "Transferred bread", Price.Create(10), Quantity.Create(1), Weight.Create(1, WeightMeasure.Kilogram));
        transferFacade.AddProduct(transferredProduct);
        transferFacade.Execute(new AddWarehouseCommand("reserve", 2));
        transferFacade.Execute(new TransferProductCommand(transferredProduct.Id, "reserve"));
        transferFacade.Undo();
        Equal(1, transferFacade.Warehouse.Count, "undo returns a transferred product to its source warehouse");
        transferFacade.Undo();
        Throws<KeyNotFoundException>(() => transferFacade.Mediator.GetWarehouse("reserve"), "undo removes a created empty warehouse");

        using var constrainedFacade = new ShopFacade(
            Warehouse.Create([], 1, new NullLogger()),
            OrderManager.Create(5, new NullLogger()),
            new NullLogger());
        var removedProduct = Bread.Create(
            "Removed bread", Price.Create(10), Quantity.Create(1), Weight.Create(1, WeightMeasure.Kilogram));
        constrainedFacade.AddProduct(removedProduct);
        constrainedFacade.Execute(new RemoveProductCommand(removedProduct.Id));
        var replacement = Bread.Create(
            "Replacement bread", Price.Create(10), Quantity.Create(1), Weight.Create(1, WeightMeasure.Kilogram));
        constrainedFacade.AddProduct(replacement);
        Throws<InvalidOperationException>(() => constrainedFacade.Undo(), "failed undo preserves the history entry");
        constrainedFacade.RemoveProduct(replacement.Id);
        constrainedFacade.Undo();
        Equal(removedProduct.Id, constrainedFacade.Warehouse.Products.Single().Id, "failed undo can be retried");
    }

    private static void TestLogFormattersAndFileLifecycle()
    {
        var entry = new LogEvent(LogLevel.Info, "TEST", "field;value\nnext");
        True(new TextFormatter().Format(entry).Contains("[TEST]", StringComparison.Ordinal), "text formatter emits source");
        using (var document = JsonDocument.Parse(new JsonFormatter().Format(entry)))
        {
            Equal("field;value\nnext", document.RootElement.GetProperty("message").GetString(), "JSON formatter escapes message");
        }

        var csv = new CsvFormatter().Format(entry);
        Equal(4, csv.Split(';').Length, "CSV formatter preserves exactly four fields");
        True(!csv.Contains('\n') && !csv.Contains('\r'), "CSV formatter sanitizes line breaks");

        var path = Path.Combine(Path.GetTempPath(), $"ecommerce-{Guid.NewGuid():N}.log");
        try
        {
            using (var proxy = new LoggingProxy(new NullLogger()))
            {
                proxy.SetLoggerFromString("file", path);
                proxy.SetFormatter(new JsonFormatter());
                proxy.Log(entry);
                proxy.SetFormatter(new CsvFormatter());
                proxy.Log(entry);
                proxy.SetLogger(new NullLogger());
                proxy.Log(entry);
            }

            var lines = File.ReadAllLines(path);
            Equal(2, lines.Length, "file target closes on switch and null target suppresses writes");
            using var exclusive = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            using (var first = JsonDocument.Parse(lines[0]))
            {
                Equal("TEST", first.RootElement.GetProperty("source").GetString(), "file target stores selected JSON format");
            }

            Equal(4, lines[1].Split(';').Length, "file target stores switched CSV format");
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        var exceptionPath = Path.Combine(Path.GetTempPath(), $"ecommerce-{Guid.NewGuid():N}.log");
        try
        {
            Throws<InvalidOperationException>(() =>
            {
                using var logger = new FileLogger(exceptionPath);
                logger.Log(entry);
                throw new InvalidOperationException("expected test exception");
            }, "file logger is disposed during exception unwinding");
            using var exclusive = new FileStream(exceptionPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        finally
        {
            if (File.Exists(exceptionPath))
            {
                File.Delete(exceptionPath);
            }
        }
    }

    private static ShopCommandParser CreateParser() => new(
        HandlerChain.Build<CommandLine, IShopCommand>(
            new LoggingInputHandler(),
            new ProductInputHandler(),
            new OrderInputHandler(),
            new PersistenceInputHandler(),
            new InformationInputHandler()));

    private static ProductItem CreateItem(int quantity, decimal price, decimal weight)
    {
        var productId = ProductId.Create();
        var productType = ProductType.Create(
            $"test-{productId}",
            Weight.Create(weight, WeightMeasure.Kilogram),
            Price.Create(price));
        return ProductItem.Create(productId, Quantity.Create(quantity), Price.Create(price), productType);
    }

    private static void True(bool condition, string name)
    {
        _assertions++;
        if (!condition)
        {
            throw new InvalidOperationException($"Assertion failed: {name}");
        }
    }

    private static void Equal<T>(T expected, T actual, string name)
    {
        _assertions++;
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Assertion failed: {name}; expected={expected}; actual={actual}");
        }
    }

    private static void Throws<TException>(Action action, string name) where TException : Exception
    {
        _assertions++;
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException($"Assertion failed: {name}; expected {typeof(TException).Name}");
    }

    private sealed class CountingDelivery(string region, Price cost, bool available) : IDelivery
    {
        public string Region { get; } = region;
        public int CostCalls { get; private set; }
        public int AvailabilityCalls { get; private set; }

        public Price GetCost(Order order)
        {
            CostCalls++;
            return cost;
        }

        public Interval<DateTime> GetEstimatedTime() => new()
        {
            Start = DateTime.UtcNow,
            End = DateTime.UtcNow.AddDays(1)
        };

        public bool IsAvailable(Order order)
        {
            AvailabilityCalls++;
            return available;
        }
    }

    private sealed class CountingObserver : IObserverCustom<OrderStatusChanged>
    {
        public int Count { get; private set; }
        public void OnEvent(OrderStatusChanged @event) => Count++;
    }
}
