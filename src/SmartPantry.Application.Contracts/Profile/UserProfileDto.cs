namespace SmartPantry.Profile;

public class UserProfileDto
{
    public string UserName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public string? ProfilePhotoUrl { get; set; }
}
