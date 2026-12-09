using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SmartPantry.Metrics;

/// <summary>
/// Registro de métricas de cada invocación a una API externa (HU-05 / RN-05).
/// No almacena credenciales, tokens ni el cuerpo completo de la respuesta externa.
/// </summary>
public class ExternalApiMetricLog : Entity<Guid>
{
    public DateTime OccurredAtUtc { get; private set; }

    public string Provider { get; private set; } = ExternalApiMetricLogConsts.DefaultProvider;

    public ExternalApiQueryType QueryType { get; private set; }

    public long DurationMs { get; private set; }

    public ExternalApiCallOutcome Outcome { get; private set; }

    public int? HttpStatusCode { get; private set; }

    public string? ErrorCategory { get; private set; }

    protected ExternalApiMetricLog()
    {
    }

    public ExternalApiMetricLog(
        Guid id,
        DateTime occurredAtUtc,
        ExternalApiQueryType queryType,
        long durationMs,
        ExternalApiCallOutcome outcome,
        int? httpStatusCode = null,
        string? errorCategory = null,
        string provider = ExternalApiMetricLogConsts.DefaultProvider)
        : base(id)
    {
        OccurredAtUtc = occurredAtUtc.Kind == DateTimeKind.Utc
            ? occurredAtUtc
            : DateTime.SpecifyKind(occurredAtUtc.ToUniversalTime(), DateTimeKind.Utc);

        Provider = Check.NotNullOrWhiteSpace(
            provider,
            nameof(provider),
            ExternalApiMetricLogConsts.MaxProviderLength).Trim();

        if (durationMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationMs), "DurationMs cannot be negative.");
        }

        QueryType = queryType;
        DurationMs = durationMs;
        Outcome = outcome;
        HttpStatusCode = httpStatusCode;
        ErrorCategory = NormalizeErrorCategory(errorCategory);
    }

    private static string? NormalizeErrorCategory(string? errorCategory)
    {
        if (string.IsNullOrWhiteSpace(errorCategory))
        {
            return null;
        }

        var trimmed = errorCategory.Trim();
        return trimmed.Length > ExternalApiMetricLogConsts.MaxErrorCategoryLength
            ? trimmed[..ExternalApiMetricLogConsts.MaxErrorCategoryLength]
            : trimmed;
    }
}
