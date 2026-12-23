using ECommerce.Domain.ProductContext.Categories.Clothes;
using ECommerce.Domain.ProductContext.Dto;

namespace ECommerce.Domain.ProductContext.Factories;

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
