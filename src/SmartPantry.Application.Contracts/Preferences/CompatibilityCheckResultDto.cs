using System.Collections.Generic;

namespace SmartPantry.Preferences;

/// <summary>Resultado del contraste para mostrar advertencias informativas en pantalla.</summary>
public class CompatibilityCheckResultDto
{
    public CompatibilityStatus Status { get; set; }

    /// <summary>Términos del usuario detectados en el producto.</summary>
    public List<string> MatchedTerms { get; set; } = new();

    /// <summary>Preferencia del usuario: la pantalla decide si muestra el badge.</summary>
    public bool ShowAlertsOnScreen { get; set; }
}