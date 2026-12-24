using ECommerce.Domain.Shared.ValueObjects;

namespace ECommerce.Persistence;

/// <summary>Снимок товара с сохранением его конкретного доменного типа.</summary>
public sealed record ProductData
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Kind { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public Currency Currency { get; init; }
    public int Quantity { get; init; }
    public decimal WeightKilograms { get; init; }

    public int? WarrantyMonths { get; init; }
    public int? PowerConsumptionWatts { get; init; }
    public int? StorageGb { get; init; }
    public decimal? ScreenSizeInches { get; init; }
    public int? BatteryCapacityMah { get; init; }
    public int? RamGb { get; init; }

    public DateOnly? ExpirationDate { get; init; }
    public bool? ContainsGluten { get; init; }
    public decimal? FatPercentage { get; init; }
    public bool? IsLactoseFree { get; init; }

    public string? Size { get; init; }
    public string? Material { get; init; }
    public string? Color { get; init; }
    public string? SleeveType { get; init; }
    public bool? IsWaterproof { get; init; }
    public int? WarmthLevel { get; init; }
}
