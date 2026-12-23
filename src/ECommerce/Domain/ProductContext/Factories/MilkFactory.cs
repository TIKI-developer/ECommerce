using ECommerce.Domain.ProductContext.Categories.Foods;
using ECommerce.Domain.ProductContext.Dto;

namespace ECommerce.Domain.ProductContext.Factories;

public sealed class MilkFactory : ProductFactory<CreateMilkDto>
{
    protected override Product CreateProductCore(CreateMilkDto dto)
    {
        return Milk.Create(
            name: dto.Name,
            price: dto.Price,
            quantity: dto.Quantity,
            weight: dto.Weight,
            expirationDate: dto.ExpirationDate,
            fatPercentage: dto.FatPercentage,
            isLactoseFree: dto.IsLactoseFree);
    }
}
