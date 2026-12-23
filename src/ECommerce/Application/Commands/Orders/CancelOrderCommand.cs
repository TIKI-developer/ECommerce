using ECommerce.Domain.OrderContext;

namespace ECommerce.Application.Commands.Orders;

public sealed class CancelOrderCommand(OrderId id) : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.CancelOrder(id)
        ? $"Заказ {id} отменён"
        : $"Заказ {id} уже отменён, изменений нет";
}
