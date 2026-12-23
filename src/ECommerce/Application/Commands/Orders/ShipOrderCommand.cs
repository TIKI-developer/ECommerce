using ECommerce.Domain.OrderContext;

namespace ECommerce.Application.Commands.Orders;

public sealed class ShipOrderCommand(OrderId id) : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ShipOrder(id)
        ? $"Заказ {id} отправлен"
        : $"Заказ {id} уже отправлен, изменений нет";
}
