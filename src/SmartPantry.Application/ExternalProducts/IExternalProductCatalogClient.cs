using System.Threading.Tasks;

namespace SmartPantry.ExternalProducts;

/// <summary>
/// Necesidad de consultar un catálogo externo de productos, independiente de HttpClient y de Open Food Facts.
/// Devuelve null cuando el producto no existe.
/// Lanza <see cref="ExternalCatalogRateLimitException"/> o <see cref="ExternalCatalogUnavailableException"/>
/// cuando el proveedor limita las consultas o no está disponible.
/// </summary>
public interface IExternalProductCatalogClient
{
    /// <summary>Busca un producto por su código de barras (RF-05). Devuelve null si no existe.</summary>
    Task<ExternalProductDto?> GetByBarcodeAsync(string barcode);

    /// <summary>
    /// Busca productos por texto libre con paginación (RF-06).
    /// Devuelve una página vacía, y no una excepción, cuando ningún producto coincide.
    /// Lanza <see cref="ExternalCatalogRateLimitException"/> o <see cref="ExternalCatalogUnavailableException"/>
    /// cuando el proveedor limita las consultas o no está disponible.
    /// </summary>
    Task<ExternalProductSearchPage> SearchByTextAsync(string text, int page, int pageSize);
}
