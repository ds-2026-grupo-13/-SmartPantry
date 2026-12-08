using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using Xunit;

namespace SmartPantry.ExternalProducts;

/// <summary>
/// Pruebas unitarias del AppService con un mock de IExternalProductCatalogClient.
/// No usan Internet ni HTTP: solo verifican cÃ³mo traduce el AppService cada situaciÃ³n.
/// </summary>
public class ExternalProductAppService_Tests
{
    private const string Barcode = "3017620422003";

    private readonly IExternalProductCatalogClient _client = Substitute.For<IExternalProductCatalogClient>();
    private readonly ExternalProductAppService _appService;

    public ExternalProductAppService_Tests()
    {
        _appService = new ExternalProductAppService(_client);
    }

    private static GetExternalProductInput Input(string barcode = Barcode) => new() { Barcode = barcode };

    private static GetExternalProductSearchInput SearchInput(string text = "nutella", int page = 1, int pageSize = 10) =>
        new() { Text = text, Page = page, PageSize = pageSize };

    // ---- RF-05: bÃºsqueda por cÃ³digo de barras ----

    [Fact]
    public async Task Should_Return_Found_With_Product_Data()
    {
        _client.GetByBarcodeAsync(Barcode).Returns(new ExternalProductDto
        {
            Barcode = Barcode,
            Name = "Nutella",
            Brand = "Ferrero",
            Quantity = "400 g",
            ImageUrl = "https://example.com/nutella.jpg"
        });

        var result = await _appService.GetByBarcodeAsync(Input());

        result.Status.ShouldBe(ExternalProductLookupStatus.Found);
        result.Barcode.ShouldBe(Barcode);
        result.Name.ShouldBe("Nutella");
        result.Brand.ShouldBe("Ferrero");
        result.Quantity.ShouldBe("400 g");
        result.ImageUrl.ShouldBe("https://example.com/nutella.jpg");
    }

    [Fact]
    public async Task Should_Return_NotFound_When_Client_Returns_Null()
    {
        _client.GetByBarcodeAsync("0000000000000").Returns((ExternalProductDto?)null);

        var result = await _appService.GetByBarcodeAsync(Input("0000000000000"));

        result.Status.ShouldBe(ExternalProductLookupStatus.NotFound);
        result.Barcode.ShouldBe("0000000000000");
        result.Name.ShouldBeNull();
    }

    [Fact]
    public async Task Should_Return_Found_Without_Inventing_Missing_Data()
    {
        _client.GetByBarcodeAsync(Barcode).Returns(new ExternalProductDto { Barcode = Barcode });

        var result = await _appService.GetByBarcodeAsync(Input());

        result.Status.ShouldBe(ExternalProductLookupStatus.Found);
        result.Name.ShouldBeNull();
        result.Brand.ShouldBeNull();
        result.Quantity.ShouldBeNull();
        result.ImageUrl.ShouldBeNull();
    }

    [Fact]
    public async Task Should_Return_RateLimited_When_Provider_Limits_Requests()
    {
        _client.GetByBarcodeAsync(Barcode)
            .Returns<Task<ExternalProductDto?>>(_ => throw new ExternalCatalogRateLimitException("429"));

        var result = await _appService.GetByBarcodeAsync(Input());

        result.Status.ShouldBe(ExternalProductLookupStatus.RateLimited);
        result.Barcode.ShouldBe(Barcode);
    }

    [Fact]
    public async Task Should_Return_ProviderUnavailable_When_Provider_Fails()
    {
        _client.GetByBarcodeAsync(Barcode)
            .Returns<Task<ExternalProductDto?>>(_ => throw new ExternalCatalogUnavailableException("timeout"));

        var result = await _appService.GetByBarcodeAsync(Input());

        result.Status.ShouldBe(ExternalProductLookupStatus.ProviderUnavailable);
        result.Barcode.ShouldBe(Barcode);
    }

    [Fact]
    public async Task Should_Trim_Barcode_Before_Calling_Client()
    {
        _client.GetByBarcodeAsync(Barcode).Returns((ExternalProductDto?)null);

        await _appService.GetByBarcodeAsync(Input($"  {Barcode}  "));

        await _client.Received(1).GetByBarcodeAsync(Barcode);
    }

    [Theory]
    [InlineData("3017620422003", true)]
    [InlineData("12345678", true)]
    [InlineData("1234567", false)]          // muy corto
    [InlineData("123456789012345", false)]  // muy largo
    [InlineData("30176204220AB", false)]    // no numÃ©rico
    [InlineData("", false)]
    public void Input_Dto_Should_Validate_Barcode(string barcode, bool expectedValid)
    {
        var input = Input(barcode);
        var results = new System.Collections.Generic.List<ValidationResult>();

        var isValid = Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);

        isValid.ShouldBe(expectedValid);
        if (!expectedValid)
        {
            results.Any().ShouldBeTrue();
        }
    }

    // ---- RF-07: ficha de detalle ----

    [Fact]
    public async Task Should_Return_Detail_Fields_When_Provider_Informs_Them()
    {
        _client.GetByBarcodeAsync(Barcode).Returns(new ExternalProductDto
        {
            Barcode = Barcode,
            Name = "Nutella",
            Brand = "Ferrero",
            Categories = new[] { "Desserts", "Spreads" },
            IngredientsText = "sugar, palm oil",
            Allergens = new[] { "milk", "nuts" },
            NutriScore = "E",
            NovaGroup = 4
        });

        var result = await _appService.GetByBarcodeAsync(Input());

        result.Status.ShouldBe(ExternalProductLookupStatus.Found);
        result.Categories.ShouldBe(new[] { "Desserts", "Spreads" });
        result.IngredientsText.ShouldBe("sugar, palm oil");
        result.Allergens.ShouldBe(new[] { "milk", "nuts" });
        result.NutriScore.ShouldBe("E");
        result.NovaGroup.ShouldBe(4);
    }

    [Fact]
    public async Task Should_Keep_Missing_Detail_Fields_Empty_Without_Inventing_Them()
    {
        _client.GetByBarcodeAsync(Barcode).Returns(new ExternalProductDto { Barcode = Barcode });

        var result = await _appService.GetByBarcodeAsync(Input());

        result.Categories.ShouldBeEmpty();
        result.IngredientsText.ShouldBeNull();
        result.Allergens.ShouldBeEmpty();
        result.NutriScore.ShouldBeNull();
        result.NovaGroup.ShouldBeNull();
    }

    // ---- RF-06: bÃºsqueda por texto libre ----

    [Fact]
    public async Task Should_Return_Found_With_Search_Results_And_Paging()
    {
        _client.SearchByTextAsync("nutella", 2, 5).Returns(new ExternalProductSearchPage(
            new System.Collections.Generic.List<ExternalProductDto>
            {
                new() { Barcode = "0042285009330", Name = "Nutella", Brand = "Ferrero" },
                new() { Barcode = "0012970425035", Name = "Nutella" }
            },
            totalCount: 358,
            page: 2,
            pageSize: 5,
            pageCount: 72));

        var result = await _appService.GetByTextAsync(SearchInput("  nutella  ", 2, 5));

        result.Status.ShouldBe(ExternalProductLookupStatus.Found);
        result.Text.ShouldBe("nutella");
        result.Page.ShouldBe(2);
        result.PageSize.ShouldBe(5);
        result.PageCount.ShouldBe(72);
        result.TotalCount.ShouldBe(358);
        result.Items.Count.ShouldBe(2);
        result.Items[0].Barcode.ShouldBe("0042285009330");
        result.Items[0].Name.ShouldBe("Nutella");
        // Search-a-licious no indexa la cantidad: no se debe inventar.
        result.Items[1].Name.ShouldBe("Nutella");
    }

    [Fact]
    public async Task Should_Return_EmptyResults_When_Nothing_Matches()
    {
        _client.SearchByTextAsync("zzzz", 1, 10)
            .Returns(ExternalProductSearchPage.Empty(1, 10));

        var result = await _appService.GetByTextAsync(SearchInput("zzzz"));

        // Sin coincidencias no es un error: es un estado distinto de ProviderUnavailable.
        result.Status.ShouldBe(ExternalProductLookupStatus.EmptyResults);
        result.TotalCount.ShouldBe(0);
        result.Items.ShouldBeEmpty();
        result.PageCount.ShouldBe(0);
    }

    [Fact]
    public async Task Should_Propagate_Detail_Data_On_Search_Results()
    {
        _client.SearchByTextAsync("nutella", 1, 10).Returns(new ExternalProductSearchPage(
            new System.Collections.Generic.List<ExternalProductDto>
            {
                new()
                {
                    Barcode = "0012970425035",
                    Name = "Nutella",
                    Categories = new[] { "breakfasts", "spreads" },
                    IngredientsText = "sugar, palm oil",
                    Allergens = new[] { "milk" },
                    NutriScore = "E",
                    NovaGroup = 4
                }
            },
            totalCount: 1, page: 1, pageSize: 10, pageCount: 1));

        var result = await _appService.GetByTextAsync(SearchInput("nutella"));

        var item = result.Items.Single();
        item.Categories.ShouldBe(new[] { "breakfasts", "spreads" });
        item.IngredientsText.ShouldBe("sugar, palm oil");
        item.Allergens.ShouldBe(new[] { "milk" });
        item.NutriScore.ShouldBe("E");
        item.NovaGroup.ShouldBe(4);
    }

    [Fact]
    public async Task Should_Return_RateLimited_When_Search_Is_Limited()
    {
        _client.SearchByTextAsync("nutella", 1, 10)
            .Returns<Task<ExternalProductSearchPage>>(_ => throw new ExternalCatalogRateLimitException("429"));

        var result = await _appService.GetByTextAsync(SearchInput("nutella"));

        result.Status.ShouldBe(ExternalProductLookupStatus.RateLimited);
        result.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Return_ProviderUnavailable_When_Search_Fails()
    {
        _client.SearchByTextAsync("nutella", 1, 10)
            .Returns<Task<ExternalProductSearchPage>>(_ => throw new ExternalCatalogUnavailableException("timeout"));

        var result = await _appService.GetByTextAsync(SearchInput("nutella"));

        result.Status.ShouldBe(ExternalProductLookupStatus.ProviderUnavailable);
        result.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task Should_Trim_Search_Text_Before_Calling_Client()
    {
        _client.SearchByTextAsync("nutella", 1, 10)
            .Returns(ExternalProductSearchPage.Empty(1, 10));

        await _appService.GetByTextAsync(SearchInput("  nutella  "));

        await _client.Received(1).SearchByTextAsync("nutella", 1, 10);
    }

    [Theory]
    [InlineData("nutella", true)]
    [InlineData("n", false)]                 // muy corto
    [InlineData("", false)]                  // obligatorio
    [InlineData(" ", false)]                 // obligatorio tras trim
    [InlineData("abcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuvwxyzabcdef", false)] // 101 caracteres
    public void Search_Input_Dto_Should_Validate_Text(string text, bool expectedValid)
    {
        var input = SearchInput(text);
        var results = new System.Collections.Generic.List<ValidationResult>();

        var isValid = Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);

        isValid.ShouldBe(expectedValid);
        if (!expectedValid)
        {
            results.Any().ShouldBeTrue();
        }
    }

    [Theory]
    [InlineData(1, 10, true)]
    [InlineData(0, 10, false)]   // pÃ¡gina invÃ¡lida
    [InlineData(1, 0, false)]    // tamaÃ±o invÃ¡lido
    [InlineData(1, 51, false)]   // tamaÃ±o mayor al permitido
    public void Search_Input_Dto_Should_Validate_Paging(int page, int pageSize, bool expectedValid)
    {
        var input = SearchInput("nutella", page, pageSize);
        var results = new System.Collections.Generic.List<ValidationResult>();

        var isValid = Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);

        isValid.ShouldBe(expectedValid);
    }
}
