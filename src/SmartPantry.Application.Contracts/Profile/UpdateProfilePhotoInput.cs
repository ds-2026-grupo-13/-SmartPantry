using System.ComponentModel.DataAnnotations;

namespace SmartPantry.Profile;

public class UpdateProfilePhotoInput
{
    [StringLength(UserProfileConsts.MaxProfilePhotoUrlLength)]
    public string? ProfilePhotoUrl { get; set; }
}
