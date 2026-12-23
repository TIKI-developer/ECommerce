using ECommerce.Application;
using ECommerce.Application.Commands.Orders;
using ECommerce.Cli.Core;
using ECommerce.Domain.DeliveryContext;
using ECommerce.Domain.DiscountContext;
using ECommerce.Domain.DiscountContext.Discounts;
using ECommerce.Domain.OrderContext;

namespace ECommerce.Cli.Handlers;

public sealed class OrderInputHandler : ShopInputHandler
{
    private const string Usage =
        "create order \"клиент\" <productId>:<кол-во>... <courier|post|pickup> [регион] [акции] | " +
        "confirm payment <orderId> | ship|deliver|cancel order <orderId>";

    protected override bool CanHandle(CommandLine request) =>
        Verb(request) is "create" or "confirm" or "ship" or "deliver" or "cancel";

    protected override IShopCommand Process(CommandLine request)
    {
        var reader = new ArgumentReader(request, Usage, startIndex: 2);
        IShopCommand command = Action(request) switch
        {
            "create order" => ReadNewOrder(reader),
            "confirm payment" => new PayOrderCommand(ReadOrderId(reader)),
            "ship order" => new ShipOrderCommand(ReadOrderId(reader)),
            "deliver order" => new DeliverOrderCommand(ReadOrderId(reader)),
            "cancel order" => new CancelOrderCommand(ReadOrderId(reader)),
            _ => throw reader.Error("неизвестный вариант команды")
        };

        reader.EnsureEnd();
        return command;
    }

    private static OrderId ReadOrderId(ArgumentReader reader) =>
        OrderId.FromValue(reader.ReadPositiveInt("orderId"));

    private static CreateOrderCommand ReadNewOrder(ArgumentReader reader)
    {
        var customer = reader.ReadString("клиент");
        if (string.IsNullOrWhiteSpace(customer))
        {
            throw reader.Error("<клиент> не может быть пустым");
        }

        // Позиции имеют вид id:количество, первое слово без ':' — способ доставки.
        var lines = new List<OrderLineRequest>();
        var token = reader.ReadString("позиция");
        while (token.Contains(':'))
        {
            lines.Add(ParseLine(reader, token));
            token = reader.ReadString("доставка");
        }

        if (lines.Count == 0)
        {
            throw reader.Error("нужна хотя бы одна позиция <productId>:<кол-во>");
        }

        var deliveryKind = token.ToLowerInvariant();
        string? region = null;
        var discounts = new List<IDiscount>();
        while (reader.HasNext)
        {
            var option = reader.ReadString("акция");
            if (option.Equals("free-delivery", StringComparison.OrdinalIgnoreCase) || option.Contains(':'))
            {
                discounts.Add(ParseDiscount(reader, option));
            }
            else if (region is null && discounts.Count == 0)
            {
                region = option;
            }
            else
            {
                throw reader.Error($"лишний аргумент '{option}'");
            }
        }

        region ??= "Default";
        IDelivery delivery = deliveryKind switch
        {
            "courier" => new CourierDeliver(region),
            "post" => new PostDelivery(region),
            "pickup" => new PickupDelivery(region),
            _ => throw reader.Error($"неизвестный способ доставки '{deliveryKind}'")
        };

        return new CreateOrderCommand(customer, lines, delivery, discounts, region);
    }

    private static OrderLineRequest ParseLine(ArgumentReader reader, string token)
    {
        var parts = token.Split(':');
        return parts.Length == 2
            ? new OrderLineRequest(
                new(reader.ParsePositiveInt(parts[0], "productId")),
                reader.ParsePositiveInt(parts[1], "кол-во"))
            : throw reader.Error($"неверная позиция '{token}'");
    }

    private static IDiscount ParseDiscount(ArgumentReader reader, string option)
    {
        var parts = option.ToLowerInvariant().Split(':');
        return parts switch
        {
            ["free-delivery"] => new FreeDeliveryDiscount(),
            ["percent", var value] => new PercentDiscount(ParsePercentage(reader, value)),
            ["cashback", var value] => new CashbackDiscount(ParsePercentage(reader, value)),
            _ => throw reader.Error($"неизвестная акция '{option}'")
        };
    }

    private static float ParsePercentage(ArgumentReader reader, string value)
    {
        var percentage = reader.ParseNonNegativeDecimal(value, "процент");
        return percentage <= 100
            ? (float)percentage
            : throw reader.Error("<процент> должен быть от 0 до 100");
    }
}
