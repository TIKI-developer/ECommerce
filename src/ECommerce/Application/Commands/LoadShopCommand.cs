namespace ECommerce.Application.Commands;

public sealed class LoadShopCommand(string filename) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.LoadShop(filename);
        return $"Состояние магазина загружено: {filename}";
    }
}
