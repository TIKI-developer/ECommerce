using ECommerce.Domain.OrderContext;

namespace ECommerce.Application.Integration;

public sealed class PayOrderCommand(OrderId id) : IShopCommand
{
    public string Execute(ShopFacade facade) => facade.ConfirmPayment(id)
        ? $"Заказ {id} оплачен"
        : $"Заказ {id} уже оплачен, изменений нет";
}
