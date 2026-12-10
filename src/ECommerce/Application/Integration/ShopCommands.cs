using System.Globalization;
using System.Text.RegularExpressions;
using ECommerce.Application.DeliveryContext;
using ECommerce.Application.DiscountContext;
using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;
using ECommerce.Application.ProductContext.Dto;
using ECommerce.Application.ProductContext.Factories;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Integration;

internal static class CommandArguments
{
    public static string[] Tokenize(string input) =>
        Regex.Matches(input, "\\\"([^\\\"]*)\\\"|(\\S+)")
            .Select(match => match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value)
            .ToArray();

    public static int Int(string value, string name) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)
            ? result
            : throw new FormatException($"Аргумент {name} должен быть целым числом.");

    public static decimal Decimal(string value, string name) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result)
            ? result
            : throw new FormatException($"Аргумент {name} должен быть числом.");

    public static ProductId ProductId(string value) => new(Int(value, "productId"));
    public static OrderId OrderId(string value) => ECommerce.Application.OrderContext.OrderId.FromValue(Int(value, "orderId"));
}

public sealed class ProductCommandHandler : ICommandHandler
{
    public bool TryCreate(string input, out IShopCommand? command)
    {
        var tokens = CommandArguments.Tokenize(input);
        command = null;
        if (tokens.Length == 0 || tokens[0].ToLowerInvariant() is not ("add" or "change" or "remove" or "transfer"))
        {
            return false;
        }

        command = tokens[0].ToLowerInvariant() switch
        {
            "add" when tokens.Length >= 7 && tokens[1].Equals("product", StringComparison.OrdinalIgnoreCase) =>
                new AddProductCommand(tokens[2], tokens[3], CommandArguments.Decimal(tokens[4], "price"),
                    CommandArguments.Int(tokens[5], "quantity"), CommandArguments.Decimal(tokens[6], "weight")),
            "change" when tokens.Length == 4 && tokens[1].Equals("price", StringComparison.OrdinalIgnoreCase) =>
                new ChangePriceCommand(CommandArguments.ProductId(tokens[2]),
                    Price.Create(CommandArguments.Decimal(tokens[3], "price"))),
            "change" when tokens.Length == 4 && tokens[1].Equals("quantity", StringComparison.OrdinalIgnoreCase) =>
                new ChangeQuantityCommand(CommandArguments.ProductId(tokens[2]), CommandArguments.Int(tokens[3], "delta")),
            "remove" when tokens.Length == 3 && tokens[1].Equals("product", StringComparison.OrdinalIgnoreCase) =>
                new RemoveProductCommand(CommandArguments.ProductId(tokens[2])),
            "transfer" when tokens.Length == 3 =>
                throw new FormatException("Перенос требует идентификатор товара и целевой склад API."),
            _ => throw new FormatException("Неверные аргументы команды управления товарами.")
        };
        return true;
    }
}

public sealed class OrderCommandHandler : ICommandHandler
{
    public bool TryCreate(string input, out IShopCommand? command)
    {
        var tokens = CommandArguments.Tokenize(input);
        command = null;
        if (tokens.Length == 0 || !tokens[0].Equals("order", StringComparison.OrdinalIgnoreCase) &&
            !tokens[0].Equals("create", StringComparison.OrdinalIgnoreCase) &&
            !tokens[0].Equals("confirm", StringComparison.OrdinalIgnoreCase) &&
            !tokens[0].Equals("ship", StringComparison.OrdinalIgnoreCase) &&
            !tokens[0].Equals("cancel", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (tokens[0].Equals("create", StringComparison.OrdinalIgnoreCase) && tokens.Length >= 6 &&
            tokens[1].Equals("order", StringComparison.OrdinalIgnoreCase))
        {
            var lines = tokens.Skip(3).TakeWhile(token => token.Contains(':')).Select(ParseLine).ToArray();
            var deliveryIndex = 3 + lines.Length;
            if (lines.Length == 0 || deliveryIndex >= tokens.Length)
            {
                throw new FormatException("Формат: create order \"клиент\" <id>:<qty>... <courier|post|pickup> [регион] [процент].");
            }

            var delivery = tokens[deliveryIndex];
            var region = deliveryIndex + 1 < tokens.Length ? tokens[deliveryIndex + 1] : "Default";
            var percent = deliveryIndex + 2 < tokens.Length ? CommandArguments.Decimal(tokens[deliveryIndex + 2], "discount") : (decimal?)null;
            command = new CreateOrderCommand(tokens[2], lines, delivery, region, percent);
            return true;
        }

        if (tokens.Length == 3 && tokens[0].Equals("confirm", StringComparison.OrdinalIgnoreCase) &&
            tokens[1].Equals("payment", StringComparison.OrdinalIgnoreCase))
        {
            command = new PayCommand(CommandArguments.OrderId(tokens[2]));
            return true;
        }

        if (tokens.Length == 3 && tokens[0].Equals("ship", StringComparison.OrdinalIgnoreCase) && tokens[1].Equals("order", StringComparison.OrdinalIgnoreCase))
        {
            command = new ShipCommand(CommandArguments.OrderId(tokens[2]));
            return true;
        }

        if (tokens.Length == 3 && tokens[0].Equals("cancel", StringComparison.OrdinalIgnoreCase) && tokens[1].Equals("order", StringComparison.OrdinalIgnoreCase))
        {
            command = new CancelCommand(CommandArguments.OrderId(tokens[2]));
            return true;
        }

        throw new FormatException("Неверные аргументы команды заказа.");
    }

    private static OrderLineRequest ParseLine(string token)
    {
        var parts = token.Split(':');
        if (parts.Length != 2)
        {
            throw new FormatException($"Позиция {token} должна иметь формат <productId>:<quantity>.");
        }

        return new OrderLineRequest(CommandArguments.ProductId(parts[0]), CommandArguments.Int(parts[1], "quantity"));
    }
}

public sealed class InformationCommandHandler : ICommandHandler
{
    public bool TryCreate(string input, out IShopCommand? command)
    {
        var tokens = CommandArguments.Tokenize(input);
        command = tokens.Length switch
        {
            1 when tokens[0].Equals("help", StringComparison.OrdinalIgnoreCase) => new HelpCommand(),
            2 when tokens[0].Equals("show", StringComparison.OrdinalIgnoreCase) &&
                (tokens[1].Equals("products", StringComparison.OrdinalIgnoreCase) || tokens[1].Equals("warehouse", StringComparison.OrdinalIgnoreCase)) => new ShowProductsCommand(),
            2 when tokens[0].Equals("show", StringComparison.OrdinalIgnoreCase) && tokens[1].Equals("orders", StringComparison.OrdinalIgnoreCase) => new ShowOrdersCommand(),
            2 when tokens[0].Equals("show", StringComparison.OrdinalIgnoreCase) && tokens[1].Equals("statistics", StringComparison.OrdinalIgnoreCase) => new ShowStatisticsCommand(),
            _ => null
        };
        return command is not null;
    }
}

public sealed class AddProductCommand(string kind, string name, decimal price, int quantity, decimal weight) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        var dto = new CreateProductDto { Name = name, Price = Price.Create(price), Quantity = Quantity.Create(quantity), Weight = Weight.Create(weight, WeightMeasure.Kilogram) };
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

public sealed class ChangePriceCommand(ProductId id, Price price) : IShopCommand
{
    public string Execute(ShopFacade facade) { facade.ChangePrice(id, price); return $"Цена товара {id} изменена: {price}"; }
}

public sealed class ChangeQuantityCommand(ProductId id, int delta) : IShopCommand
{
    public string Execute(ShopFacade facade) { facade.ChangeQuantity(id, delta); return $"Остаток товара {id} изменён на {delta}"; }
}

public sealed class RemoveProductCommand(ProductId id) : IShopCommand
{
    public string Execute(ShopFacade facade) { facade.RemoveProduct(id); return $"Товар {id} удалён"; }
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
    public string Execute(ShopFacade facade) { facade.ConfirmPayment(id); return $"Заказ {id} оплачен"; }
}

public sealed class ShipCommand(OrderId id) : IShopCommand
{
    public string Execute(ShopFacade facade) { facade.ShipOrder(id); return $"Заказ {id} отправлен"; }
}

public sealed class CancelCommand(OrderId id) : IShopCommand
{
    public string Execute(ShopFacade facade) { facade.CancelOrder(id); return $"Заказ {id} отменён"; }
}

public sealed class ShowProductsCommand : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowProducts();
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
    public string Execute(ShopFacade facade) => "Команды: add product <smartphone|laptop|tshirt|jacket|milk|bread> \"name\" <price-kopecks> <quantity> <weight-kg>; change price <id> <kopecks>; change quantity <id> <delta>; create order \"customer\" <id>:<qty>... <courier|post|pickup> [region] [percent]; confirm payment <orderId>; ship order <orderId>; cancel order <orderId>; show products|orders|statistics. Цена — RUB в копейках, масса — кг.";
}
