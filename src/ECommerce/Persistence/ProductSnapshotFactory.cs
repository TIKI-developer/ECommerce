using ECommerce.Domain.ProductContext;
using ECommerce.Domain.ProductContext.Categories.Clothes;
using ECommerce.Domain.ProductContext.Categories.Electronics;
using ECommerce.Domain.ProductContext.Categories.Foods;
using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Persistence;

internal static class ProductSnapshotFactory
{
    public static ProductData Capture(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        var data = new ProductData
        {
            Id = product.Id.Value,
            Name = product.Name,
            Category = GetCategory(product),
            Price = product.Price.Value,
            Currency = product.Price.Currency,
            Quantity = product.Quantity.Value,
            WeightKilograms = product.Weight.Kilograms
        };

        return product switch
        {
            Smartphone phone => data with
            {
                Kind = nameof(Smartphone),
                WarrantyMonths = phone.WarrantyMonths,
                PowerConsumptionWatts = phone.PowerConsumptionWatts,
                StorageGb = phone.StorageGb,
                ScreenSizeInches = phone.ScreenSizeInches,
                BatteryCapacityMah = phone.BatteryCapacityMah
            },
            Laptop laptop => data with
            {
                Kind = nameof(Laptop),
                WarrantyMonths = laptop.WarrantyMonths,
                PowerConsumptionWatts = laptop.PowerConsumptionWatts,
                RamGb = laptop.RamGb,
                StorageGb = laptop.StorageGb,
                ScreenSizeInches = (decimal)laptop.ScreenSizeInches
            },
            TShirt shirt => data with
            {
                Kind = nameof(TShirt),
                Size = shirt.Size,
                Material = shirt.Material,
                Color = shirt.Color,
                SleeveType = shirt.SleeveType
            },
            Jacket jacket => data with
            {
                Kind = nameof(Jacket),
                Size = jacket.Size,
                Material = jacket.Material,
                Color = jacket.Color,
                IsWaterproof = jacket.IsWaterproof,
                WarmthLevel = jacket.WarmthLevel
            },
            Milk milk => data with
            {
                Kind = nameof(Milk),
                ExpirationDate = milk.ExpirationDate,
                FatPercentage = milk.FatPercentage,
                IsLactoseFree = milk.IsLactoseFree
            },
            Bread bread => data with
            {
                Kind = nameof(Bread),
                ExpirationDate = bread.ExpirationDate,
                ContainsGluten = bread.ContainsGluten
            },
            _ => throw new ArgumentException(
                $"Неподдерживаемый тип товара: {product.GetType().Name}.", nameof(product))
        };
    }

    public static Product Restore(ProductData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.Category);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(data.Id);

        if (!Enum.IsDefined(data.Currency) || data.Quantity < 0 || data.WeightKilograms < 0)
        {
            throw new ArgumentException("Товар содержит некорректную цену, количество, валюту или вес.", nameof(data));
        }

        var id = new ProductId(data.Id);
        var price = Price.Create(data.Price, data.Currency);
        var quantity = Quantity.Create(data.Quantity);
        var weight = Weight.FromKilograms(data.WeightKilograms);

        Product product = data.Kind switch
        {
            nameof(Smartphone) => new Smartphone(
                data.Name, price, quantity, weight,
                Required(data.WarrantyMonths, nameof(data.WarrantyMonths)),
                Required(data.PowerConsumptionWatts, nameof(data.PowerConsumptionWatts)),
                Required(data.StorageGb, nameof(data.StorageGb)),
                Required(data.ScreenSizeInches, nameof(data.ScreenSizeInches)),
                Required(data.BatteryCapacityMah, nameof(data.BatteryCapacityMah)), id),
            nameof(Laptop) => new Laptop(
                data.Name, price, quantity, weight,
                Required(data.WarrantyMonths, nameof(data.WarrantyMonths)),
                Required(data.PowerConsumptionWatts, nameof(data.PowerConsumptionWatts)),
                Required(data.RamGb, nameof(data.RamGb)),
                Required(data.StorageGb, nameof(data.StorageGb)),
                (float)Required(data.ScreenSizeInches, nameof(data.ScreenSizeInches)), id),
            nameof(TShirt) => new TShirt(
                data.Name, price, quantity, weight,
                Required(data.Size, nameof(data.Size)),
                Required(data.Material, nameof(data.Material)),
                Required(data.Color, nameof(data.Color)),
                Required(data.SleeveType, nameof(data.SleeveType)), id),
            nameof(Jacket) => new Jacket(
                data.Name, price, quantity, weight,
                Required(data.Size, nameof(data.Size)),
                Required(data.Material, nameof(data.Material)),
                Required(data.Color, nameof(data.Color)),
                Required(data.IsWaterproof, nameof(data.IsWaterproof)),
                Required(data.WarmthLevel, nameof(data.WarmthLevel)), id),
            nameof(Milk) => new Milk(
                data.Name, price, quantity, weight, data.ExpirationDate,
                Required(data.FatPercentage, nameof(data.FatPercentage)),
                Required(data.IsLactoseFree, nameof(data.IsLactoseFree)), id),
            nameof(Bread) => new Bread(
                data.Name, price, quantity, weight, data.ExpirationDate,
                Required(data.ContainsGluten, nameof(data.ContainsGluten)), id),
            _ => throw new ArgumentException($"Неизвестный тип товара '{data.Kind}'.", nameof(data))
        };

        if (!string.Equals(GetCategory(product), data.Category, StringComparison.Ordinal))
        {
            throw new ArgumentException("Категория товара не соответствует его типу.", nameof(data));
        }

        return product;
    }

    private static string GetCategory(Product product) => product switch
    {
        Smartphone or Laptop => "Electronics",
        TShirt or Jacket => "Clothes",
        Milk or Bread => "Foods",
        _ => throw new ArgumentException($"Неизвестная категория товара: {product.GetType().Name}.", nameof(product))
    };

    private static T Required<T>(T? value, string name) where T : struct =>
        value ?? throw new ArgumentException($"В данных товара отсутствует поле {name}.");

    private static string Required(string? value, string name) =>
        !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new ArgumentException($"В данных товара отсутствует поле {name}.");
}
