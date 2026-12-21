using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.ProductContext.Dto;

public record CreateMilkDto : CreateFoodDto
{
    public decimal FatPercentage { get; init; }
    public bool IsLactoseFree { get; init; }
}
