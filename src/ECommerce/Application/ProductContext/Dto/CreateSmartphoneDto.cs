namespace ECommerce.Application.ProductContext.Dto;

public record CreateSmartphoneDto : CreateElectronicDto
{
    public int StorageGb { get; init; }
    public decimal ScreenSizeInches { get; init; }
    public int BatteryCapacityMah { get; init; }
}
