using ECommerce.Domain.ProductContext;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Application.Commands.Products;

public sealed class ChangePriceCommand(ProductId id, Price price) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.ChangePrice(id, price);
        return $"Цена товара {id}: {price}";
    }
}
