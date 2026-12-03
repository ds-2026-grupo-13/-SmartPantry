using System;
using System.Linq;
using Shouldly;
using Xunit;

namespace SmartPantry.Preferences;

public class UserDietaryPreference_Tests
{
    [Fact]
    public void Should_Create_With_Owner_Empty_Terms_And_Alerts_Enabled_By_Default()
    {
        var ownerId = Guid.NewGuid();

        var preference = new UserDietaryPreference(Guid.NewGuid(), ownerId);

        preference.OwnerId.ShouldBe(ownerId);
        preference.ShowAlertsOnScreen.ShouldBeTrue();
        preference.WatchedTerms.ShouldBeEmpty();
    }

    [Fact]
    public void Should_Throw_When_Owner_Is_Empty()
    {
        Assert.Throws<ArgumentException>(() =>
            new UserDietaryPreference(Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void Should_Normalize_Terms_Ignoring_Blanks_And_Duplicates()
    {
        var preference = new UserDietaryPreference(Guid.NewGuid(), Guid.NewGuid());

        preference.SetWatchedTerms(new[] { "  Gluten ", "MANÍ", "gluten", "   ", "", "Leche" });

        preference.WatchedTerms.ShouldBe(new[] { "gluten", "maní", "leche" });
    }

    [Fact]
    public void Should_Replace_Previous_Terms_And_Allow_Clearing_The_List()
    {
        var preference = new UserDietaryPreference(Guid.NewGuid(), Guid.NewGuid());
        preference.SetWatchedTerms(new[] { "gluten", "soja" });

        preference.SetWatchedTerms(new[] { "maní" });
        preference.WatchedTerms.ShouldBe(new[] { "maní" });

        preference.SetWatchedTerms(null);
        preference.WatchedTerms.ShouldBeEmpty();
    }

    [Fact]
    public void Should_Reject_Term_Longer_Than_Max_And_Keep_Previous_State()
    {
        var preference = new UserDietaryPreference(Guid.NewGuid(), Guid.NewGuid());
        preference.SetWatchedTerms(new[] { "gluten" });
        var tooLong = new string('a', DietaryPreferenceConsts.MaxTermLength + 1);

        Assert.Throws<ArgumentException>(() =>
            preference.SetWatchedTerms(new[] { "soja", tooLong }));

        // La entrada inválida no deja cambios parciales
        preference.WatchedTerms.ShouldBe(new[] { "gluten" });
    }

    [Fact]
    public void Should_Reject_Term_Containing_Separator()
    {
        var preference = new UserDietaryPreference(Guid.NewGuid(), Guid.NewGuid());

        Assert.Throws<ArgumentException>(() =>
            preference.SetWatchedTerms(new[] { "gluten;soja" }));
    }

    [Fact]
    public void Should_Reject_More_Terms_Than_Allowed()
    {
        var preference = new UserDietaryPreference(Guid.NewGuid(), Guid.NewGuid());
        var tooMany = Enumerable.Range(1, DietaryPreferenceConsts.MaxTermsCount + 1)
            .Select(i => $"termino{i}");

        Assert.Throws<ArgumentException>(() => preference.SetWatchedTerms(tooMany));
    }

    [Fact]
    public void Should_Toggle_Show_Alerts_On_Screen()
    {
        var preference = new UserDietaryPreference(Guid.NewGuid(), Guid.NewGuid());

        preference.SetShowAlertsOnScreen(false);

        preference.ShowAlertsOnScreen.ShouldBeFalse();
    }
}