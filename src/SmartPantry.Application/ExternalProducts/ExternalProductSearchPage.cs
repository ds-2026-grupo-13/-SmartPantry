using System;
using System.Collections.Generic;

namespace SmartPantry.ExternalProducts;

/// <summary>
/// Una página de resultados de la búsqueda por texto libre (RF-06).
/// Es el modelo interno que devuelve <see cref="IExternalProductCatalogClient"/>:
/// no conoce el JSON ni la paginación del proveedor.
/// </summary>
public class ExternalProductSearchPage
{
    public IReadOnlyList<ExternalProductDto> Items { get; }

    /// <summary>Cantidad total de resultados disponibles para el texto buscado.</summary>
    public int TotalCount { get; }

    /// <summary>Página devuelta (base 1).</summary>
    public int Page { get; }

    /// <summary>Tamaño de página solicitado.</summary>
    public int PageSize { get; }

    /// <summary>Cantidad total de páginas disponibles.</summary>
    public int PageCount { get; }

    public ExternalProductSearchPage(
        IReadOnlyList<ExternalProductDto> items,
        int totalCount,
        int page,
        int pageSize,
        int pageCount)
    {
        Items = items ?? Array.Empty<ExternalProductDto>();
        TotalCount = totalCount < 0 ? 0 : totalCount;
        Page = page < 1 ? 1 : page;
        PageSize = pageSize < 1 ? 1 : pageSize;
        PageCount = pageCount < 0 ? 0 : pageCount;
    }

    /// <summary>Página vacía, válida cuando ningún producto coincide con la búsqueda.</summary>
    public static ExternalProductSearchPage Empty(int page, int pageSize) =>
        new(Array.Empty<ExternalProductDto>(), 0, page, pageSize, 0);
}
