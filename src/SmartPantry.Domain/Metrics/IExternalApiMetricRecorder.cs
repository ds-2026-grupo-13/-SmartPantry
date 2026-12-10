using System.Threading;
using System.Threading.Tasks;

namespace SmartPantry.Metrics;

/// <summary>
/// Registra métricas técnicas de llamadas a APIs externas sin exponer datos sensibles ni payloads completos (RN-05).
/// </summary>
public interface IExternalApiMetricRecorder
{
    Task RecordAsync(
        ExternalApiQueryType queryType,
        long durationMs,
        ExternalApiCallOutcome outcome,
        int? httpStatusCode = null,
        string? errorCategory = null,
        string provider = ExternalApiMetricLogConsts.DefaultProvider,
        CancellationToken cancellationToken = default);
}
