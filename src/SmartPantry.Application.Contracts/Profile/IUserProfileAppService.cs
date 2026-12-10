using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.Profile;

public interface IUserProfileAppService : IApplicationService
{
    Task<UserProfileDto> GetAsync();

    Task<UserProfileDto> UpdateProfilePhotoAsync(UpdateProfilePhotoInput input);
}
