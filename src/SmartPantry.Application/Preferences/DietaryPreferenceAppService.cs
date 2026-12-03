using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace SmartPantry.Preferences;

/// <summary>
/// Administra las preferencias alimentarias del usuario autenticado (RF-03 / HU-01)
/// y contrasta productos contra ellas (RF-12 / RN-02).
/// Nunca recibe un id de usuario: el dueño sale siempre del token (CurrentUser).
/// </summary>
[Authorize]
public class DietaryPreferenceAppService : SmartPantryAppService, IDietaryPreferenceAppService
{
    private readonly IRepository<UserDietaryPreference, Guid> _preferenceRepository;
    private readonly AllergenCompatibilityEvaluator _compatibilityEvaluator;

    public DietaryPreferenceAppService(
        IRepository<UserDietaryPreference, Guid> preferenceRepository,
        AllergenCompatibilityEvaluator compatibilityEvaluator)
    {
        _preferenceRepository = preferenceRepository;
        _compatibilityEvaluator = compatibilityEvaluator;
    }

    public async Task<DietaryPreferenceDto> GetAsync()
    {
        var preference = await FindCurrentUserPreferenceAsync();

        // Si nunca guardó preferencias, se devuelven valores por defecto SIN escribir en la base
        if (preference == null)
        {
            return new DietaryPreferenceDto { ShowAlertsOnScreen = true };
        }

        return MapToDto(preference);
    }

    public async Task<DietaryPreferenceDto> UpdateAsync(UpdateDietaryPreferenceDto input)
    {
        var preference = await FindCurrentUserPreferenceAsync();
        var isNew = preference == null;

        // Crear bajo demanda: la fila se crea recién la primera vez que el usuario guarda
        preference ??= new UserDietaryPreference(GuidGenerator.Create(), CurrentUser.GetId());

        preference.SetWatchedTerms(input.WatchedTerms);
        preference.SetShowAlertsOnScreen(input.ShowAlertsOnScreen);

        if (isNew)
        {
            await _preferenceRepository.InsertAsync(preference, autoSave: true);
        }
        else
        {
            await _preferenceRepository.UpdateAsync(preference, autoSave: true);
        }

        return MapToDto(preference);
    }

    public async Task<CompatibilityCheckResultDto> CheckCompatibilityAsync(CheckCompatibilityInput input)
    {
        var preference = await FindCurrentUserPreferenceAsync();

        // Sin preferencias guardadas se usan los valores por defecto: sin términos y alertas activas
        var watchedTerms = preference?.WatchedTerms ?? Array.Empty<string>();
        var showAlerts = preference?.ShowAlertsOnScreen ?? true;

        var result = _compatibilityEvaluator.Evaluate(input.Ingredients, input.Allergens, watchedTerms);

        return new CompatibilityCheckResultDto
        {
            Status = result.Status,
            MatchedTerms = result.MatchedTerms.ToList(),
            ShowAlertsOnScreen = showAlerts
        };
    }

    private async Task<UserDietaryPreference?> FindCurrentUserPreferenceAsync()
    {
        var currentUserId = CurrentUser.GetId();
        return await _preferenceRepository.FindAsync(x => x.OwnerId == currentUserId);
    }

    private static DietaryPreferenceDto MapToDto(UserDietaryPreference preference)
    {
        return new DietaryPreferenceDto
        {
            WatchedTerms = preference.WatchedTerms.ToList(),
            ShowAlertsOnScreen = preference.ShowAlertsOnScreen
        };
    }
}