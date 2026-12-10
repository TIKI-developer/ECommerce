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
        return $"Товар добавлен: {product.Id}";
    }
}

public sealed class AddWarehouseCommand(string name, int capacity) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.AddWarehouse(name, capacity);
        return $"Склад '{name}' создан";
    }
}

public sealed class TransferProductCommand(ProductId id, string targetWarehouse) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.TransferProduct(id, targetWarehouse);
        return $"Товар {id} перемещён на склад '{targetWarehouse}'";
    }
}

public sealed class ChangePriceCommand(ProductId id, Price price) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.ChangePrice(id, price);
        return $"Цена товара {id} изменена: {price}";
    }
}

public sealed class ChangeQuantityCommand(ProductId id, int delta) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.ChangeQuantity(id, delta);
        return $"Остаток товара {id} изменён на {delta}";
    }
}

public sealed class RemoveProductCommand(ProductId id) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.RemoveProduct(id);
        return $"Товар {id} удалён";
    }
}

public sealed class CreateOrderCommand(string customer, IReadOnlyCollection<OrderLineRequest> lines, string delivery, string region, decimal? discount) : IShopCommand
{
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
    public string Execute(ShopFacade facade)
    {
        facade.ConfirmPayment(id);
        return $"Заказ {id} оплачен";
    }
}

public sealed class ShipCommand(OrderId id) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.ShipOrder(id);
        return $"Заказ {id} отправлен";
    }
}

public sealed class CancelCommand(OrderId id) : IShopCommand
{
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

public sealed class HelpCommand : IShopCommand
{
    public string Execute(ShopFacade facade) => "Команды: add product <smartphone|laptop|tshirt|jacket|milk|bread> \"name\" <price-kopecks> <quantity> <weight-kg>; change price <id> <kopecks>; change quantity <id> <delta>; add warehouse <name> <capacity>; transfer product <id> <warehouse>; create order \"customer\" <id>:<qty>... <courier|post|pickup> [region] [percent]; confirm payment <orderId>; ship order <orderId>; deliver order <orderId>; cancel order <orderId>; show products|orders|statistics; set_logger <console|file|null>; set_format <text|json|csv>. Цена — RUB в копейках, масса — кг.";
}
