using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.ProductContext.Dto;

public record CreateJacketDto : CreateClothingDto
{
    public bool IsWaterproof { get; init; }
    public int WarmthLevel { get; init; }
}
