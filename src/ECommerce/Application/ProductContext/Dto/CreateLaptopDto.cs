namespace ECommerce.Application.ProductContext.Dto;

public record CreateLaptopDto : CreateElectronicDto
{
    public required int RamGb { get; init; }
    public required int StorageGb { get; init; }
    public required float ScreenSizeInches { get; init; }
}
