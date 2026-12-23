namespace ECommerce.Application.Integration;

/// <summary>Действие пользователя. Получатель всех команд — фасад.</summary>
public interface IShopCommand
{
    string Execute(ShopFacade facade);
}
