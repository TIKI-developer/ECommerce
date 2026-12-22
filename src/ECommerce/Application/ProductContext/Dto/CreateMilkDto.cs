using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.ProductContext.Dto;

public record CreateMilkDto : CreateFoodDto
{
    public required decimal FatPercentage { get; init; }
    public required bool IsLactoseFree { get; init; }
}
