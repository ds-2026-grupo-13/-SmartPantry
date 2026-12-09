using System.Collections.Generic;

namespace SmartPantry.ExternalProducts;

/// <summary>
/// Un resultado de la búsqueda por texto libre (RF-06).
/// Refleja lo que el catálogo externo informó para este producto: todo salvo el código
/// es opcional y puede quedar en null o en lista vacía, sin inventar valores (RF-09).
/// </summary>
public class ExternalProductSearchItemDto
{
    /// <summary>Código de barras. Es el identificador único del producto.</summary>
    public string Barcode { get; set; } = string.Empty;

    public string? Name { get; set; }
    public string? Brand { get; set; }
    public string? ImageUrl { get; set; }

    // RF-07. La búsqueda por texto no informa la cantidad, por eso este DTO no la expone:
    // el detalle completo se obtiene por código de barras (RF-05).
    public IReadOnlyList<string> Categories { get; set; } = new List<string>();
    public string? IngredientsText { get; set; }
    public IReadOnlyList<string> Allergens { get; set; } = new List<string>();

    /// <summary>Letra del Nutri-Score entre A y E, o null si el proveedor no lo informa.</summary>
    public string? NutriScore { get; set; }

    /// <summary>Grupo NOVA entre 1 y 4, o null si el proveedor no lo informa.</summary>
    public int? NovaGroup { get; set; }
}
