namespace ECommerce.Application.Commands.Logging;

public sealed class SetLoggerCommand(string type, string? filePath) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.SetLogger(type, filePath);
        return filePath is null ? $"Логгер: {type}" : $"Логгер: {type} ({filePath})";
    }
}
