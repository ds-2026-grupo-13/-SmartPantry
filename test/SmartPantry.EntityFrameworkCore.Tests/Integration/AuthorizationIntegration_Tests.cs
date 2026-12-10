using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shouldly;
using SmartPantry.EntityFrameworkCore;
using SmartPantry.ExternalProducts;
using SmartPantry.Metrics;
using SmartPantry.Pantry;
using SmartPantry.Preferences;
using SmartPantry.Products;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Modularity;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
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
        context.Services.Replace(ServiceDescriptor.Transient<IAuthorizationService, AbpAuthorizationService>());
        context.Services.Replace(ServiceDescriptor.Transient<IAbpAuthorizationService, AbpAuthorizationService>());
        context.Services.Replace(ServiceDescriptor.Transient<IMethodInvocationAuthorizationService, MethodInvocationAuthorizationService>());
        context.Services.Replace(ServiceDescriptor.Transient<IPermissionChecker, PermissionChecker>());
    }
}

/// <summary>
/// Esquema Bearer de prueba para el pipeline HTTP real de ASP.NET Core:
/// - Sin encabezado Authorization -> NoResult (provoca 401 Unauthorized en endpoints [Authorize]).
/// - Token inválido -> Fail (401 Unauthorized).
/// - Token "valid-user:{guid}" -> usuario autenticado estándar (200 en endpoints propios, 403 en endpoints de admin).
/// </summary>
public class TestBearerAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "TestBearer";
    public const string ValidTokenPrefix = "valid-user:";

    public TestBearerAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerValues))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var header = headerValues.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var token = header["Bearer ".Length..].Trim();
        if (!token.StartsWith(ValidTokenPrefix, StringComparison.Ordinal)
            || !Guid.TryParse(token[ValidTokenPrefix.Length..], out var userId))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid bearer token."));
        }

        var claims = new[]
        {
            new Claim(AbpClaimTypes.UserId, userId.ToString()),
            new Claim(AbpClaimTypes.UserName, "http_user"),
            new Claim(AbpClaimTypes.Email, "http_user@smartpantry.local")
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

/// <summary>
/// Módulo HTTP real con ASP.NET Core MVC, controladores convencionales de ABP,
/// autenticación Bearer, autorización activa y EF Core sobre SQLite en memoria.
/// No depende de SmartPantryTestBaseModule, por lo que no instala AlwaysAllowAuthorization
/// ni FakeCurrentPrincipalAccessor.
/// </summary>
[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(SmartPantryHttpApiModule),
    typeof(SmartPantryApplicationModule),
    typeof(SmartPantryEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreSqliteModule),
    typeof(AbpOpenIddictEntityFrameworkCoreModule)
)]
public class SmartPantryHttpEndpointTestModule : AbpModule
{
    private AbpUnitTestSqliteDatabase? _database;

    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpSqliteOptions>(x => x.BusyTimeout = null);
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<FeatureManagementOptions>(options =>
        {
            options.SaveStaticFeaturesToDatabase = false;
            options.IsDynamicFeatureStoreEnabled = false;
        });
        Configure<PermissionManagementOptions>(options =>
        {
            options.SaveStaticPermissionsToDatabase = false;
            options.IsDynamicPermissionStoreEnabled = false;
        });

        context.Services.AddAlwaysDisableUnitOfWorkTransaction();

        // Cliente simulado para que el contenedor pueda activar ExternalProductAppService sin depender de Internet
        context.Services.AddTransient<IExternalProductCatalogClient>(_ =>
            NSubstitute.Substitute.For<IExternalProductCatalogClient>());

        _database = new AbpUnitTestSqliteDatabase();
        _database.CreateTables(
            new SmartPantryDbContext(
                new DbContextOptionsBuilder<SmartPantryDbContext>()
                    .UseSqlite(_database.ConnectionString)
                    .Options));

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = _database.ConnectionString;
        });

        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(abpDbContext => abpDbContext.UseSqlite());
        });

        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(SmartPantryApplicationModule).Assembly);
        });

        context.Services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestBearerAuthenticationHandler.SchemeName;
                options.DefaultChallengeScheme = TestBearerAuthenticationHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, TestBearerAuthenticationHandler>(
                TestBearerAuthenticationHandler.SchemeName,
                _ => { });

        context.Services.AddAuthorization();
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseUnitOfWork();
        app.UseConfiguredEndpoints();
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context)
    {
        _database?.Dispose();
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
    public async Task Should_Reject_Http_Requests_Without_Token_On_Private_Endpoints_With_401_And_Enforce_Admin_403()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Host.UseAutofac();
        await builder.AddApplicationAsync<SmartPantryHttpEndpointTestModule>();

        var app = builder.Build();
        await app.InitializeApplicationAsync();
        await app.StartAsync();

        try
        {
            var baseAddress = app.Urls.Single();
            using var httpClient = new HttpClient { BaseAddress = new Uri(baseAddress) };

            // 1. Acceso HTTP anónimo (sin token Bearer) a endpoints privados -> HTTP 401 Unauthorized
            using var pantryAnonymousResponse = await httpClient.GetAsync("/api/app/pantry");
            pantryAnonymousResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

            using var preferencesAnonymousResponse = await httpClient.GetAsync("/api/app/dietary-preference");
            preferencesAnonymousResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

            using var productAnonymousResponse = await httpClient.PostAsJsonAsync("/api/app/product", new CreateProductDto
            {
                Name = "Arroz",
                Brand = "Gallo",
                Barcode = "7790001112223"
            });
            productAnonymousResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

            // 2. Token inválido -> HTTP 401 Unauthorized
            using var invalidTokenRequest = new HttpRequestMessage(HttpMethod.Get, "/api/app/pantry");
            invalidTokenRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-invalido");
            using var invalidTokenResponse = await httpClient.SendAsync(invalidTokenRequest);
            invalidTokenResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

            // 3. Usuario común autenticado con token válido -> 200 OK en su despensa, pero 403 Forbidden en métricas de admin
            var userToken = $"{TestBearerAuthenticationHandler.ValidTokenPrefix}{Guid.NewGuid()}";

            using var pantryAuthRequest = new HttpRequestMessage(HttpMethod.Get, "/api/app/pantry");
            pantryAuthRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
            using var pantryAuthResponse = await httpClient.SendAsync(pantryAuthRequest);
            pantryAuthResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using var adminMetricsRequest = new HttpRequestMessage(HttpMethod.Get, "/api/app/integration-metrics/summary");
            adminMetricsRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
            using var adminMetricsResponse = await httpClient.SendAsync(adminMetricsRequest);
            adminMetricsResponse.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }

    [Fact]
    public async Task Should_Reject_Anonymous_Access_On_Private_AppServices()
    {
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
            var ownPantry = await _pantryAppService.GetListAsync(new GetPantryItemsInput());
            ownPantry.Items.ShouldBeEmpty();

            await Should.ThrowAsync<AbpAuthorizationException>(async () =>
                await _integrationMetricsAppService.GetSummaryAsync(new GetIntegrationMetricsInput()));
        }
    }
}
