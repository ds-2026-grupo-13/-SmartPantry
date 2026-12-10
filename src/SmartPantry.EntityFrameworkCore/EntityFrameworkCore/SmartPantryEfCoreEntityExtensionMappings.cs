using Microsoft.EntityFrameworkCore;
using SmartPantry.Profile;
using Volo.Abp.Identity;
using Volo.Abp.ObjectExtending;
using Volo.Abp.Threading;

namespace SmartPantry.EntityFrameworkCore;

public static class SmartPantryEfCoreEntityExtensionMappings
{
    private static readonly OneTimeRunner OneTimeRunner = new OneTimeRunner();

    public static void Configure()
    {
        SmartPantryGlobalFeatureConfigurator.Configure();
        SmartPantryModuleExtensionConfigurator.Configure();

        OneTimeRunner.Run(() =>
        {
            ObjectExtensionManager.Instance
                .MapEfCoreProperty<IdentityUser, string?>(
                    UserProfileConsts.ProfilePhotoUrlPropertyName,
                    (_, propertyBuilder) =>
                    {
                        propertyBuilder.HasMaxLength(UserProfileConsts.MaxProfilePhotoUrlLength);
                    }
                );
        });
    }
}
