using ECommerce.Application.ProductContext.Categories.Clothes;
using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

public sealed class JacketFactory : ProductFactory
{
    protected override Product CreateProductCore(CreateJacketDto dto)
    {
        return Jacket.Create(
            name: dto.Name,
            price: dto.Price,
            quantity: dto.Quantity,
            weight: dto.Weight,
            size: dto.Size ?? "M",
            material: dto.Material ?? "Polyester",
            color: dto.Color ?? "Black",
            isWaterproof: dto.IsWaterproof ?? false,
            warmthLevel: dto.WarmthLevel ?? 3);
    }
}