namespace ECommerce.Application.Commands.Information;

public sealed class ShowStatisticsCommand : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowStatistics();
}
