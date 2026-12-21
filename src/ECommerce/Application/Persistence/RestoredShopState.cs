using ECommerce.Application.Integration;
using ECommerce.Application.OrderContext;
using ECommerce.Application.WarehouseContext;

namespace ECommerce.Application.Persistence;

internal sealed record RestoredShopState(Warehouse MainWarehouse, OrderManager Orders, ShopMediator Mediator);
