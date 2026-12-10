using System;
using Shouldly;
using Xunit;

namespace SmartPantry.Metrics;

public class ExternalApiMetricLog_Tests
{
    [Fact]
    public void Should_Normalize_Utc_And_Truncate_Long_ErrorCategory()
    {
        var longCategory = new string('E', 120);
        var localTime = new DateTime(2026, 12, 3, 15, 0, 0, DateTimeKind.Local);

        var log = new ExternalApiMetricLog(
            Guid.NewGuid(),
            localTime,
            ExternalApiQueryType.Barcode,
            125,
            ExternalApiCallOutcome.Error,
            500,
            longCategory);

        log.OccurredAtUtc.Kind.ShouldBe(DateTimeKind.Utc);
        log.DurationMs.ShouldBe(125);
        log.ErrorCategory!.Length.ShouldBe(ExternalApiMetricLogConsts.MaxErrorCategoryLength);
    }

    [Fact]
    public void Should_Reject_Negative_Duration()
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new ExternalApiMetricLog(
                Guid.NewGuid(),
                DateTime.UtcNow,
                ExternalApiQueryType.Barcode,
                -1,
                ExternalApiCallOutcome.Success,
                200));
    }
}
