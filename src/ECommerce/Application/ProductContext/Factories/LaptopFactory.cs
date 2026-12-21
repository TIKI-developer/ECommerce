using ECommerce.Application.ProductContext.Categories.Electronics;
using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

public sealed class LaptopFactory : ProductFactory
{
    protected override Product CreateProductCore(CreateLaptopDto dto)
    {
        return Laptop.Create(
            name: dto.Name,
            price: dto.Price,
            quantity: dto.Quantity,
            weight: dto.Weight,
            warrantyMonths: dto.WarrantyMonths ?? 24,
            powerConsumptionWatts: dto.PowerConsumptionWatts ?? 65,
            ramGb: dto.RamGb ?? 16,
            storageGb: dto.StorageGb ?? 512,
            screenSizeInches: dto.ScreenSizeInches ?? 15.6m);
    }
}
