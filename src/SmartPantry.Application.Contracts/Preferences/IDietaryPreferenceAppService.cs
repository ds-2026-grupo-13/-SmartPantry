using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SmartPantry.Preferences;

public interface IDietaryPreferenceAppService : IApplicationService
{
    /// <summary>Devuelve las preferencias del usuario actual (o valores por defecto si nunca guardó).</summary>
    Task<DietaryPreferenceDto> GetAsync();

    /// <summary>Crea o reemplaza las preferencias del usuario actual.</summary>
    Task<DietaryPreferenceDto> UpdateAsync(UpdateDietaryPreferenceDto input);
}