using System.Text;
using ECommerce.Core.Logging;
using ECommerce.Core.Interfaces;
using ECommerce.Persistence;
using ECommerce.Domain.DeliveryContext;
using ECommerce.Domain.DiscountContext;
using ECommerce.Domain.OrderContext;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.Shared.ValueObjects;
using ECommerce.Domain.WarehouseContext;

namespace ECommerce.Application;

/// <summary>Фасад: единый прикладной вход. Правил торговли не содержит, только делегирует.</summary>
public sealed class ShopFacade : IObservableCustom<ShopStateRestored>
{
    private WarehouseRegistry _warehouses;
    private OrderManager _orders;
    private ShopMediator _mediator;
    private readonly List<IObserverCustom<ShopStateRestored>> _observers = [];

    private readonly LoggingProxy _logger;
    private readonly ErrorHandler _errors;

    /// <param name="logger">Прокси журнала. Без него логирование отключено.</param>
    public ShopFacade(Warehouse warehouse, OrderManager orders, LoggingProxy? logger = null)
    {
        ArgumentNullException.ThrowIfNull(orders);
        _warehouses = new WarehouseRegistry(warehouse);
        _orders = orders;
        _logger = logger ?? new LoggingProxy(new NullLogger());
        _errors = new ErrorHandler(_logger);
        _warehouses.AttachLogger(_logger);
        _orders.AttachLogger(_logger);
        _mediator = new ShopMediator(_warehouses, orders, new PriceManager(_logger));
    }

    public Warehouse Warehouse => _warehouses.Main;
    public OrderManager Orders => _orders;
    internal WarehouseRegistry Warehouses => _warehouses;
    internal ShopMediator Mediator => _mediator;

    /// <summary>Создаёт независимый снимок текущего состояния магазина.</summary>
    public ShopMemento CreateMemento() => ShopSnapshotFactory.Capture(this);

    /// <summary>Полностью заменяет состояние после предварительной проверки снимка.</summary>
    public void Restore(ShopMemento memento)
    {
        ArgumentNullException.ThrowIfNull(memento);

        // Новая модель строится отдельно. До её успешного создания рабочее состояние не меняется.
        var restored = ShopStateBuilder.Restore(memento, _logger);
        restored.Warehouses.AttachLogger(_logger);
        restored.Orders.AttachLogger(_logger);

        _warehouses = restored.Warehouses;
        _orders = restored.Orders;
        _mediator = restored.Mediator;

        try
        {
            NotifyObservers();
        }
        catch (AggregateException exception)
        {
            _logger.Log(LogEvent.Error("RESTORE",
                $"Состояние восстановлено, но не все подписчики обработали событие: {exception.Message}"));
        }
    }

    public void SaveShop(string filename)
    {
        try
        {
            ShopSaver.Save(this, filename);
            _logger.Log(LogEvent.Info("SAVE", $"Состояние магазина сохранено в '{filename}'."));
        }
        catch (Exception exception)
        {
            _logger.Log(LogEvent.Error("SAVE", $"Не удалось сохранить '{filename}': {exception.Message}"));
            throw;
        }
    }

    public void LoadShop(string filename)
    {
        try
        {
            var memento = ShopLoader.Load(filename);
            Restore(memento);
            _logger.Log(LogEvent.Info("LOAD", $"Состояние магазина загружено из '{filename}'."));
        }
        catch (Exception exception)
        {
            _logger.Log(LogEvent.Error("LOAD", $"Не удалось загрузить '{filename}': {exception.Message}"));
            throw;
        }
    }

    public void Subscribe(IObserverCustom<ShopStateRestored> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }
    }

    public void Unsubscribe(IObserverCustom<ShopStateRestored> observer) => _observers.Remove(observer);

    public void Notify(ShopStateRestored @event)
    {
        List<Exception>? errors = null;
        foreach (var observer in _observers.ToArray())
        {
            try
            {
                observer.OnEvent(@event);
            }
            catch (Exception exception)
            {
                (errors ??= []).Add(exception);
            }
        }

        if (errors is not null)
        {
            throw new AggregateException("Не удалось уведомить всех наблюдателей о восстановлении магазина.", errors);
        }
    }

    public void NotifyObservers() => Notify(new ShopStateRestored(DateTimeOffset.UtcNow));

    public string Execute(IShopCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return command.Execute(this);
    }

    /// <summary>Обрабатывает строку пользователя: журналирует действие и возможную ошибку.</summary>
    public string ProcessInput(string input, Func<string, IShopCommand> parse)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(parse);
        _logger.Log(LogEvent.Info("USER", input));
        try
        {
            return Execute(parse(input));
        }
        catch (Exception exception)
        {
            _errors.ReportError(exception);
            throw;
        }
    }

    public void SetLogger(string type, string? filePath = null) => _logger.SetLoggerFromString(type, filePath);

    public void SetLogFormat(string format) => _logger.SetFormatterFromString(format);

    public string ShowStatus() =>
        $"Логгер: {_logger.CurrentLogger.GetType().Name}, формат: {_logger.Formatter.GetType().Name}\n" +
        ShowStatistics();

    public void AddWarehouse(string name, int capacity) => _warehouses.Add(name, capacity);

    public void AddProduct(Product product) => _mediator.AddProduct(product);

    public void RemoveProduct(ProductId id) => _mediator.RemoveProduct(id);

    public void TransferProduct(ProductId id, string targetWarehouse) =>
        _mediator.TransferProduct(id, targetWarehouse);

    public void ChangePrice(ProductId id, Price price) => _mediator.ChangePrice(id, price);

    public void ChangeQuantity(ProductId id, int delta) => _mediator.ChangeQuantity(id, delta);

    public Order CreateOrder(string customer,
                             IReadOnlyCollection<OrderLineRequest> lines,
                             IDelivery delivery,
                             IReadOnlyCollection<IDiscount> discounts,
                             string region = "Default") =>
        _mediator.CreateOrder(customer, lines, delivery, discounts, region);

    public bool ConfirmPayment(OrderId id) => _mediator.Pay(id);

    public bool ShipOrder(OrderId id) => _mediator.Ship(id);

    public bool DeliverOrder(OrderId id) => _mediator.Deliver(id);

    public bool CancelOrder(OrderId id) => _mediator.Cancel(id);

    public string ShowProducts(string warehouseName = WarehouseRegistry.MainName)
    {
        var warehouse = _warehouses.Get(warehouseName);
        warehouse.LogStock();

        // Обход склада через его итератор (IEnumerable<Product>).
        var lines = warehouse.Select(product => product.ToString());
        return JoinOrDefault(lines, $"На складе '{warehouseName}' нет товаров.");
    }

    public string ShowOrders() => JoinOrDefault(_orders.Orders.Select(Describe), "Заказов нет.");

    public string ShowStatistics() =>
        $"Активные заказы (не доставлены и не отменены): {_orders.ActiveOrderCount}\n" +
        $"Оборот, RUB (оплаты за вычетом возвратов): {_orders.Turnover}\n" +
        $"Уникальные клиенты: {_orders.CustomerCount}";

    public string ShowSettings() =>
        "Валюта: RUB, масса: кг\n" +
        $"Лимит активных заказов: {_orders.MaxActiveOrders}\n" +
        $"Склады: {string.Join(", ", _warehouses.Names)}";

    private static string Describe(Order order)
    {
        var text = new StringBuilder()
            .Append($"Заказ {order.Id}: {order.Customer}, {order.Status}, итого {order.TotalPrice}")
            .Append($" (доставка {order.DeliveryPrice}, кэшбэк {order.Cashback})");

        if (order.Delivery is DeliveryProxy proxy)
        {
            text.Append($", {proxy.RealDelivery.GetType().Name}, регион {order.Region}");
        }

        foreach (var item in order.Items)
        {
            text.Append($"\n  товар {item.Id}: {item.Quantity} шт. по {item.PriceAtOrder}");
        }

        return text.ToString();
    }

    private static string JoinOrDefault(IEnumerable<string> lines, string empty)
    {
        var text = string.Join(Environment.NewLine, lines);
        return text.Length == 0 ? empty : text;
    }
}
