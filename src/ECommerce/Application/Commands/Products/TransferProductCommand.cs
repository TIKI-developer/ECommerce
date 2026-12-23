using ECommerce.Domain.ProductContext;

namespace ECommerce.Application.Commands.Products;

public sealed class TransferProductCommand(ProductId id, string targetWarehouse) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.TransferProduct(id, targetWarehouse);
        return $"Товар {id} перемещён на склад '{targetWarehouse}'";
    }
}
