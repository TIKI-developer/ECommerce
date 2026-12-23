namespace ECommerce.Application.Integration;

public sealed class ShowOrdersCommand : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowOrders();
}
