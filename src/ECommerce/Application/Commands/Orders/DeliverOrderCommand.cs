using ECommerce.Domain.OrderContext;

namespace ECommerce.Application.Commands.Orders;

public sealed class DeliverOrderCommand(OrderId id) : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.DeliverOrder(id)
        ? $"Заказ {id} доставлен"
        : $"Заказ {id} уже доставлен, изменений нет";
}
