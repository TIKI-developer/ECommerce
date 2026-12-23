using ECommerce.Domain.ProductContext;

namespace ECommerce.Application.Commands.Products;

public sealed class RemoveProductCommand(ProductId id) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.RemoveProduct(id);
        return $"Товар {id} удалён";
    }
}
