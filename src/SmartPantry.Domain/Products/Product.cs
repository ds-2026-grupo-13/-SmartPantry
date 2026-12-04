using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SmartPantry.Products;

public class Product : AggregateRoot<Guid>
{
    public string Name { get; private set; }
    public string Brand { get; private set; }
    public string Barcode { get; private set; }

    // Metadatos opcionales del producto (RF-08). Todos pueden quedar sin informar.
    public string? Categories { get; private set; }
    public string? IngredientsText { get; private set; }
    public List<string> Allergens { get; private set; } = new();
    public string? ImageUrl { get; private set; }
    public string? NutriScore { get; private set; }
    public int? NovaGroup { get; private set; }

    // Constructor vacío requerido internamente por Entity Framework Core
    private Product() { }

    // Constructor principal que se usa para crear un producto nuevo
    public Product(Guid id, string name, string brand, string barcode) : base(id)
    {
        SetName(name);
        SetBrand(brand);
        SetBarcode(barcode);
    }

    public void SetName(string name)
    {
        // Valida que no sea nulo ni espacios en blanco y que respete el largo máximo
        Check.NotNullOrWhiteSpace(name, nameof(name), maxLength: ProductConsts.MaxNameLength);
        Name = name.Trim();
    }

    public void SetBrand(string brand)
    {
        Check.NotNullOrWhiteSpace(brand, nameof(brand), maxLength: ProductConsts.MaxBrandLength);
        Brand = brand.Trim();
    }

    public void SetBarcode(string barcode)
    {
        Check.NotNullOrWhiteSpace(barcode, nameof(barcode), maxLength: ProductConsts.MaxBarcodeLength);
        Barcode = barcode.Trim();
    }

    public void SetCategories(string? categories)
    {
        Categories = NormalizeOptional(categories, ProductConsts.MaxCategoriesLength, nameof(categories));
    }

    public void SetIngredientsText(string? ingredientsText)
    {
        IngredientsText = NormalizeOptional(ingredientsText, ProductConsts.MaxIngredientsTextLength, nameof(ingredientsText));
    }

    public void SetImageUrl(string? imageUrl)
    {
        ImageUrl = NormalizeOptional(imageUrl, ProductConsts.MaxImageUrlLength, nameof(imageUrl));
    }

    public void SetAllergens(IEnumerable<string>? allergens)
    {
        var normalized = (allergens ?? Enumerable.Empty<string>())
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Select(a => a.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalized.Any(a => a.Length > ProductConsts.MaxAllergenLength || a.Contains(',')))
        {
            throw new ArgumentException(
                $"Cada alérgeno debe tener hasta {ProductConsts.MaxAllergenLength} caracteres y no puede contener comas.",
                nameof(allergens));
        }

        if (string.Join(',', normalized).Length > ProductConsts.MaxAllergensLength)
        {
            throw new ArgumentException("La lista de alérgenos es demasiado extensa.", nameof(allergens));
        }

        Allergens = normalized;
    }

    public void SetNutriScore(string? nutriScore)
    {
        if (string.IsNullOrWhiteSpace(nutriScore))
        {
            NutriScore = null;
            return;
        }

        var normalized = nutriScore.Trim().ToUpperInvariant();
        if (normalized.Length != 1 || normalized[0] < 'A' || normalized[0] > 'E')
        {
            throw new ArgumentException("El Nutri-Score debe ser una letra entre A y E.", nameof(nutriScore));
        }

        NutriScore = normalized;
    }

    public void SetNovaGroup(int? novaGroup)
    {
        if (novaGroup.HasValue
            && (novaGroup.Value < ProductConsts.MinNovaGroup || novaGroup.Value > ProductConsts.MaxNovaGroup))
        {
            throw new ArgumentOutOfRangeException(
                nameof(novaGroup),
                $"El grupo NOVA debe estar entre {ProductConsts.MinNovaGroup} y {ProductConsts.MaxNovaGroup}.");
        }

        NovaGroup = novaGroup;
    }

    /// <summary>
    /// Aplica de una sola vez los metadatos opcionales del producto.
    /// </summary>
    public void SetDetails(
        string? categories,
        string? ingredientsText,
        IEnumerable<string>? allergens,
        string? imageUrl,
        string? nutriScore,
        int? novaGroup)
    {
        SetCategories(categories);
        SetIngredientsText(ingredientsText);
        SetAllergens(allergens);
        SetImageUrl(imageUrl);
        SetNutriScore(nutriScore);
        SetNovaGroup(novaGroup);
    }

    private static string? NormalizeOptional(string? value, int maxLength, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"El valor no puede superar los {maxLength} caracteres.", paramName);
        }

        return normalized;
    }
}
