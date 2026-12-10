using ECommerce.Application.OrderContext;

namespace ECommerce.Application.Integration;

public sealed class DeliverCommand(OrderId id) : IShopCommand
{
    public bool ChangesState => true;

    public string Execute(ShopFacade facade)
    {
        facade.DeliverOrder(id);
        return $"Заказ {id} доставлен";
    }
}
