using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SmartPantry.Permissions;
using Volo.Abp.Domain.Repositories;

namespace SmartPantry.Metrics;

/// <summary>
/// Expone métricas consolidadas y eventos recientes de llamadas a Open Food Facts
/// exclusivamente para administradores (HU-05 / RN-05).
/// </summary>
[Authorize(SmartPantryPermissions.Metrics)]
public class IntegrationMetricsAppService : SmartPantryAppService, IIntegrationMetricsAppService
{
    private readonly IRepository<ExternalApiMetricLog, Guid> _metricRepository;

    public IntegrationMetricsAppService(IRepository<ExternalApiMetricLog, Guid> metricRepository)
    {
        _metricRepository = metricRepository;
    }

    public async Task<IntegrationMetricsSummaryDto> GetSummaryAsync(GetIntegrationMetricsInput input)
    {
        input ??= new GetIntegrationMetricsInput();

        var allLogs = await _metricRepository.GetListAsync();

        var filtered = allLogs.AsEnumerable();

        if (input.FromUtc.HasValue)
        {
            var fromUtc = NormalizeUtc(input.FromUtc.Value);
            filtered = filtered.Where(x => x.OccurredAtUtc >= fromUtc);
        }

        if (input.ToUtc.HasValue)
        {
            var toUtc = NormalizeUtc(input.ToUtc.Value);
            filtered = filtered.Where(x => x.OccurredAtUtc <= toUtc);
        }

        if (input.QueryType.HasValue)
        {
            filtered = filtered.Where(x => x.QueryType == input.QueryType.Value);
        }

        if (input.Outcome.HasValue)
        {
            filtered = filtered.Where(x => x.Outcome == input.Outcome.Value);
        }

        var logs = filtered.ToList();

        var totalCalls = logs.LongCount();
        var successCount = logs.LongCount(x => x.Outcome == ExternalApiCallOutcome.Success);
        var notFoundCount = logs.LongCount(x => x.Outcome == ExternalApiCallOutcome.NotFound);
        var errorCount = logs.LongCount(x => x.Outcome == ExternalApiCallOutcome.Error);
        var barcodeCount = logs.LongCount(x => x.QueryType == ExternalApiQueryType.Barcode);
        var textSearchCount = logs.LongCount(x => x.QueryType == ExternalApiQueryType.TextSearch);

        var averageDurationMs = totalCalls > 0
            ? Math.Round(logs.Average(x => x.DurationMs), 2)
            : 0d;

        var errorRatePercent = totalCalls > 0
            ? Math.Round((double)errorCount / totalCalls * 100d, 2)
            : 0d;

        var recentLimit = Math.Clamp(input.RecentLimit, 1, 100);
        var recentEvents = logs
            .OrderByDescending(x => x.OccurredAtUtc)
            .Take(recentLimit)
            .Select(x => new ExternalApiMetricLogDto
            {
                Id = x.Id,
                OccurredAtUtc = x.OccurredAtUtc,
                Provider = x.Provider,
                QueryType = x.QueryType,
                DurationMs = x.DurationMs,
                Outcome = x.Outcome,
                HttpStatusCode = x.HttpStatusCode,
                ErrorCategory = x.ErrorCategory
            })
            .ToList();

        return new IntegrationMetricsSummaryDto
        {
            TotalCalls = totalCalls,
            SuccessCount = successCount,
            NotFoundCount = notFoundCount,
            ErrorCount = errorCount,
            ErrorRatePercent = errorRatePercent,
            AverageDurationMs = averageDurationMs,
            BarcodeCallsCount = barcodeCount,
            TextSearchCallsCount = textSearchCount,
            RecentEvents = recentEvents
        };
    }

    private static DateTime NormalizeUtc(DateTime value)
    {
        return value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value.ToUniversalTime(), DateTimeKind.Utc);
    }
}
