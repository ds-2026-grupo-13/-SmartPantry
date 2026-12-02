using System.Collections.Generic;

namespace SmartPantry.Preferences;

/// <summary>
/// Preferencias alimentarias del usuario autenticado (RF-03).
/// No incluye OwnerId: el dueño siempre es el usuario actual.
/// </summary>
public class DietaryPreferenceDto
{
    public List<string> WatchedTerms { get; set; } = new();
    public bool ShowAlertsOnScreen { get; set; }
}