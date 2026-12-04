using System.Collections.Generic;

namespace SmartPantry.Metrics;

public class IntegrationMetricsSummaryDto
{
    public long TotalCalls { get; set; }

    public long SuccessCount { get; set; }

    public long NotFoundCount { get; set; }

    public long ErrorCount { get; set; }

    public double ErrorRatePercent { get; set; }

    public double AverageDurationMs { get; set; }

    public long BarcodeCallsCount { get; set; }

    public long TextSearchCallsCount { get; set; }

    public List<ExternalApiMetricLogDto> RecentEvents { get; set; } = new();
}
