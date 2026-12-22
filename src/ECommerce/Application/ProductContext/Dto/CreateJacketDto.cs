using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Application.ProductContext.Dto;

public record CreateJacketDto : CreateClothingDto
{
    public required bool IsWaterproof { get; init; }
    public required int WarmthLevel { get; init; }
}
