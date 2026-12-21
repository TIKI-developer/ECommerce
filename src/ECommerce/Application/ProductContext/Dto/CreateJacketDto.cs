using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.ProductContext.Dto;

public readonly record struct CreateJacketDto : CreateClothingDto
{
    public bool IsWaterproof { get; init; }
    public int WarmthLevel { get; init; }
}
