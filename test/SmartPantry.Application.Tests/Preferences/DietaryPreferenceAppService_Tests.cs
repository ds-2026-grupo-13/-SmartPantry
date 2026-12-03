using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Validation;
using Xunit;

namespace SmartPantry.Preferences;

public class DietaryPreferenceAppService_Tests : SmartPantryApplicationTestBase<SmartPantryApplicationTestModule>
{
    // Usuario simulado por FakeCurrentPrincipalAccessor (proyecto TestBase)
    private static readonly Guid CurrentUserId = Guid.Parse("2e701e62-0953-4dd3-910b-dc6cc93ccb0d");

    private readonly IDietaryPreferenceAppService _appService;
    private readonly IRepository<UserDietaryPreference, Guid> _repository;

    public DietaryPreferenceAppService_Tests()
    {
        _appService = GetRequiredService<IDietaryPreferenceAppService>();
        _repository = GetRequiredService<IRepository<UserDietaryPreference, Guid>>();
    }

    [Fact]
    public async Task Get_Should_Return_Defaults_Without_Creating_A_Row()
    {
        var result = await _appService.GetAsync();

        result.WatchedTerms.ShouldBeEmpty();
        result.ShowAlertsOnScreen.ShouldBeTrue();
        (await _repository.GetListAsync(x => x.OwnerId == CurrentUserId)).Count.ShouldBe(0);
    }

    [Fact]
    public async Task Update_Should_Create_Then_Replace_A_Single_Row_For_Current_User()
    {
        await _appService.UpdateAsync(new UpdateDietaryPreferenceDto
        {
            WatchedTerms = new List<string> { " Gluten ", "maní" },
            ShowAlertsOnScreen = true
        });

        var updated = await _appService.UpdateAsync(new UpdateDietaryPreferenceDto
        {
            WatchedTerms = new List<string> { "Leche", "leche" },
            ShowAlertsOnScreen = false
        });

        updated.WatchedTerms.ShouldBe(new[] { "leche" });
        updated.ShowAlertsOnScreen.ShouldBeFalse();

        // Sigue habiendo UNA sola fila para el usuario
        (await _repository.GetListAsync(x => x.OwnerId == CurrentUserId)).Count.ShouldBe(1);

        var fromGet = await _appService.GetAsync();
        fromGet.WatchedTerms.ShouldBe(new[] { "leche" });
    }

    [Fact]
    public async Task Get_Should_Not_Return_Preferences_Of_Another_User()
    {
        var otherUserPreference = new UserDietaryPreference(Guid.NewGuid(), Guid.NewGuid());
        otherUserPreference.SetWatchedTerms(new[] { "soja" });
        await _repository.InsertAsync(otherUserPreference, autoSave: true);

        var result = await _appService.GetAsync();

        result.WatchedTerms.ShouldNotContain("soja");
    }

    [Fact]
    public async Task Update_Should_Reject_Invalid_Terms_With_Validation_Error()
    {
        await Should.ThrowAsync<AbpValidationException>(async () =>
            await _appService.UpdateAsync(new UpdateDietaryPreferenceDto
            {
                WatchedTerms = new List<string> { new string('a', DietaryPreferenceConsts.MaxTermLength + 1) }
            }));

        await Should.ThrowAsync<AbpValidationException>(async () =>
            await _appService.UpdateAsync(new UpdateDietaryPreferenceDto
            {
                WatchedTerms = new List<string> { "gluten;soja" }
            }));
    }
    [Fact]
    public async Task CheckCompatibility_Should_Warn_With_Current_User_Terms()
    {
        await _appService.UpdateAsync(new UpdateDietaryPreferenceDto
        {
            WatchedTerms = new List<string> { "gluten", "maní" },
            ShowAlertsOnScreen = true
        });

        var result = await _appService.CheckCompatibilityAsync(new CheckCompatibilityInput
        {
            Ingredients = "Harina de trigo, azúcar, sal"
        });

        result.Status.ShouldBe(CompatibilityStatus.HasWarnings);
        result.MatchedTerms.ShouldBe(new[] { "gluten" });
        result.ShowAlertsOnScreen.ShouldBeTrue();
    }

    [Fact]
    public async Task CheckCompatibility_Should_Be_Unverifiable_When_Product_Has_No_Data()
    {
        await _appService.UpdateAsync(new UpdateDietaryPreferenceDto
        {
            WatchedTerms = new List<string> { "leche" },
            ShowAlertsOnScreen = true
        });

        var result = await _appService.CheckCompatibilityAsync(new CheckCompatibilityInput());

        // RN-02: nunca se informa "sin advertencias" si faltan los datos
        result.Status.ShouldBe(CompatibilityStatus.Unverifiable);
        result.MatchedTerms.ShouldBeEmpty();
    }

    [Fact]
    public async Task CheckCompatibility_Should_Use_Defaults_When_User_Never_Saved_Preferences()
    {
        var result = await _appService.CheckCompatibilityAsync(new CheckCompatibilityInput
        {
            Allergens = new List<string> { "en:milk" }
        });

        result.Status.ShouldBe(CompatibilityStatus.NoWarnings);
        result.ShowAlertsOnScreen.ShouldBeTrue();
    }

    [Fact]
    public async Task CheckCompatibility_Should_Still_Evaluate_When_Alerts_Are_Hidden()
    {
        await _appService.UpdateAsync(new UpdateDietaryPreferenceDto
        {
            WatchedTerms = new List<string> { "leche" },
            ShowAlertsOnScreen = false
        });

        var result = await _appService.CheckCompatibilityAsync(new CheckCompatibilityInput
        {
            Allergens = new List<string> { "en:milk" }
        });

        result.Status.ShouldBe(CompatibilityStatus.HasWarnings);
        result.ShowAlertsOnScreen.ShouldBeFalse();
    }
}