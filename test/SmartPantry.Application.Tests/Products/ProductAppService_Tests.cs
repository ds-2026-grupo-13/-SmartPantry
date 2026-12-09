using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Validation;
using Xunit;

namespace SmartPantry.Products;

public class ProductAppService_Tests : SmartPantryApplicationTestBase<SmartPantryApplicationTestModule>
{
    private readonly IProductAppService _productAppService;

    public ProductAppService_Tests()
    {
        _productAppService = GetRequiredService<IProductAppService>();
    }

    [Fact]
    public async Task Should_Create_And_Get_Product()
    {
        // Arrange
        var input = new CreateProductDto
        {
            Name = "Fideos Tallarines",
            Brand = "Matarazzo",
            Barcode = "7790005551234"
        };

        // Act
        var created = await _productAppService.CreateAsync(input);

        // Assert creación
        created.ShouldNotBeNull();
        created.Id.ShouldNotBe(Guid.Empty);
        created.Name.ShouldBe("Fideos Tallarines");
        created.Barcode.ShouldBe("7790005551234");

        // Act
        var retrieved = await _productAppService.GetAsync(created.Id);

        // Assert consulta
        retrieved.ShouldNotBeNull();
        retrieved.Id.ShouldBe(created.Id);
        retrieved.Name.ShouldBe("Fideos Tallarines");
    }

    [Fact]
    public async Task Should_Not_Create_Product_When_Name_Is_Missing()
    {
        var input = new CreateProductDto
        {
            Name = string.Empty,
            Brand = "Marca",
            Barcode = "7790001234567"
        };

        await Assert.ThrowsAsync<AbpValidationException>(async () =>
        {
            await _productAppService.CreateAsync(input);
        });
    }

    [Fact]
    public async Task Should_Reject_Invalid_Allergens_And_Whitespace_Fields_With_ValidationException()
    {
        // Alérgeno con coma o mayor a 64 caracteres debe rechazarse con AbpValidationException (HTTP 400)
        await Assert.ThrowsAsync<AbpValidationException>(async () =>
        {
            await _productAppService.CreateAsync(new CreateProductDto
            {
                Name = "Galletitas",
                Brand = "Arcor",
                Barcode = "7790100000099",
                Allergens = new List<string> { "leche,soja" }
            });
        });

        await Assert.ThrowsAsync<AbpValidationException>(async () =>
        {
            await _productAppService.CreateAsync(new CreateProductDto
            {
                Name = "Galletitas",
                Brand = "Arcor",
                Barcode = "7790100000099",
                Allergens = new List<string> { new string('a', ProductConsts.MaxAllergenLength + 1) }
            });
        });

        await Assert.ThrowsAsync<AbpValidationException>(async () =>
        {
            await _productAppService.CreateAsync(new CreateProductDto
            {
                Name = "   ",
                Brand = "Arcor",
                Barcode = "7790100000099"
            });
        });
    }

    [Fact]
    public async Task Should_Execute_Full_Crud_Lifecycle()
    {
        // 1. Create (Registrar)
        var created = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Aceite de Girasol",
            Brand = "Natura",
            Barcode = "7790009998887"
        });
        created.ShouldNotBeNull();
        var id = created.Id;

        // 2. GetList (Listar paginado)
        var list = await _productAppService.GetListAsync(new PagedAndSortedResultRequestDto());
        list.TotalCount.ShouldBeGreaterThan(0);
        list.Items.ShouldContain(p => p.Id == id);

        // 3. Update (Modificar)
        var updated = await _productAppService.UpdateAsync(id, new UpdateProductDto
        {
            Name = "Aceite de Oliva",
            Brand = "Cocinero",
            Barcode = "7790001112223"
        });
        updated.Name.ShouldBe("Aceite de Oliva");
        updated.Brand.ShouldBe("Cocinero");
        updated.Barcode.ShouldBe("7790001112223");

        // 4. Get (Consultar)
        var retrieved = await _productAppService.GetAsync(id);
        retrieved.Name.ShouldBe("Aceite de Oliva");

        // 5. Delete (Eliminar)
        await _productAppService.DeleteAsync(id);

        // 6. Comprobar que consultar el Id eliminado arroja excepción de entidad no encontrada
        await Assert.ThrowsAsync<EntityNotFoundException>(async () =>
        {
            await _productAppService.GetAsync(id);
        });
    }

    [Fact]
    public async Task Should_Not_Duplicate_Product_With_Same_Barcode()
    {
        var first = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Yerba Mate",
            Brand = "Taragui",
            Barcode = "7790100000011"
        });

        var second = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Yerba Mate Taragui",
            Brand = "Taragui",
            Barcode = "  7790100000011  "
        });

        // Se reutiliza el mismo producto en lugar de crear uno nuevo
        second.Id.ShouldBe(first.Id);

        var list = await _productAppService.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = 1000 });
        list.Items.Count(p => p.Barcode == "7790100000011").ShouldBe(1);
    }

    [Fact]
    public async Task Should_Complete_Missing_Metadata_When_Reusing_Existing_Product()
    {
        var first = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Galletitas",
            Brand = "Terrabusi",
            Barcode = "7790100000022"
        });
        first.Categories.ShouldBeNull();
        first.NutriScore.ShouldBeNull();

        var second = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Galletitas",
            Brand = "Terrabusi",
            Barcode = "7790100000022",
            Categories = "Snacks",
            IngredientsText = "Harina, azúcar",
            Allergens = new List<string> { "gluten" },
            ImageUrl = "https://example.com/galletitas.png",
            NutriScore = "c",
            NovaGroup = 4
        });

        second.Id.ShouldBe(first.Id);
        second.Categories.ShouldBe("Snacks");
        second.IngredientsText.ShouldBe("Harina, azúcar");
        second.Allergens.ShouldBe(new[] { "gluten" });
        second.ImageUrl.ShouldBe("https://example.com/galletitas.png");
        second.NutriScore.ShouldBe("C");
        second.NovaGroup.ShouldBe(4);

        // Un tercer guardado no pisa metadatos ya existentes
        var third = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Galletitas",
            Brand = "Terrabusi",
            Barcode = "7790100000022",
            Categories = "Otra categoría"
        });
        third.Categories.ShouldBe("Snacks");
    }

    [Fact]
    public async Task Should_Persist_Optional_Metadata_On_Create()
    {
        var created = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Leche Entera",
            Brand = "Sancor",
            Barcode = "7790100000033",
            Categories = "Lácteos",
            Allergens = new List<string> { "leche", "Leche", " soja " },
            NutriScore = "a",
            NovaGroup = 1
        });

        var retrieved = await _productAppService.GetAsync(created.Id);
        retrieved.Categories.ShouldBe("Lácteos");
        retrieved.Allergens.ShouldBe(new[] { "leche", "soja" });
        retrieved.NutriScore.ShouldBe("A");
        retrieved.NovaGroup.ShouldBe(1);
    }

    [Fact]
    public async Task Should_Not_Update_Product_To_An_Existing_Barcode()
    {
        await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Arroz",
            Brand = "Gallo",
            Barcode = "7790100000044"
        });
        var other = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Fideos",
            Brand = "Lucchetti",
            Barcode = "7790100000055"
        });

        var ex = await Assert.ThrowsAsync<BusinessException>(async () =>
        {
            await _productAppService.UpdateAsync(other.Id, new UpdateProductDto
            {
                Name = "Fideos",
                Brand = "Lucchetti",
                Barcode = "7790100000044"
            });
        });

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.DuplicateProductBarcode);
    }
}
