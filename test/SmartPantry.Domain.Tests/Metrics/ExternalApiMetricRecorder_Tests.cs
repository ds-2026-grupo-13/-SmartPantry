using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;
using Xunit;

namespace SmartPantry.Metrics;

public class ExternalApiMetricRecorder_Tests
{
    [Fact]
    public async Task Should_Persist_Metric_In_Independent_UnitOfWork_And_Clamp_Negative_Duration()
    {
        var logs = new List<ExternalApiMetricLog>();
        var repo = Substitute.For<IRepository<ExternalApiMetricLog, Guid>>();
        repo.InsertAsync(Arg.Any<ExternalApiMetricLog>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var log = ci.ArgAt<ExternalApiMetricLog>(0);
                logs.Add(log);
                return Task.FromResult(log);
            });

        var uow = Substitute.For<IUnitOfWork>();
        var uowManager = Substitute.For<IUnitOfWorkManager>();
        uowManager.Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>()).Returns(uow);

        var guidGen = Substitute.For<IGuidGenerator>();
        guidGen.Create().Returns(_ => Guid.NewGuid());

        var recorder = new ExternalApiMetricRecorder(
            repo,
            uowManager,
            guidGen,
            NullLogger<ExternalApiMetricRecorder>.Instance);

        await recorder.RecordAsync(
            ExternalApiQueryType.TextSearch,
            durationMs: -15,
            outcome: ExternalApiCallOutcome.Success,
            httpStatusCode: 200);

        logs.Count.ShouldBe(1);
        logs[0].QueryType.ShouldBe(ExternalApiQueryType.TextSearch);
        logs[0].DurationMs.ShouldBe(0);
        logs[0].Outcome.ShouldBe(ExternalApiCallOutcome.Success);
        logs[0].HttpStatusCode.ShouldBe(200);
        await uow.Received(1).CompleteAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_Swallow_Persistence_Failures_Without_Throwing()
    {
        var repo = Substitute.For<IRepository<ExternalApiMetricLog, Guid>>();
        repo.InsertAsync(Arg.Any<ExternalApiMetricLog>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns<Task<ExternalApiMetricLog>>(_ => throw new InvalidOperationException("DB down"));

        var uow = Substitute.For<IUnitOfWork>();
        var uowManager = Substitute.For<IUnitOfWorkManager>();
        uowManager.Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>()).Returns(uow);

        var guidGen = Substitute.For<IGuidGenerator>();
        guidGen.Create().Returns(_ => Guid.NewGuid());

        var recorder = new ExternalApiMetricRecorder(
            repo,
            uowManager,
            guidGen,
            NullLogger<ExternalApiMetricRecorder>.Instance);

        await Should.NotThrowAsync(async () =>
            await recorder.RecordAsync(ExternalApiQueryType.Barcode, 120, ExternalApiCallOutcome.Error, 503, "HttpError"));
    }
}
