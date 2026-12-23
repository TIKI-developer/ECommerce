namespace ECommerce.Application.Commands.Information;

public sealed class ShowOrdersCommand : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowOrders();
}
