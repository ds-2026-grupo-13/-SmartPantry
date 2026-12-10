using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using SmartPantry.Pantry;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Modularity;

namespace SmartPantry.Alerts;

/// <summary>
/// Módulo de pruebas exclusivo de las alertas (RF-13).
/// Registra un repositorio en memoria de ExpirationWarning SIN afectar a los tests de EF Core,
/// que dependen de SmartPantryApplicationTestModule y necesitan el repositorio real (SQLite).
/// </summary>
[DependsOn(typeof(SmartPantryApplicationTestModule))]
public class ExpirationAlertTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var warnings = new ConcurrentDictionary<Guid, ExpirationWarning>();
        var warningRepo = Substitute.For<IRepository<ExpirationWarning, Guid>>();

        warningRepo.InsertAsync(Arg.Any<ExpirationWarning>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var w = ci.ArgAt<ExpirationWarning>(0);
                warnings[w.Id] = w;
                return Task.FromResult(w);
            });

        warningRepo.GetListAsync(Arg.Any<Expression<Func<ExpirationWarning, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var predicate = ci.ArgAt<Expression<Func<ExpirationWarning, bool>>>(0).Compile();
                return Task.FromResult(warnings.Values.Where(predicate).ToList());
            });

        context.Services.AddSingleton<IRepository<ExpirationWarning, Guid>>(warningRepo);
    }
}