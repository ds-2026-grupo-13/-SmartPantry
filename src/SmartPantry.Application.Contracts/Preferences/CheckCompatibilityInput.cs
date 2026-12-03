using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SmartPantry.Preferences;

/// <summary>Datos del producto a contrastar contra las preferencias del usuario actual (RF-12).</summary>
public class CheckCompatibilityInput
{
    /// <summary>Texto de ingredientes tal como lo informa el producto. Puede faltar.</summary>
    [StringLength(10000)]
    public string? Ingredients { get; set; }

    /// <summary>Alérgenos informados (ej.: "en:milk"). Puede faltar.</summary>
    [MaxLength(100)]
    public List<string>? Allergens { get; set; }
}