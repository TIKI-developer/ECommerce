namespace ECommerce.Application.Integration;

public sealed class SaveShopCommand(string filename) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.SaveShop(filename);
        return $"Состояние магазина сохранено: {filename}";
    }
}

public sealed class LoadShopCommand(string filename) : IShopCommand
{
    public bool ChangesState => true;

    public string Execute(ShopFacade facade)
    {
        facade.LoadShop(filename);
        return $"Состояние магазина загружено: {filename}";
    }
}
