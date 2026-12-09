using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using SmartPantry.EntityFrameworkCore;
using SmartPantry.Metrics;
using SmartPantry.Pantry;
using SmartPantry.Preferences;
using SmartPantry.Products;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SmartPantry.Integration;

/// <summary>
/// Módulo de integración que restaura el servicio real de autorización de ABP
/// (removiendo AlwaysAllowAuthorizationService del TestBase) para comprobar el rechazo
/// efectivo de solicitudes anónimas y de usuarios sin permiso administrativo.
/// </summary>
[DependsOn(typeof(SmartPantryEntityFrameworkCoreTestModule))]
public class SmartPantryRealAuthorizationTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Reemplazamos AlwaysAllowAuthorizationService y AlwaysAllowPermissionChecker por los servicios reales de ABP
        context.Services.Replace(ServiceDescriptor.Transient<IAuthorizationService, AbpAuthorizationService>());
        context.Services.Replace(ServiceDescriptor.Transient<IAbpAuthorizationService, AbpAuthorizationService>());
        context.Services.Replace(ServiceDescriptor.Transient<IMethodInvocationAuthorizationService, MethodInvocationAuthorizationService>());
        context.Services.Replace(ServiceDescriptor.Transient<IPermissionChecker, PermissionChecker>());
    }
}

public class AuthorizationIntegration_Tests : SmartPantryTestBase<SmartPantryRealAuthorizationTestModule>
{
    private readonly IPantryAppService _pantryAppService;
    private readonly IProductAppService _productAppService;
    private readonly IDietaryPreferenceAppService _dietaryPreferenceAppService;
    private readonly IIntegrationMetricsAppService _integrationMetricsAppService;
    private readonly ICurrentPrincipalAccessor _principalAccessor;

    public AuthorizationIntegration_Tests()
    {
        _pantryAppService = GetRequiredService<IPantryAppService>();
        _productAppService = GetRequiredService<IProductAppService>();
        _dietaryPreferenceAppService = GetRequiredService<IDietaryPreferenceAppService>();
        _integrationMetricsAppService = GetRequiredService<IIntegrationMetricsAppService>();
        _principalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    [Fact]
    public async Task Should_Reject_Anonymous_Access_On_Private_AppServices()
    {
        // Identidad vacía (IsAuthenticated == false)
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());

        using (_principalAccessor.Change(anonymous))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(async () =>
                await _pantryAppService.GetListAsync(new GetPantryItemsInput()));

            await Should.ThrowAsync<AbpAuthorizationException>(async () =>
                await _productAppService.CreateAsync(new CreateProductDto
                {
                    Name = "Arroz",
                    Brand = "Gallo",
                    Barcode = "7790001112223"
                }));

            await Should.ThrowAsync<AbpAuthorizationException>(async () =>
                await _dietaryPreferenceAppService.GetAsync());
        }
    }

    [Fact]
    public async Task Should_Reject_Standard_Authenticated_User_On_Admin_Metrics_Endpoint()
    {
        var standardUser = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString()),
                    new Claim(AbpClaimTypes.UserName, "usuario_comun")
                },
                authenticationType: "Bearer"));

        using (_principalAccessor.Change(standardUser))
        {
            // Usuario común autenticado SÍ puede acceder a su propia despensa
            var ownPantry = await _pantryAppService.GetListAsync(new GetPantryItemsInput());
            ownPantry.Items.ShouldBeEmpty();

            // Pero NO puede acceder a las métricas restringidas por SmartPantry.Metrics
            await Should.ThrowAsync<AbpAuthorizationException>(async () =>
                await _integrationMetricsAppService.GetSummaryAsync(new GetIntegrationMetricsInput()));
        }
    }
}
