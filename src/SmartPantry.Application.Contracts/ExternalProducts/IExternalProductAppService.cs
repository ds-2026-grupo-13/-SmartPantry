using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.ExternalProducts;

/// <summary>
/// Contrato del servicio de aplicación que consulta productos en un catálogo externo.
/// ABP lo expone como:
///   GET /api/app/external-product/by-barcode?Barcode=...                      (RF-05)
///   GET /api/app/external-product/by-text?Text=...&amp;Page=1&amp;PageSize=10   (RF-06)
/// </summary>
public interface IExternalProductAppService : IApplicationService
{
    Task<ExternalProductLookupResultDto> GetByBarcodeAsync(GetExternalProductInput input);

    Task<ExternalProductSearchResultDto> GetByTextAsync(GetExternalProductSearchInput input);
}
