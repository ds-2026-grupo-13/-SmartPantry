using System.Threading.Tasks;
using Shouldly;
using Volo.Abp.Validation;
using Xunit;

namespace SmartPantry.Profile;

public class UserProfileAppService_Tests : SmartPantryApplicationTestBase<SmartPantryApplicationTestModule>
{
    private readonly IUserProfileAppService _profileAppService;

    public UserProfileAppService_Tests()
    {
        _profileAppService = GetRequiredService<IUserProfileAppService>();
    }

    [Fact]
    public async Task Should_Update_And_Clear_Optional_Profile_Photo_Url()
    {
        const string validUrl = "https://cdn.example.com/avatars/user1.png";

        var updated = await _profileAppService.UpdateProfilePhotoAsync(new UpdateProfilePhotoInput
        {
            ProfilePhotoUrl = $"  {validUrl}  "
        });

        updated.ProfilePhotoUrl.ShouldBe(validUrl);

        var fetched = await _profileAppService.GetAsync();
        fetched.UserName.ShouldBe("admin");
        fetched.ProfilePhotoUrl.ShouldBe(validUrl);

        var cleared = await _profileAppService.UpdateProfilePhotoAsync(new UpdateProfilePhotoInput
        {
            ProfilePhotoUrl = "   "
        });

        cleared.ProfilePhotoUrl.ShouldBeNull();
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("not-a-url")]
    [InlineData("ftp://example.com/avatar.png")]
    public async Task Should_Reject_Invalid_Profile_Photo_Url(string invalidUrl)
    {
        await Should.ThrowAsync<AbpValidationException>(async () =>
        {
            await _profileAppService.UpdateProfilePhotoAsync(new UpdateProfilePhotoInput
            {
                ProfilePhotoUrl = invalidUrl
            });
        });
    }
}
