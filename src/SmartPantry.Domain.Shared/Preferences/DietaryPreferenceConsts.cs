namespace SmartPantry.Preferences;

/// <summary>
/// Límites de las preferencias alimentarias del usuario (RF-03).
/// Se ubican en Domain.Shared para que Domain, Application y EF Core usen los mismos valores.
/// </summary>
public static class DietaryPreferenceConsts
{
    /// <summary>Largo máximo de cada alérgeno o ingrediente a vigilar.</summary>
    public const int MaxTermLength = 50;

    /// <summary>Cantidad máxima de términos que un usuario puede vigilar.</summary>
    public const int MaxTermsCount = 30;

    /// <summary>Separador usado para guardar la lista en una sola columna.</summary>
    public const char TermsSeparator = ';';

    /// <summary>
    /// Largo máximo de la columna que guarda todos los términos unidos por el separador.
    /// Peor caso: MaxTermsCount términos de MaxTermLength caracteres, más los separadores.
    /// </summary>
    public const int MaxWatchedTermsValueLength = MaxTermsCount * (MaxTermLength + 1);
}