namespace ECommerce.Application.Integration;

public sealed class ShowStatisticsCommand : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShowStatistics();
}
