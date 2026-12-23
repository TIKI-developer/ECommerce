namespace ECommerce.Application.Commands.Products;

public sealed class AddWarehouseCommand(string name, int capacity) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        facade.AddWarehouse(name, capacity);
        return $"Склад '{name}' создан";
    }
}
