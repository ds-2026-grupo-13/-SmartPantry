using System.ComponentModel.DataAnnotations;

namespace SmartPantry.ExternalProducts;

/// <summary>
/// DTO de entrada para buscar productos en el catálogo externo por texto libre (RF-06).
/// ABP valida automáticamente las DataAnnotations antes de ejecutar el servicio
/// y responde HTTP 400 si la entrada no cumple.
/// </summary>
public class GetExternalProductSearchInput
{
    /// <summary>Texto libre a buscar: nombre, marca o categoría del producto.</summary>
    [Required(ErrorMessage = "El texto de búsqueda es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El texto de búsqueda debe tener entre 2 y 100 caracteres.")]
    public string Text { get; set; } = string.Empty;

    /// <summary>Página a devolver (base 1).</summary>
    [Range(1, 10000, ErrorMessage = "La página debe ser un número positivo.")]
    public int Page { get; set; } = 1;

    /// <summary>Cantidad de resultados por página.</summary>
    [Range(1, 50, ErrorMessage = "El tamaño de página debe estar entre 1 y 50.")]
    public int PageSize { get; set; } = 10;
}
