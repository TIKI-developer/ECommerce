using ECommerce.Application;
using ECommerce.Domain.OrderContext;

namespace ECommerce.Persistence;

internal sealed record RestoredShopState(
    WarehouseRegistry Warehouses,
    OrderManager Orders,
    ShopMediator Mediator);
