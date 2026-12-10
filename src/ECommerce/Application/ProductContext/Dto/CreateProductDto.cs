using ECommerce.Shared.ValueObjects;

namespace ECommerce.Application.ProductContext.Dto
{
    public readonly record struct CreateProductDto
    {
        public string Name { get; init; }
        public Price Price { get; init; }
        public Quantity Quantity { get; init; }
        public Weight Weight { get; init; }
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
}
