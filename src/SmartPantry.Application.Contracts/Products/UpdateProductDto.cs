using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SmartPantry.Products;

public class UpdateProductDto : IValidatableObject
{
    [Required]
    [StringLength(ProductConsts.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(ProductConsts.MaxBrandLength)]
    public string Brand { get; set; } = string.Empty;

    [Required]
    [StringLength(ProductConsts.MaxBarcodeLength)]
    public string Barcode { get; set; } = string.Empty;

    [StringLength(ProductConsts.MaxCategoriesLength)]
    public string? Categories { get; set; }

    [StringLength(ProductConsts.MaxIngredientsTextLength)]
    public string? IngredientsText { get; set; }

    public List<string>? Allergens { get; set; }

    [StringLength(ProductConsts.MaxImageUrlLength)]
    public string? ImageUrl { get; set; }

    [RegularExpression("^[A-Ea-e]$", ErrorMessage = "El Nutri-Score debe ser una letra entre A y E.")]
    public string? NutriScore { get; set; }

    [Range(ProductConsts.MinNovaGroup, ProductConsts.MaxNovaGroup)]
    public int? NovaGroup { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        return CreateProductDto.ValidateProductFields(Name, Brand, Barcode, Allergens);
    }
}
