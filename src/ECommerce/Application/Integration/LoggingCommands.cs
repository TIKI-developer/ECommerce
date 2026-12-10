namespace ECommerce.Application.Integration;

public sealed class SetLoggerCommand(string type, string? filePath) : IShopCommand
{
    public bool ChangesState => true;

    public string Execute(ShopFacade facade)
    {
        facade.SetLogger(type, filePath);
        return $"Логгер переключён: {type}";
    }
}

public sealed class SetFormatCommand(string format) : IShopCommand
{
    public bool ChangesState => true;

    public string Execute(ShopFacade facade)
    {
        facade.SetFormat(format);
        return $"Формат логирования переключён: {format}";
    }
}
