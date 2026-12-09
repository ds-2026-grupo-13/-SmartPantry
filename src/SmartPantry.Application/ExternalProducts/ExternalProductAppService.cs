using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Services;

namespace SmartPantry.ExternalProducts;

/// <summary>
/// Coordina la consulta por código de barras (RF-05) y la búsqueda por texto libre (RF-06),
/// y traduce los resultados al contrato propio.
/// Solo conoce la interfaz <see cref="IExternalProductCatalogClient"/>: nada de HttpClient, rutas ni JSON del proveedor.
/// </summary>
[Authorize]
public class ExternalProductAppService : ApplicationService, IExternalProductAppService
{
    private readonly IExternalProductCatalogClient _catalogClient;

    public ExternalProductAppService(IExternalProductCatalogClient catalogClient)
    {
        _catalogClient = catalogClient;
    }

    public async Task<ExternalProductLookupResultDto> GetByBarcodeAsync(GetExternalProductInput input)
    {
        var barcode = input.Barcode.Trim();

        try
        {
            var product = await _catalogClient.GetByBarcodeAsync(barcode);

            if (product is null)
            {
                return new ExternalProductLookupResultDto
                {
                    Status = ExternalProductLookupStatus.NotFound,
                    Barcode = barcode
                };
            }

            // Los datos ausentes se mantienen en null o vacíos: no se inventa nombre, marca ni imagen (RF-09).
            return new ExternalProductLookupResultDto
            {
                Status = ExternalProductLookupStatus.Found,
                Barcode = string.IsNullOrWhiteSpace(product.Barcode) ? barcode : product.Barcode,
                Name = product.Name,
                Brand = product.Brand,
                Quantity = product.Quantity,
                ImageUrl = product.ImageUrl,
                Categories = product.Categories,
                IngredientsText = product.IngredientsText,
                Allergens = product.Allergens,
                NutriScore = product.NutriScore,
                NovaGroup = product.NovaGroup
            };
        }
        catch (ExternalCatalogRateLimitException)
        {
            return new ExternalProductLookupResultDto
            {
                Status = ExternalProductLookupStatus.RateLimited,
                Barcode = barcode
            };
        }
        catch (ExternalCatalogUnavailableException)
        {
            return new ExternalProductLookupResultDto
            {
                Status = ExternalProductLookupStatus.ProviderUnavailable,
                Barcode = barcode
            };
        }
    }

    public async Task<ExternalProductSearchResultDto> GetByTextAsync(GetExternalProductSearchInput input)
    {
        var text = input.Text.Trim();

        try
        {
            var page = await _catalogClient.SearchByTextAsync(text, input.Page, input.PageSize);

            // Que no haya coincidencias no es un error: es un resultado válido que la pantalla
            // debe comunicar como tal (RF-09), distinto de un fallo del proveedor.
            var status = page.TotalCount > 0
                ? ExternalProductLookupStatus.Found
                : ExternalProductLookupStatus.EmptyResults;

            return new ExternalProductSearchResultDto
            {
                Status = status,
                Text = text,
                Page = page.Page,
                PageSize = page.PageSize,
                PageCount = page.PageCount,
                TotalCount = page.TotalCount,
                Items = page.Items.Select(MapItem).ToList()
            };
        }
        catch (ExternalCatalogRateLimitException)
        {
            return new ExternalProductSearchResultDto
            {
                Status = ExternalProductLookupStatus.RateLimited,
                Text = text,
                Page = input.Page,
                PageSize = input.PageSize
            };
        }
        catch (ExternalCatalogUnavailableException)
        {
            return new ExternalProductSearchResultDto
            {
                Status = ExternalProductLookupStatus.ProviderUnavailable,
                Text = text,
                Page = input.Page,
                PageSize = input.PageSize
            };
        }
    }

    /// <summary>Traduce el modelo interno al contrato que consume la pantalla.</summary>
    private static ExternalProductSearchItemDto MapItem(ExternalProductDto product) => new()
    {
        Barcode = product.Barcode,
        Name = product.Name,
        Brand = product.Brand,
        ImageUrl = product.ImageUrl,
        Categories = product.Categories,
        IngredientsText = product.IngredientsText,
        Allergens = product.Allergens,
        NutriScore = product.NutriScore,
        NovaGroup = product.NovaGroup
    };
}
