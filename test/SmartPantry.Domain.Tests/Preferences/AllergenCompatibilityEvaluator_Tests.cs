using Shouldly;
using Xunit;

namespace SmartPantry.Preferences;

public class AllergenCompatibilityEvaluator_Tests
{
    private readonly AllergenCompatibilityEvaluator _evaluator = new();

    // RN-02 (caso obligatorio): sin ingredientes ni alérgenos → "No verificable"
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_Be_Unverifiable_When_Product_Has_No_Ingredients_Nor_Allergens(string? ingredients)
    {
        var result = _evaluator.Evaluate(ingredients, new string[0], new[] { "gluten" });

        result.Status.ShouldBe(CompatibilityStatus.Unverifiable);
        result.MatchedTerms.ShouldBeEmpty();
    }

    [Fact]
    public void Should_Be_Unverifiable_When_Allergens_List_Is_Null_And_No_Ingredients()
    {
        var result = _evaluator.Evaluate(null, null, new[] { "leche" });

        result.Status.ShouldBe(CompatibilityStatus.Unverifiable);
    }

    [Fact]
    public void Should_Detect_Terms_In_Ingredients_Ignoring_Case_And_Accents()
    {
        var result = _evaluator.Evaluate(
            "Harina de TRIGO, azúcar, MANI tostado",
            null,
            new[] { "maní", "soja" });

        result.Status.ShouldBe(CompatibilityStatus.HasWarnings);
        result.MatchedTerms.ShouldBe(new[] { "maní" });
    }

    [Fact]
    public void Should_Detect_Open_Food_Facts_Allergen_Tags_Using_Synonyms()
    {
        var result = _evaluator.Evaluate(
            null,
            new[] { "en:milk", "en:soybeans" },
            new[] { "leche", "soja", "huevo" });

        result.Status.ShouldBe(CompatibilityStatus.HasWarnings);
        result.MatchedTerms.ShouldBe(new[] { "leche", "soja" });
    }

    [Fact]
    public void Should_Detect_Gluten_Through_Wheat_Ingredient()
    {
        var result = _evaluator.Evaluate("harina de trigo, agua, sal", null, new[] { "gluten" });

        result.MatchedTerms.ShouldBe(new[] { "gluten" });
    }

    [Fact]
    public void Should_Return_No_Warnings_When_Data_Exists_But_Nothing_Matches()
    {
        var result = _evaluator.Evaluate("arroz, agua, sal", new[] { "en:none" }, new[] { "maní", "leche" });

        result.Status.ShouldBe(CompatibilityStatus.NoWarnings);
        result.MatchedTerms.ShouldBeEmpty();
    }

    [Fact]
    public void Should_Return_No_Warnings_When_User_Watches_No_Terms()
    {
        var result = _evaluator.Evaluate("harina de trigo", null, null);

        result.Status.ShouldBe(CompatibilityStatus.NoWarnings);
    }
}