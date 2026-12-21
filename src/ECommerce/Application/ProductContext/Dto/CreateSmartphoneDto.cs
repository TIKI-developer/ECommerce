namespace ECommerce.Application.ProductContext.Dto;

public record CreateSmartphoneDto : CreateElectronicDto
{
    public required int StorageGb { get; init; }
    public required decimal ScreenSizeInches { get; init; }
    public required int BatteryCapacityMah { get; init; }
}
