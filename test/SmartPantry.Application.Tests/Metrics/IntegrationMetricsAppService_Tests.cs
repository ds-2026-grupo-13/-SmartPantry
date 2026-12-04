using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace SmartPantry.Metrics;

public class IntegrationMetricsAppService_Tests : SmartPantryApplicationTestBase<SmartPantryApplicationTestModule>
{
    private readonly IIntegrationMetricsAppService _metricsAppService;
    private readonly IRepository<ExternalApiMetricLog, Guid> _metricRepository;

    public IntegrationMetricsAppService_Tests()
    {
        _metricsAppService = GetRequiredService<IIntegrationMetricsAppService>();
        _metricRepository = GetRequiredService<IRepository<ExternalApiMetricLog, Guid>>();
    }

    [Fact]
    public async Task Should_Aggregate_Summary_Totals_Latency_ErrorRate_And_Breakdown()
    {
        var baseTime = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var insertedIds = new[]
        {
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid()
        };

        await _metricRepository.InsertAsync(new ExternalApiMetricLog(
            insertedIds[0], baseTime.AddMinutes(1), ExternalApiQueryType.Barcode, 100, ExternalApiCallOutcome.Success, 200));
        await _metricRepository.InsertAsync(new ExternalApiMetricLog(
            insertedIds[1], baseTime.AddMinutes(2), ExternalApiQueryType.Barcode, 200, ExternalApiCallOutcome.NotFound, 404));
        await _metricRepository.InsertAsync(new ExternalApiMetricLog(
            insertedIds[2], baseTime.AddMinutes(3), ExternalApiQueryType.TextSearch, 300, ExternalApiCallOutcome.Success, 200));
        await _metricRepository.InsertAsync(new ExternalApiMetricLog(
            insertedIds[3], baseTime.AddMinutes(4), ExternalApiQueryType.TextSearch, 600, ExternalApiCallOutcome.Error, 429, "RateLimited"));

        try
        {
            var summary = await _metricsAppService.GetSummaryAsync(new GetIntegrationMetricsInput
            {
                FromUtc = baseTime,
                ToUtc = baseTime.AddMinutes(10),
                RecentLimit = 10
            });

            summary.TotalCalls.ShouldBe(4);
            summary.SuccessCount.ShouldBe(2);
            summary.NotFoundCount.ShouldBe(1);
            summary.ErrorCount.ShouldBe(1);
            summary.ErrorRatePercent.ShouldBe(25d);
            summary.AverageDurationMs.ShouldBe(300d);
            summary.BarcodeCallsCount.ShouldBe(2);
            summary.TextSearchCallsCount.ShouldBe(2);
            summary.RecentEvents.Count.ShouldBe(4);
            summary.RecentEvents.First().Id.ShouldBe(insertedIds[3]);
            summary.RecentEvents.First().ErrorCategory.ShouldBe("RateLimited");
            summary.RecentEvents.First().HttpStatusCode.ShouldBe(429);
        }
        finally
        {
            foreach (var id in insertedIds)
            {
                await _metricRepository.DeleteAsync(id);
            }
        }
    }

    [Fact]
    public async Task Should_Filter_By_QueryType_And_Outcome()
    {
        var baseTime = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);
        var barcodeErrorId = Guid.NewGuid();
        var textSuccessId = Guid.NewGuid();

        await _metricRepository.InsertAsync(new ExternalApiMetricLog(
            barcodeErrorId, baseTime.AddSeconds(10), ExternalApiQueryType.Barcode, 450, ExternalApiCallOutcome.Error, 503, "HttpError"));
        await _metricRepository.InsertAsync(new ExternalApiMetricLog(
            textSuccessId, baseTime.AddSeconds(20), ExternalApiQueryType.TextSearch, 150, ExternalApiCallOutcome.Success, 200));

        try
        {
            var summary = await _metricsAppService.GetSummaryAsync(new GetIntegrationMetricsInput
            {
                FromUtc = baseTime,
                ToUtc = baseTime.AddMinutes(5),
                QueryType = ExternalApiQueryType.Barcode,
                Outcome = ExternalApiCallOutcome.Error
            });

            summary.TotalCalls.ShouldBe(1);
            summary.ErrorCount.ShouldBe(1);
            summary.ErrorRatePercent.ShouldBe(100d);
            summary.BarcodeCallsCount.ShouldBe(1);
            summary.TextSearchCallsCount.ShouldBe(0);
            summary.RecentEvents.ShouldHaveSingleItem();
            summary.RecentEvents[0].Id.ShouldBe(barcodeErrorId);
        }
        finally
        {
            await _metricRepository.DeleteAsync(barcodeErrorId);
            await _metricRepository.DeleteAsync(textSuccessId);
        }
    }
}
