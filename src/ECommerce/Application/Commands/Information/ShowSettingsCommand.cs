namespace ECommerce.Application.Commands.Information;

public sealed class ShowSettingsCommand : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowSettings();
}
