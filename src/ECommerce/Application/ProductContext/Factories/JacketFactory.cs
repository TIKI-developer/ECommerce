using ECommerce.Application.ProductContext.Categories.Clothes;
using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

public sealed class JacketFactory : ProductFactory<CreateJacketDto>
{
    protected override Product CreateProductCore(CreateJacketDto dto)
    {
        return Jacket.Create(
            name: dto.Name,
            price: dto.Price,
            quantity: dto.Quantity,
            weight: dto.Weight,
            size: dto.Size,
            material: dto.Material,
            color: dto.Color,
            isWaterproof: dto.IsWaterproof,
            warmthLevel: dto.WarmthLevel);
    }
}
