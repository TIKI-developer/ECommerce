using ECommerce.Application.ProductContext.Categories.Foods;
using ECommerce.Application.ProductContext.Dto;

namespace ECommerce.Application.ProductContext.Factories;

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
