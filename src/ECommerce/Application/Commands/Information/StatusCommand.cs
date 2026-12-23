namespace ECommerce.Application.Commands.Information;

public sealed class StatusCommand : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowStatus();
}
