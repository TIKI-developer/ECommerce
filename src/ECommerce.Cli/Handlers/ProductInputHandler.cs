using ECommerce.Application;
using ECommerce.Application.Commands.Products;
using ECommerce.Cli.Core;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Cli.Handlers;

public sealed class ProductInputHandler : ShopInputHandler
{
    private const string Usage =
        "add product <тип> \"название\" <цена> <количество> <вес> | add warehouse <имя> <вместимость> | " +
        "change price <id> <цена> | change quantity <id> <дельта> | remove product <id> | transfer product <id> <склад>";

    protected override bool CanHandle(CommandLine request) =>
        Verb(request) is "add" or "change" or "remove" or "transfer";

    protected override IShopCommand Process(CommandLine request)
    {
        var reader = new ArgumentReader(request, Usage, startIndex: 2);
        IShopCommand command = Action(request) switch
        {
            "add product" => ReadNewProduct(reader),
            "add warehouse" => new AddWarehouseCommand(
                reader.ReadString("имя"), reader.ReadPositiveInt("вместимость")),
            "change price" => new ChangePriceCommand(
                ReadProductId(reader), Price.Create(reader.ReadNonNegativeDecimal("цена"))),
            "change quantity" => ReadQuantityChange(reader),
            "remove product" => new RemoveProductCommand(ReadProductId(reader)),
            "transfer product" => new TransferProductCommand(ReadProductId(reader), reader.ReadString("склад")),
            _ => throw reader.Error("неизвестный вариант команды")
        };

        reader.EnsureEnd();
        return command;
    }

    private static ProductId ReadProductId(ArgumentReader reader) => new(reader.ReadPositiveInt("productId"));

    private static ChangeQuantityCommand ReadQuantityChange(ArgumentReader reader)
    {
        var id = ReadProductId(reader);
        var delta = reader.ReadInt("дельта");
        return delta is 0 or int.MinValue
            ? throw reader.Error("<дельта> должна быть ненулевым числом")
            : new ChangeQuantityCommand(id, delta);
    }

    private static AddProductCommand ReadNewProduct(ArgumentReader reader)
    {
        var kind = reader.ReadString("тип");
        var name = reader.ReadString("название");
        if (string.IsNullOrWhiteSpace(name))
        {
            throw reader.Error("<название> не может быть пустым");
        }

        var price = Price.Create(reader.ReadNonNegativeDecimal("цена"));
        var quantity = reader.ReadInt("количество");
        if (quantity < 0)
        {
            throw reader.Error("<количество> не может быть отрицательным");
        }

        var weight = reader.ReadNonNegativeDecimal("вес");

        var (factory, dto) = ProductInput.Create(
                kind, name, price, Quantity.Create(quantity), Weight.FromKilograms(weight))
            ?? throw reader.Error($"неизвестный тип товара '{kind}'");

        return new AddProductCommand(factory, dto);
    }
}
