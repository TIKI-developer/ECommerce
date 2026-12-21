using ECommerce.Application.DeliveryContext;
using ECommerce.Application.DiscountContext;
using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;
using ECommerce.Application.ProductContext.Dto;
using ECommerce.Application.ProductContext.Factories;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Integration;

public sealed class AddProductCommand(string kind, string name, decimal price, int quantity, decimal weight) : IShopCommand
{
    private readonly Stack<ProductId> _productIds = [];

    public bool CanUndo => true;

    public string Execute(ShopFacade facade)
    {
        var dto = new CreateProductDto
        {
            Name = name,
            Price = Price.Create(price / 100m),
            Quantity = Quantity.Create(quantity),
            Weight = Weight.Create(weight, WeightMeasure.Kilogram)
        };
        ProductFactory factory = kind.ToLowerInvariant() switch
        {
            "smartphone" => new SmartphoneFactory(),
            "laptop" => new LaptopFactory(),
            "tshirt" => new TShirtFactory(),
            "jacket" => new JacketFactory(),
            "milk" => new MilkFactory(),
            "bread" => new BreadFactory(),
            _ => throw new KeyNotFoundException($"Неизвестный тип товара: {kind}.")
        };
        var product = factory.CreateProduct(dto);
        facade.AddProduct(product);
        _productIds.Push(product.Id);
        return $"Товар добавлен: {product.Id}";
    }

    public void Undo(ShopFacade facade)
    {
        var productId = _productIds.Peek();
        facade.RemoveProduct(productId);
        _productIds.Pop();
    }
}

public sealed class AddWarehouseCommand(string name, int capacity) : IShopCommand
{
    private readonly Stack<string> _warehouseNames = [];

    public bool CanUndo => true;

    public string Execute(ShopFacade facade)
    {
        facade.AddWarehouse(name, capacity);
        _warehouseNames.Push(name);
        return $"Склад '{name}' создан";
    }

    public void Undo(ShopFacade facade)
    {
        var warehouseName = _warehouseNames.Peek();
        facade.Mediator.RemoveWarehouse(warehouseName);
        _warehouseNames.Pop();
    }
}

public sealed class TransferProductCommand(ProductId id, string targetWarehouse) : IShopCommand
{
    private readonly Stack<string> _sourceWarehouses = [];

    public bool CanUndo => true;

    public string Execute(ShopFacade facade)
    {
        var sourceWarehouse = facade.Mediator.FindWarehouseName(id);
        facade.TransferProduct(id, targetWarehouse);
        _sourceWarehouses.Push(sourceWarehouse);
        return $"Товар {id} перемещён на склад '{targetWarehouse}'";
    }

    public void Undo(ShopFacade facade)
    {
        var sourceWarehouse = _sourceWarehouses.Peek();
        facade.Mediator.TransferProduct(id, targetWarehouse, sourceWarehouse);
        _sourceWarehouses.Pop();
    }
}

public sealed class ChangePriceCommand(ProductId id, Price price) : IShopCommand
{
    private readonly Stack<Price> _previousPrices = [];

    public bool CanUndo => true;

    public string Execute(ShopFacade facade)
    {
        var previousPrice = facade.Warehouse.FindById(id).Price;
        facade.ChangePrice(id, price);
        _previousPrices.Push(previousPrice);
        return $"Цена товара {id} изменена: {price}";
    }

    public void Undo(ShopFacade facade)
    {
        var previousPrice = _previousPrices.Peek();
        facade.ChangePrice(id, previousPrice);
        _previousPrices.Pop();
    }
}

public sealed class ChangeQuantityCommand(ProductId id, int delta) : IShopCommand
{
    private readonly Stack<int> _deltas = [];

    public bool CanUndo => true;

    public string Execute(ShopFacade facade)
    {
        facade.ChangeQuantity(id, delta);
        _deltas.Push(delta);
        return $"Остаток товара {id} изменён на {delta}";
    }

    public void Undo(ShopFacade facade)
    {
        var previousDelta = _deltas.Peek();
        facade.ChangeQuantity(id, checked(-previousDelta));
        _deltas.Pop();
    }
}

public sealed class RemoveProductCommand(ProductId id) : IShopCommand
{
    private readonly Stack<Product> _products = [];

    public bool CanUndo => true;

    public string Execute(ShopFacade facade)
    {
        var product = facade.Warehouse.FindById(id).Clone();
        facade.RemoveProduct(id);
        _products.Push(product);
        return $"Товар {id} удалён";
    }

    public void Undo(ShopFacade facade)
    {
        var product = _products.Peek();
        facade.AddProduct(product);
        _products.Pop();
    }
}

public sealed class CreateOrderCommand(string customer, IReadOnlyCollection<OrderLineRequest> lines, string delivery, string region, decimal? discount) : IShopCommand
{
    public bool ChangesState => true;

    public string Execute(ShopFacade facade)
    {
        IDelivery service = delivery.ToLowerInvariant() switch
        {
            "courier" => new CourierDeliver(region),
            "post" => new PostDelivery(region),
            "pickup" => new PickupDelivery(region),
            _ => throw new KeyNotFoundException($"Неизвестный способ доставки: {delivery}.")
        };
        var promotion = discount.HasValue ? new PercentDiscount((float)discount.Value) : null;
        var order = facade.CreateOrder(customer, lines, service, promotion, region);
        return $"Заказ создан: {order.Id}, сумма: {order.TotalPrice}";
    }
}

public sealed class PayCommand(OrderId id) : IShopCommand
{
    public bool ChangesState => true;

    public string Execute(ShopFacade facade)
    {
        facade.ConfirmPayment(id);
        return $"Заказ {id} оплачен";
    }
}

public sealed class PackOrderCommand(OrderId id) : IShopCommand
{
    public bool ChangesState => true;

    public string Execute(ShopFacade facade)
    {
        facade.PackOrder(id);
        return $"Заказ {id} упакован";
    }
}

public sealed class ShipCommand(OrderId id) : IShopCommand
{
    public bool ChangesState => true;

    public string Execute(ShopFacade facade)
    {
        facade.ShipOrder(id);
        return $"Заказ {id} отправлен";
    }
}

public sealed class CancelCommand(OrderId id) : IShopCommand
{
    public bool ChangesState => true;

    public string Execute(ShopFacade facade)
    {
        facade.CancelOrder(id);
        return $"Заказ {id} отменён";
    }
}

public sealed class ShowProductsCommand(string warehouseName = "main") : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowProducts(warehouseName);
}

public sealed class ShowOrdersCommand : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowOrders();
}

public sealed class ShowStatisticsCommand : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowStatistics();
}

public sealed class UndoCommand : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.Undo();
}

public sealed class HelpCommand : IShopCommand
{
    public string Execute(ShopFacade facade) =>
        """
        Доступные команды:

        [Товары и склад]
          add product <smartphone|laptop|tshirt|jacket|milk|bread> "<name>" <price-kopecks> <quantity> <weight-kg>
          change price <id> <kopecks>
          change quantity <id> <delta>
          add warehouse <name> <capacity>
          transfer product <id> <warehouse>

        [Заказы]
          create order "<customer>" <id>:<qty>... <courier|post|pickup> [region] [percent]
          confirm payment <orderId>
          pack order <orderId>
          ship order <orderId>
          deliver order <orderId>
          cancel order <orderId>

        [Просмотр и система]
          show <products|orders|statistics>
          save <filename>
          load <filename>
          undo
          set_logger <console|file|null>
          set_format <text|json|csv>

        Примечание: цена указывается в копейках (RUB), масса — в килограммах (кг).
        """;
}
