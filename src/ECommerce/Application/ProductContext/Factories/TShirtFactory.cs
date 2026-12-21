using ECommerce.Application.ProductContext.Categories.Clothes;
using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

public sealed class TShirtFactory : ProductFactory
{
    protected override Product CreateProductCore(CreateTShirtDto dto)
    {
        return TShirt.Create(
            name: dto.Name,
            price: dto.Price,
            quantity: dto.Quantity,
            weight: dto.Weight,
            size: dto.Size ?? "M",
            material: dto.Material ?? "Cotton",
            color: dto.Color ?? "White",
            sleeveType: dto.SleeveType ?? "Short");
    }
}