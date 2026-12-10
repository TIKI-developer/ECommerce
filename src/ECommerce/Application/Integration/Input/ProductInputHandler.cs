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
            tokens.Count == 4 && tokens[1].Equals("warehouse", StringComparison.OrdinalIgnoreCase))
        {
            var reader = new ArgumentReader(request, 2);
            var name = reader.ReadString("name");
            var capacity = reader.ReadInt("capacity");
            reader.EnsureEnd("add warehouse <name> <capacity>");
            return new AddWarehouseCommand(name, capacity);
        }

        if (request.Verb.Equals("add", StringComparison.OrdinalIgnoreCase) &&
            tokens.Count >= 2 && tokens[1].Equals("product", StringComparison.OrdinalIgnoreCase))
        {
            if (tokens.Count != 7)
            {
                throw Invalid(request, "add product <kind> \"name\" <price-kopecks> <quantity> <weight-kg>");
            }

            var reader = new ArgumentReader(request, 2);
            var kind = reader.ReadString("kind");
            var name = reader.ReadString("name");
            var price = reader.ReadDecimal("price-kopecks");
            var quantity = reader.ReadInt("quantity");
            var weight = reader.ReadDecimal("weight-kg");
            reader.EnsureEnd("add product <kind> \"name\" <price-kopecks> <quantity> <weight-kg>");
            return new AddProductCommand(kind, name, price, quantity, weight);
        }

        if (request.Verb.Equals("change", StringComparison.OrdinalIgnoreCase) && tokens.Count == 4)
        {
            var reader = new ArgumentReader(request, 2);
            var id = new ProductId(reader.ReadInt("productId"));
            if (tokens[1].Equals("price", StringComparison.OrdinalIgnoreCase))
            {
                var price = reader.ReadDecimal("price-kopecks");
                reader.EnsureEnd("change price <productId> <price-kopecks>");
                return new ChangePriceCommand(id, Shared.ValueObjects.Price.Create(price / 100m));
            }

            if (tokens[1].Equals("quantity", StringComparison.OrdinalIgnoreCase))
            {
                var delta = reader.ReadInt("delta");
                reader.EnsureEnd("change quantity <productId> <delta>");
                return new ChangeQuantityCommand(id, delta);
            }
        }

        if (request.Verb.Equals("remove", StringComparison.OrdinalIgnoreCase) && tokens.Count == 3 &&
            tokens[1].Equals("product", StringComparison.OrdinalIgnoreCase))
        {
            var reader = new ArgumentReader(request, 2);
            var id = new ProductId(reader.ReadInt("productId"));
            reader.EnsureEnd("remove product <productId>");
            return new RemoveProductCommand(id);
        }

        if (request.Verb.Equals("transfer", StringComparison.OrdinalIgnoreCase) && tokens.Count == 4 &&
            tokens[1].Equals("product", StringComparison.OrdinalIgnoreCase))
        {
            var reader = new ArgumentReader(request, 2);
            var id = new ProductId(reader.ReadInt("productId"));
            var targetWarehouse = reader.ReadString("warehouse");
            reader.EnsureEnd("transfer product <productId> <warehouse>");
            return new TransferProductCommand(id, targetWarehouse);
        }

        throw Invalid(request, "add product|warehouse ..., change price|quantity ..., remove product <productId>, transfer product <productId> <warehouse>");
    }

}
