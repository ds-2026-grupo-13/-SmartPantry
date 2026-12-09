using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace SmartPantry.Products;

public class CreateProductDto : IValidatableObject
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
        return ValidateProductFields(Name, Brand, Barcode, Allergens);
    }

    internal static IEnumerable<ValidationResult> ValidateProductFields(
        string? name,
        string? brand,
        string? barcode,
        List<string>? allergens)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            yield return new ValidationResult(
                "El nombre del producto es obligatorio.",
                new[] { nameof(Name) });
        }

        if (string.IsNullOrWhiteSpace(brand))
        {
            yield return new ValidationResult(
                "La marca del producto es obligatoria.",
                new[] { nameof(Brand) });
        }

        if (string.IsNullOrWhiteSpace(barcode))
        {
            yield return new ValidationResult(
                "El código de barras del producto es obligatorio.",
                new[] { nameof(Barcode) });
        }

        if (allergens is null || allergens.Count == 0)
        {
            yield break;
        }

        var normalized = allergens
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Select(a => a.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalized.Any(a => a.Length > ProductConsts.MaxAllergenLength || a.Contains(',')))
        {
            yield return new ValidationResult(
                $"Cada alérgeno debe tener hasta {ProductConsts.MaxAllergenLength} caracteres y no puede contener comas.",
                new[] { nameof(Allergens) });
        }

        if (string.Join(',', normalized).Length > ProductConsts.MaxAllergensLength)
        {
            yield return new ValidationResult(
                "La lista de alérgenos supera la longitud máxima permitida.",
                new[] { nameof(Allergens) });
        }
    }
}
