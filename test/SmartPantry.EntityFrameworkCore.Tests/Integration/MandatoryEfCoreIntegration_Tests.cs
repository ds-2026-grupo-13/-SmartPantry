using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using SmartPantry.EntityFrameworkCore;
using SmartPantry.Pantry;
using SmartPantry.Preferences;
using SmartPantry.Products;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.DynamicProxy;
using Volo.Abp.Security.Claims;
using Xunit;

namespace SmartPantry.Integration;

/// <summary>
/// Pruebas de integración mínima obligatoria con AppServices, repositorios reales y EF Core (SQLite):
/// RF-08, RF-10/RF-11/RF-14 (aislamiento entre propietarios) y RF-12/RN-02.
/// </summary>
[Collection(SmartPantryTestConsts.CollectionDefinitionName)]
public class MandatoryEfCoreIntegration_Tests : SmartPantryEntityFrameworkCoreTestBase
{
    private readonly IProductAppService _productAppService;
    private readonly IPantryAppService _pantryAppService;
    private readonly IDietaryPreferenceAppService _dietaryPreferenceAppService;
    private readonly IRepository<Product, Guid> _productRepository;
    private readonly IRepository<PantryItem, Guid> _pantryItemRepository;
    private readonly ICurrentPrincipalAccessor _principalAccessor;

    public MandatoryEfCoreIntegration_Tests()
    {
        _productAppService = GetRequiredService<IProductAppService>();
        _pantryAppService = GetRequiredService<IPantryAppService>();
        _dietaryPreferenceAppService = GetRequiredService<IDietaryPreferenceAppService>();
        _productRepository = GetRequiredService<IRepository<Product, Guid>>();
        _pantryItemRepository = GetRequiredService<IRepository<PantryItem, Guid>>();
        _principalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    private static ClaimsPrincipal BuildAuthenticatedUser(Guid userId, string userName)
    {
        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(AbpClaimTypes.UserId, userId.ToString()),
                new Claim(AbpClaimTypes.UserName, userName),
                new Claim(AbpClaimTypes.Email, $"{userName}@smartpantry.local")
            },
            authenticationType: "Bearer");

        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public async Task RF08_Should_Persist_Recover_And_Avoid_Duplicate_Product_By_Barcode_In_EfCore()
    {
        // Verificamos que el repositorio subyacente (desenvolviendo el proxy UoW de Autofac) es realmente EF Core
        ProxyHelper.UnProxy(_productRepository).GetType().FullName!.ShouldContain("EfCoreRepository");

        var barcode = "7791234500019";

        var first = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Galletitas de Agua",
            Brand = "Criollitas",
            Barcode = barcode
        });

        // Segundo guardado con el mismo código de barras y metadatos adicionales
        var second = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Galletitas Criollitas",
            Brand = "Bagley",
            Barcode = $"  {barcode}  ",
            Categories = "Snacks, Galletitas",
            IngredientsText = "Harina de trigo, grasa bovina, sal",
            Allergens = new List<string> { "gluten" },
            NutriScore = "d",
            NovaGroup = 4
        });

        second.Id.ShouldBe(first.Id);

        // Recuperación desde EF Core en una nueva unidad de trabajo
        var persistedCount = await WithUnitOfWorkAsync(async () =>
        {
            var matches = await _productRepository.GetListAsync(p => p.Barcode == barcode);
            return matches.Count;
        });
        persistedCount.ShouldBe(1);

        var recovered = await _productAppService.GetAsync(first.Id);
        recovered.Categories.ShouldBe("Snacks, Galletitas");
        recovered.Allergens.ShouldBe(new[] { "gluten" });
        recovered.NutriScore.ShouldBe("D");
        recovered.NovaGroup.ShouldBe(4);

        var list = await _productAppService.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = 100 });
        list.Items.ShouldContain(p => p.Id == first.Id && p.Barcode == barcode);

        // Además comprobamos la restricción de índice único en la tabla AppProducts a nivel base de datos
        await Should.ThrowAsync<DbUpdateException>(async () =>
        {
            await WithUnitOfWorkAsync(async () =>
            {
                await _productRepository.InsertAsync(
                    new Product(Guid.NewGuid(), "Duplicado Directo", "Marca", barcode),
                    autoSave: true);
            });
        });
    }

    [Fact]
    public async Task RF10_RF11_RF14_Should_Persist_Own_Item_And_Note_And_Reject_Other_User_In_EfCore()
    {
        var ownerA = Guid.NewGuid();
        var ownerB = Guid.NewGuid();

        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Yogur Natural",
            Brand = "La Serenísima",
            Barcode = "7791234500026"
        });

        PantryItemDto createdItem;
        using (_principalAccessor.Change(BuildAuthenticatedUser(ownerA, "usuario_a")))
        {
            createdItem = await _pantryAppService.CreateAsync(new CreatePantryItemDto
            {
                ProductId = product.Id,
                Quantity = 2,
                Unit = "potecitos",
                ExpirationDate = new DateTime(2027, 1, 20, 0, 0, 0, DateTimeKind.Utc),
                Notes = "Usar para el desayuno"
            });

            createdItem.Notes.ShouldBe("Usar para el desayuno");

            var updated = await _pantryAppService.UpdateAsync(createdItem.Id, new UpdatePantryItemDto
            {
                Quantity = 1,
                Unit = "potecito",
                ExpirationDate = new DateTime(2027, 1, 20, 0, 0, 0, DateTimeKind.Utc),
                Notes = "Queda solo uno en la heladera"
            });
            updated.Quantity.ShouldBe(1);
            updated.Notes.ShouldBe("Queda solo uno en la heladera");
        }

        // Usuario B autenticado intenta listar, leer, editar nota, consumir o borrar el ítem de A
        using (_principalAccessor.Change(BuildAuthenticatedUser(ownerB, "usuario_b")))
        {
            var listB = await _pantryAppService.GetListAsync(new GetPantryItemsInput());
            listB.Items.ShouldNotContain(x => x.Id == createdItem.Id);

            await Should.ThrowAsync<EntityNotFoundException>(async () =>
                await _pantryAppService.GetAsync(createdItem.Id));

            await Should.ThrowAsync<EntityNotFoundException>(async () =>
                await _pantryAppService.UpdateAsync(createdItem.Id, new UpdatePantryItemDto
                {
                    Quantity = 99,
                    Notes = "Intento de modificación ajena"
                }));

            await Should.ThrowAsync<EntityNotFoundException>(async () =>
                await _pantryAppService.MarkAsConsumedAsync(createdItem.Id));

            await Should.ThrowAsync<EntityNotFoundException>(async () =>
                await _pantryAppService.DeleteAsync(createdItem.Id));
        }

        // Verificamos en la base EF Core que el ítem y la nota de A permanecen intactos
        var dbItem = await WithUnitOfWorkAsync(async () =>
            await _pantryItemRepository.GetAsync(createdItem.Id));
        dbItem.OwnerId.ShouldBe(ownerA);
        dbItem.Quantity.ShouldBe(1);
        dbItem.Notes.ShouldBe("Queda solo uno en la heladera");
    }

    [Fact]
    public async Task RF12_RN02_Should_Evaluate_Persisted_Preferences_And_Never_Treat_Missing_Data_As_Safe()
    {
        var userId = Guid.NewGuid();

        using (_principalAccessor.Change(BuildAuthenticatedUser(userId, "usuario_alergias")))
        {
            await _dietaryPreferenceAppService.UpdateAsync(new UpdateDietaryPreferenceDto
            {
                WatchedTerms = new List<string> { "leche", "maní" },
                ShowAlertsOnScreen = true
            });

            // 1. Producto con alérgeno en inglés de Open Food Facts ("en:milk") e ingrediente con tilde
            var withWarning = await _dietaryPreferenceAppService.CheckCompatibilityAsync(new CheckCompatibilityInput
            {
                Ingredients = "Pasta de maní tostado y azúcar",
                Allergens = new List<string> { "en:milk" }
            });
            withWarning.Status.ShouldBe(CompatibilityStatus.HasWarnings);
            withWarning.MatchedTerms.ShouldContain("leche");
            withWarning.MatchedTerms.ShouldContain("maní");

            // 2. Producto con ingredientes informados sin coincidencias -> Compatible
            var compatible = await _dietaryPreferenceAppService.CheckCompatibilityAsync(new CheckCompatibilityInput
            {
                Ingredients = "Arroz largo fino 100%",
                Allergens = new List<string>()
            });
            compatible.Status.ShouldBe(CompatibilityStatus.NoWarnings);
            compatible.MatchedTerms.ShouldBeEmpty();

            // 3. RN-02: Producto sin ingredientes ni alérgenos -> No verificable (NO ausencia de riesgo)
            var unverifiable = await _dietaryPreferenceAppService.CheckCompatibilityAsync(new CheckCompatibilityInput
            {
                Ingredients = null,
                Allergens = new List<string>()
            });
            unverifiable.Status.ShouldBe(CompatibilityStatus.Unverifiable);
            unverifiable.MatchedTerms.ShouldBeEmpty();
        }
    }
}
