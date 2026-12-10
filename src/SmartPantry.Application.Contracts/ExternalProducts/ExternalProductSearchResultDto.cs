using System.Collections.Generic;

namespace SmartPantry.ExternalProducts;

/// <summary>
/// Resultado de una búsqueda por texto libre en el catálogo externo (RF-06).
/// No reproduce el JSON del proveedor: si Search-a-licious cambia, este contrato no se ve afectado.
/// </summary>
public class ExternalProductSearchResultDto
{
    /// <summary>Indica qué ocurrió con la búsqueda.</summary>
    public ExternalProductLookupStatus Status { get; set; }

    /// <summary>Texto que se buscó, tal como se envió al proveedor.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Página devuelta (base 1).</summary>
    public int Page { get; set; }

    /// <summary>Tamaño de página solicitado.</summary>
    public int PageSize { get; set; }

    /// <summary>Cantidad total de páginas disponibles.</summary>
    public int PageCount { get; set; }

    /// <summary>Cantidad total de resultados encontrados.</summary>
    public int TotalCount { get; set; }

    // Los siguientes datos solo se completan cuando Status == Found.
    // Status == EmptyResults también es un resultado válido: no es un error.
    public IReadOnlyList<ExternalProductSearchItemDto> Items { get; set; } = new List<ExternalProductSearchItemDto>();
}
