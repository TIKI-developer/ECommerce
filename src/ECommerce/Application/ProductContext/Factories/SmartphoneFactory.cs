using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

public sealed class SmartphoneFactory : ProductFactory
{
    protected override Product CreateProductCore(CreateSmartphoneDto dto)
    {
        return Smartphone.Create(
            name: dto.Name,
            price: dto.Price,
            quantity: dto.Quantity,
            weight: dto.Weight,
            warrantyMonths: dto.WarrantyMonths ?? 12,
            powerConsumptionWatts: dto.PowerConsumptionWatts ?? 25,
            storageGb: dto.StorageGb ?? 128,
            screenSizeInches: dto.ScreenSizeInches ?? 6.5m,
            batteryCapacityMah: dto.BatteryCapacityMah ?? 5000);
    }
}
