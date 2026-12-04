using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.Users;
using Volo.Abp.Validation;

namespace SmartPantry.Profile;

/// <summary>
/// Permite consultar el perfil del usuario autenticado y gestionar su foto/avatar opcional (RF-02).
/// </summary>
[Authorize]
public class UserProfileAppService : SmartPantryAppService, IUserProfileAppService
{
    private readonly IIdentityUserRepository _userRepository;

    public UserProfileAppService(IIdentityUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserProfileDto> GetAsync()
    {
        var user = await _userRepository.GetAsync(CurrentUser.GetId());
        return MapToDto(user);
    }

    public async Task<UserProfileDto> UpdateProfilePhotoAsync(UpdateProfilePhotoInput input)
    {
        var normalizedUrl = NormalizeAndValidatePhotoUrl(input?.ProfilePhotoUrl);

        var user = await _userRepository.GetAsync(CurrentUser.GetId());
        user.SetProperty(UserProfileConsts.ProfilePhotoUrlPropertyName, normalizedUrl);
        await _userRepository.UpdateAsync(user, autoSave: true);

        return MapToDto(user);
    }

    private static string? NormalizeAndValidatePhotoUrl(string? rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return null;
        }

        var trimmed = rawUrl.Trim();
        if (trimmed.Length > UserProfileConsts.MaxProfilePhotoUrlLength)
        {
            throw new AbpValidationException(new List<ValidationResult>
            {
                new(
                    $"Profile photo URL cannot exceed {UserProfileConsts.MaxProfilePhotoUrlLength} characters.",
                    new[] { nameof(UpdateProfilePhotoInput.ProfilePhotoUrl) })
            });
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new AbpValidationException(new List<ValidationResult>
            {
                new(
                    "Profile photo URL must be a valid HTTP or HTTPS address.",
                    new[] { nameof(UpdateProfilePhotoInput.ProfilePhotoUrl) })
            });
        }

        return trimmed;
    }

    private static UserProfileDto MapToDto(IdentityUser user)
    {
        return new UserProfileDto
        {
            UserName = user.UserName,
            Email = user.Email,
            Name = user.Name,
            Surname = user.Surname,
            ProfilePhotoUrl = user.GetProperty<string?>(UserProfileConsts.ProfilePhotoUrlPropertyName)
        };
    }
}
