using System.Collections.Generic;

namespace SmartPantry.ExternalProducts;

/// <summary>
/// Resultado de la consulta del endpoint propio de SmartPantry.
/// No reproduce el JSON de Open Food Facts: si el proveedor cambia, este contrato no se ve afectado.
/// </summary>
public class ExternalProductLookupResultDto
{
    /// <summary>Indica qué ocurrió con la consulta.</summary>
    public ExternalProductLookupStatus Status { get; set; }

    /// <summary>Código de barras consultado.</summary>
    public string Barcode { get; set; } = string.Empty;

    // Los siguientes datos solo se completan cuando Status == Found.
    // Son opcionales: si el proveedor no los informa quedan en null (no se inventan valores).
    public string? Name { get; set; }
    public string? Brand { get; set; }
    public string? Quantity { get; set; }
    public string? ImageUrl { get; set; }

    // ---- RF-07: ficha de detalle ----
    // Igual que en los campos anteriores: si el proveedor no los informa quedan vacíos o en null.

    /// <summary>Categorías del producto, sin el prefijo de idioma de la taxonomía.</summary>
    public IReadOnlyList<string> Categories { get; set; } = new List<string>();

    /// <summary>Lista de ingredientes tal como la informó el proveedor.</summary>
    public string? IngredientsText { get; set; }

    /// <summary>Alérgenos detectados, sin el prefijo de idioma de la taxonomía.</summary>
    public IReadOnlyList<string> Allergens { get; set; } = new List<string>();

    /// <summary>Letra del Nutri-Score entre A y E, o null si el proveedor no lo informa.</summary>
    public string? NutriScore { get; set; }

    /// <summary>Grupo NOVA entre 1 y 4, o null si el proveedor no lo informa.</summary>
    public int? NovaGroup { get; set; }
}
