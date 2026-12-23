using ECommerce.Domain.ProductContext;

namespace ECommerce.Application.Commands.Products;

public sealed class ChangeQuantityCommand(ProductId id, int delta) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.ChangeQuantity(id, delta);
        return $"Остаток товара {id} изменён на {delta}";
    }
}
