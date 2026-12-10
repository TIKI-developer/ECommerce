namespace ECommerce.Application.Integration;

public interface IShopCommand
{
    string Execute(ShopFacade facade);
}
