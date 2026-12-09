using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Xunit;

namespace SmartPantry.Pantry;

public class ExpirationWarningManager_UnitTests
{
    [Fact]
    public async Task Should_Create_Update_Deactivate_And_Reactivate_Warnings_Idempotently()
    {
        var baseUtc = new DateTime(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);
        var ownerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var dueSoon = new PantryItem(Guid.NewGuid(), ownerId, productId, baseUtc.Date.AddDays(2), PantryItemStatus.Active);
        var dueToday = new PantryItem(Guid.NewGuid(), ownerId, productId, baseUtc.Date, PantryItemStatus.Active);
        var expired = new PantryItem(Guid.NewGuid(), ownerId, productId, baseUtc.Date.AddDays(-1), PantryItemStatus.Active);
        var farFuture = new PantryItem(Guid.NewGuid(), ownerId, productId, baseUtc.Date.AddDays(30), PantryItemStatus.Active);

        var items = new List<PantryItem> { dueSoon, dueToday, expired, farFuture };
        var warnings = new List<ExpirationWarning>();

        var itemRepo = Substitute.For<IRepository<PantryItem, Guid>>();
        itemRepo.GetListAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(new List<PantryItem>(items)));

        var warningRepo = Substitute.For<IRepository<ExpirationWarning, Guid>>();
        warningRepo.GetListAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(new List<ExpirationWarning>(warnings)));
        warningRepo.InsertAsync(Arg.Any<ExpirationWarning>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var w = ci.ArgAt<ExpirationWarning>(0);
                warnings.Add(w);
                return Task.FromResult(w);
            });
        warningRepo.UpdateAsync(Arg.Any<ExpirationWarning>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(ci.ArgAt<ExpirationWarning>(0)));

        var lazySp = Substitute.For<IAbpLazyServiceProvider>();
        lazySp.LazyGetService<IGuidGenerator>(Arg.Any<IGuidGenerator>())
            .Returns(SimpleGuidGenerator.Instance);

        var manager = new ExpirationWarningManager(itemRepo, warningRepo)
        {
            LazyServiceProvider = lazySp
        };

        // 1. Primera ejecución: crea 3 advertencias (próximo, hoy, vencido)
        var firstRun = await manager.ProcessWarningsAsync(baseUtc);
        firstRun.TotalItemsEvaluated.ShouldBe(4);
        firstRun.WarningsCreated.ShouldBe(3);
        firstRun.ActiveWarningsTotal.ShouldBe(3);

        // 2. Segunda ejecución con mismos datos: idempotente (0 creadas, 0 actualizadas)
        var secondRun = await manager.ProcessWarningsAsync(baseUtc);
        secondRun.WarningsCreated.ShouldBe(0);
        secondRun.WarningsUpdated.ShouldBe(0);
        secondRun.ActiveWarningsTotal.ShouldBe(3);

        // 3. Si cambia la fecha dentro del umbral -> actualiza la advertencia existente; si se consume -> la desactiva
        dueSoon.SetExpirationDate(baseUtc.Date.AddDays(1));
        expired.MarkAsConsumed();
        var thirdRun = await manager.ProcessWarningsAsync(baseUtc);
        thirdRun.WarningsUpdated.ShouldBe(1);
        thirdRun.WarningsDeactivated.ShouldBe(1);
        thirdRun.ActiveWarningsTotal.ShouldBe(2);

        // 4. Si vuelve a activarse un ítem cuya advertencia estaba inactiva -> la reactiva
        expired.Activate();
        var fourthRun = await manager.ProcessWarningsAsync(baseUtc);
        fourthRun.WarningsReactivated.ShouldBe(1);
        fourthRun.ActiveWarningsTotal.ShouldBe(3);
    }
}
