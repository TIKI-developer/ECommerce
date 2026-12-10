using ECommerce.Application.ProductContext;
using ECommerce.Core.Parsing;

namespace ECommerce.Application.Integration.Input;

public sealed class ProductInputHandler : ShopInputHandler
{
    protected override bool CanHandle(CommandLine request) => request.Verb.ToLowerInvariant() is "add" or "change" or "remove" or "transfer";

    protected override IShopCommand Process(CommandLine request)
    {
        var tokens = request.Tokens;
        if (request.Verb.Equals("add", StringComparison.OrdinalIgnoreCase) &&
            tokens.Count >= 2 && tokens[1].Equals("product", StringComparison.OrdinalIgnoreCase))
        {
            if (tokens.Count != 7)
            {
                throw Invalid(request, "add product <kind> \"name\" <price-rubles> <quantity> <weight-kg>");
            }

            var reader = new ArgumentReader(request, 2);
            var kind = reader.ReadString("kind");
            var name = reader.ReadString("name");
            var price = reader.ReadDecimal("price-rubles");
            var quantity = reader.ReadInt("quantity");
            var weight = reader.ReadDecimal("weight-kg");
            reader.EnsureEnd("add product <kind> \"name\" <price-rubles> <quantity> <weight-kg>");
            return new AddProductCommand(kind, name, price, quantity, weight);
        }

        if (request.Verb.Equals("change", StringComparison.OrdinalIgnoreCase) && tokens.Count == 4)
        {
            var reader = new ArgumentReader(request, 2);
            var id = new ProductId(reader.ReadInt("productId"));
            var value = reader.ReadString(tokens[1].Equals("price", StringComparison.OrdinalIgnoreCase) ? "price-rubles" : "delta");
            reader.EnsureEnd("change price|quantity <productId> <value>");
            if (tokens[1].Equals("price", StringComparison.OrdinalIgnoreCase))
            {
                return new ChangePriceCommand(id, Shared.ValueObjects.Price.Create(ParseDecimal(value, request, "price-rubles")));
            }

            if (tokens[1].Equals("quantity", StringComparison.OrdinalIgnoreCase))
            {
                return new ChangeQuantityCommand(id, ParseInt(value, request, "delta"));
            }
        }

        if (request.Verb.Equals("remove", StringComparison.OrdinalIgnoreCase) && tokens.Count == 3 &&
            tokens[1].Equals("product", StringComparison.OrdinalIgnoreCase))
        {
            return new RemoveProductCommand(new ProductId(ParseInt(tokens[2], request, "productId")));
        }

        throw Invalid(request, "add product ..., change price|quantity ..., remove product <productId>");
    }

    private static decimal ParseDecimal(string value, CommandLine request, string name) =>
        decimal.TryParse(value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var result)
            ? result
            : throw Invalid(request, $"... <{name}>", $"аргумент {name} должен быть десятичным числом");

    private static int ParseInt(string value, CommandLine request, string name) =>
        int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var result)
            ? result
            : throw Invalid(request, $"... <{name}>", $"аргумент {name} должен быть целым числом");
}
