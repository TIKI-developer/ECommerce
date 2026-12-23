using ECommerce.Domain.DeliveryContext;
using ECommerce.Domain.DiscountContext;

namespace ECommerce.Application.Commands.Orders;

public sealed class CreateOrderCommand(
    string customer,
    IReadOnlyCollection<OrderLineRequest> lines,
    IDelivery delivery,
    IReadOnlyCollection<IDiscount> discounts,
    string region) : IShopCommand
{
    public string Execute(ShopFacade facade)
    {
        var order = facade.CreateOrder(customer, lines, delivery, discounts, region);
        return $"Заказ создан, ID: {order.Id}, сумма: {order.TotalPrice}";
    }
}
