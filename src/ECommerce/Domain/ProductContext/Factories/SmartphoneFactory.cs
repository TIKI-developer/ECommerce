using ECommerce.Domain.ProductContext.Categories.Electronics;
using ECommerce.Domain.ProductContext.Dto;

namespace ECommerce.Domain.ProductContext.Factories;

public sealed class SmartphoneFactory : ProductFactory<CreateSmartphoneDto>
{
    protected override Product CreateProductCore(CreateSmartphoneDto dto)
    {
        return Smartphone.Create(
            name: dto.Name,
            price: dto.Price,
            quantity: dto.Quantity,
            weight: dto.Weight,
            warrantyMonths: dto.WarrantyMonths,
            powerConsumptionWatts: dto.PowerConsumptionWatts,
            storageGb: dto.StorageGb,
            screenSizeInches: dto.ScreenSizeInches,
            batteryCapacityMah: dto.BatteryCapacityMah);
    }
}
