using System;

namespace SmartPantry.Metrics;

public class ExternalApiMetricLogDto
{
    public Guid Id { get; set; }

    public DateTime OccurredAtUtc { get; set; }

    public string Provider { get; set; } = string.Empty;

    public ExternalApiQueryType QueryType { get; set; }

    public long DurationMs { get; set; }

    public ExternalApiCallOutcome Outcome { get; set; }

    public int? HttpStatusCode { get; set; }

    public string? ErrorCategory { get; set; }
}
