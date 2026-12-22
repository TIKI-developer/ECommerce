using ECommerce.Application.ProductContext.Categories.Electronics;
using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

public sealed class LaptopFactory : ProductFactory<CreateLaptopDto>
{
    protected override Product CreateProductCore(CreateLaptopDto dto)
    {
        return Laptop.Create(
            name: dto.Name,
            price: dto.Price,
            quantity: dto.Quantity,
            weight: dto.Weight,
            warrantyMonths: dto.WarrantyMonths,
            powerConsumptionWatts: dto.PowerConsumptionWatts,
            ramGb: dto.RamGb,
            storageGb: dto.StorageGb,
            screenSizeInches: dto.ScreenSizeInches);
    }
}
