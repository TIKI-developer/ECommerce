namespace ECommerce.Application.Commands;

public sealed class SaveShopCommand(string filename) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.SaveShop(filename);
        return $"Состояние магазина сохранено: {filename}";
    }
}
