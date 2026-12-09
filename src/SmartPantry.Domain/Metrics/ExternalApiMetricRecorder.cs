using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace SmartPantry.Metrics;

/// <summary>
/// Persiste cada métrica en una unidad de trabajo independiente para no interferir con la operación principal.
/// </summary>
public class ExternalApiMetricRecorder : IExternalApiMetricRecorder, ITransientDependency
{
    private readonly IRepository<ExternalApiMetricLog, Guid> _metricRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ILogger<ExternalApiMetricRecorder> _logger;

    public ExternalApiMetricRecorder(
        IRepository<ExternalApiMetricLog, Guid> metricRepository,
        IUnitOfWorkManager unitOfWorkManager,
        IGuidGenerator guidGenerator,
        ILogger<ExternalApiMetricRecorder> logger)
    {
        _metricRepository = metricRepository;
        _unitOfWorkManager = unitOfWorkManager;
        _guidGenerator = guidGenerator;
        _logger = logger;
    }

    public async Task RecordAsync(
        ExternalApiQueryType queryType,
        long durationMs,
        ExternalApiCallOutcome outcome,
        int? httpStatusCode = null,
        string? errorCategory = null,
        string provider = ExternalApiMetricLogConsts.DefaultProvider,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);

            var log = new ExternalApiMetricLog(
                _guidGenerator.Create(),
                DateTime.UtcNow,
                queryType,
                durationMs < 0 ? 0 : durationMs,
                outcome,
                httpStatusCode,
                errorCategory,
                provider);

            await _metricRepository.InsertAsync(log, autoSave: true, cancellationToken: cancellationToken);
            await uow.CompleteAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // El fallo de observabilidad nunca debe romper la consulta principal al catálogo.
            _logger.LogWarning(
                ex,
                "No se pudo persistir la métrica de integración externa ({Provider}, {QueryType}, {Outcome}).",
                provider,
                queryType,
                outcome);
        }
    }
}
