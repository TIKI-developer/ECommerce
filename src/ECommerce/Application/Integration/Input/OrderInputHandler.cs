using ECommerce.Application.OrderContext;
using ECommerce.Application.ProductContext;
using ECommerce.Core.Parsing;
using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.Integration.Input;

public sealed class OrderInputHandler : ShopInputHandler
{
    protected override bool CanHandle(CommandLine request) => request.Verb.ToLowerInvariant() is "create" or "confirm" or "pack" or "ship" or "cancel" or "deliver";

    protected override IShopCommand Process(CommandLine request)
    {
        var tokens = request.Tokens;
        if (request.Verb.Equals("create", StringComparison.OrdinalIgnoreCase))
        {
            if (tokens.Count < 5 || !tokens[1].Equals("order", StringComparison.OrdinalIgnoreCase))
            {
                throw Invalid(request, "create order \"customer\" <productId>:<quantity>... <courier|post|pickup> [region] [percent]");
            }

            var lines = new List<OrderLineRequest>();
            var index = 3;
            while (index < tokens.Count && tokens[index].Contains(':', StringComparison.Ordinal))
            {
                lines.Add(ParseLine(tokens[index], request));
                index++;
            }

            if (lines.Count == 0 || index >= tokens.Count)
            {
                throw Invalid(request, "create order \"customer\" <productId>:<quantity>... <courier|post|pickup> [region] [percent]");
            }

            var delivery = tokens[index++];
            if (delivery is not ("courier" or "post" or "pickup"))
            {
                throw Invalid(request, "create order \"customer\" <productId>:<quantity>... <courier|post|pickup> [region] [percent]");
            }

            var region = index < tokens.Count ? tokens[index++] : "Default";
            decimal? percent = index < tokens.Count ? ParseDecimal(tokens[index++], request, "percent") : null;
            if (index != tokens.Count)
            {
                throw Invalid(request, "create order \"customer\" <productId>:<quantity>... <courier|post|pickup> [region] [percent]");
            }

            return new CreateOrderCommand(tokens[2], lines, delivery, region, percent);
        }

        if (request.Verb.Equals("confirm", StringComparison.OrdinalIgnoreCase) && tokens.Count == 3 &&
            tokens[1].Equals("payment", StringComparison.OrdinalIgnoreCase))
        {
            return new PayCommand(OrderId.FromValue(ParseInt(tokens[2], request, "orderId")));
        }

        if (request.Verb.Equals("pack", StringComparison.OrdinalIgnoreCase) && tokens.Count == 3 &&
            tokens[1].Equals("order", StringComparison.OrdinalIgnoreCase))
        {
            return new PackOrderCommand(OrderId.FromValue(ParseInt(tokens[2], request, "orderId")));
        }

        if (request.Verb.Equals("ship", StringComparison.OrdinalIgnoreCase) && tokens.Count == 3 &&
            tokens[1].Equals("order", StringComparison.OrdinalIgnoreCase))
        {
            return new ShipCommand(OrderId.FromValue(ParseInt(tokens[2], request, "orderId")));
        }

        if (request.Verb.Equals("cancel", StringComparison.OrdinalIgnoreCase) && tokens.Count == 3 &&
            tokens[1].Equals("order", StringComparison.OrdinalIgnoreCase))
        {
            return new CancelCommand(OrderId.FromValue(ParseInt(tokens[2], request, "orderId")));
        }

        if (request.Verb.Equals("deliver", StringComparison.OrdinalIgnoreCase) && tokens.Count == 3 &&
            tokens[1].Equals("order", StringComparison.OrdinalIgnoreCase))
        {
            return new DeliverCommand(OrderId.FromValue(ParseInt(tokens[2], request, "orderId")));
        }

        throw Invalid(request, "create order ..., confirm payment <orderId>, ship|cancel|deliver order <orderId>");
    }

    private static OrderLineRequest ParseLine(string token, CommandLine request)
    {
        var parts = token.Split(':');
        if (parts.Length != 2)
        {
            throw Invalid(request, "<productId>:<quantity>", $"позиция '{token}' имеет неверный формат");
        }

        return new OrderLineRequest(
            new ProductId(ParseInt(parts[0], request, "productId")),
            ParseInt(parts[1], request, "quantity"));
    }

    private static decimal ParseDecimal(string value, CommandLine request, string name) =>
        decimal.TryParse(value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var result)
            ? result
            : throw Invalid(request, "... [percent]", $"аргумент {name} должен быть десятичным числом");

    private static int ParseInt(string value, CommandLine request, string name) =>
        int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var result)
            ? result
            : throw Invalid(request, "... <number>", $"аргумент {name} должен быть целым числом");
}
