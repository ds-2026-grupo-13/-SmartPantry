using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace SmartPantry.Products;

public class ProductDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public string? Categories { get; set; }
    public string? IngredientsText { get; set; }
    public List<string> Allergens { get; set; } = new();
    public string? ImageUrl { get; set; }
    public string? NutriScore { get; set; }
    public int? NovaGroup { get; set; }
}
