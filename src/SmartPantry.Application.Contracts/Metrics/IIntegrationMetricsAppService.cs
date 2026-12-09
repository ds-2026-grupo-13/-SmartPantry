using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.Metrics;

public interface IIntegrationMetricsAppService : IApplicationService
{
    Task<IntegrationMetricsSummaryDto> GetSummaryAsync(GetIntegrationMetricsInput input);
}
