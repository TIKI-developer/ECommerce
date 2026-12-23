namespace ECommerce.Application.Commands.Information;

public sealed class ShowProductsCommand(string warehouseName) : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowProducts(warehouseName);
}
