using System;
using System.ComponentModel.DataAnnotations;

namespace SmartPantry.Metrics;

public class GetIntegrationMetricsInput
{
    public DateTime? FromUtc { get; set; }

    public DateTime? ToUtc { get; set; }

    public ExternalApiQueryType? QueryType { get; set; }

    public ExternalApiCallOutcome? Outcome { get; set; }

    [Range(1, 100)]
    public int RecentLimit { get; set; } = 20;
}
