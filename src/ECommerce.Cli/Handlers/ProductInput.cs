using ECommerce.Domain.ProductContext.Dto;
using ECommerce.Domain.ProductContext.Factories;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Cli.Handlers;

/// <summary>Преобразует ввод в фабрику и её DTO. Характеристики категории — по умолчанию.</summary>
internal static class ProductInput
{
    public static (IProductFactory Factory, CreateProductDto Dto)? Create(
        string kind, string name, Price price, Quantity quantity, Weight weight) =>
        kind.ToLowerInvariant() switch
        {
            "smartphone" => (new SmartphoneFactory(), new CreateSmartphoneDto
            {
                Name = name,
                Price = price,
                Quantity = quantity,
                Weight = weight,
                WarrantyMonths = 12,
                PowerConsumptionWatts = 25,
                StorageGb = 128,
                ScreenSizeInches = 6.5m,
                BatteryCapacityMah = 5000
            }),
            "laptop" => (new LaptopFactory(), new CreateLaptopDto
            {
                Name = name,
                Price = price,
                Quantity = quantity,
                Weight = weight,
                WarrantyMonths = 12,
                PowerConsumptionWatts = 25,
                RamGb = 16,
                StorageGb = 512,
                ScreenSizeInches = 15.6f
            }),
            "tshirt" => (new TShirtFactory(), new CreateTShirtDto
            {
                Name = name,
                Price = price,
                Quantity = quantity,
                Weight = weight,
                Size = "M",
                Material = "Cotton",
                Color = "Black",
                SleeveType = "Short"
            }),
            "jacket" => (new JacketFactory(), new CreateJacketDto
            {
                Name = name,
                Price = price,
                Quantity = quantity,
                Weight = weight,
                Size = "M",
                Material = "Cotton",
                Color = "Black",
                IsWaterproof = false,
                WarmthLevel = 3
            }),
            "milk" => (new MilkFactory(), new CreateMilkDto
            {
                Name = name,
                Price = price,
                Quantity = quantity,
                Weight = weight,
                ExpirationDate = null,
                RequiresRefrigeration = true,
                FatPercentage = 3.2m,
                IsLactoseFree = false
            }),
            "bread" => (new BreadFactory(), new CreateBreadDto
            {
                Name = name,
                Price = price,
                Quantity = quantity,
                Weight = weight,
                ExpirationDate = null,
                RequiresRefrigeration = false,
                ContainsGluten = true
            }),
            _ => null
        };
}
