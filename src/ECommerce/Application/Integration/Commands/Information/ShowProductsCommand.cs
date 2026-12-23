namespace ECommerce.Application.Integration;

public sealed class ShowProductsCommand(string warehouseName) : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowProducts(warehouseName);
}
