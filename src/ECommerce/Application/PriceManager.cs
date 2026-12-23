using System.Globalization;
using ECommerce.Core.Interfaces;
using ECommerce.Core.Logging;
using ECommerce.Domain.ProductContext;
using ECommerce.Domain.Shared.ValueObjects;
using ECommerce.Domain.WarehouseContext;

namespace ECommerce.Application;

/// <summary>Изменение цен с записью старой и новой цены и автора.</summary>
public sealed class PriceManager(ILogger logger)
{
    public void ChangePrice(Warehouse warehouse, ProductId id, Price price, string user = "admin")
    {
        ArgumentNullException.ThrowIfNull(warehouse);
        var product = warehouse.FindById(id)
            ?? throw new KeyNotFoundException($"Товар с идентификатором {id} не найден.");

        var oldPrice = product.Price;
        product.SetPrice(price);
        warehouse.UpdateProduct(product);

        logger.Log(LogEvent.Info("PRICE", string.Create(CultureInfo.InvariantCulture,
            $"price change: {product.Name} old={oldPrice.Value:0.00} new={price.Value:0.00} (user: {user})")));
    }
}
