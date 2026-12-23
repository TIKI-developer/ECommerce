namespace ECommerce.Application.Commands.Logging;

public sealed class SetFormatCommand(string format) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.SetLogFormat(format);
        return $"Формат логов: {format}";
    }
}
