using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SmartPantry.Alerts;

public interface IExpirationAlertAppService : IApplicationService
{
    /// <summary>Alertas de vencimiento activas de la despensa del usuario actual, de la más urgente a la menos.</summary>
    Task<ListResultDto<ExpirationAlertDto>> GetListAsync();
}