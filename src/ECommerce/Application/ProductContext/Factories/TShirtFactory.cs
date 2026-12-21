using ECommerce.Application.ProductContext.Categories.Clothes;
using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

public sealed class TShirtFactory : ProductFactory<CreateTShirtDto>
{
    protected override Product CreateProductCore(CreateTShirtDto dto)
    {
        return TShirt.Create(
            name: dto.Name,
            price: dto.Price,
            quantity: dto.Quantity,
            weight: dto.Weight,
            size: dto.Size,
            material: dto.Material,
            color: dto.Color,
            sleeveType: dto.SleeveType);
    }
}
