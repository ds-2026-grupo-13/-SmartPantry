using System;
using System.Collections.Generic;

namespace SmartPantry.Preferences;

/// <summary>Resultado inmutable de una evaluación de compatibilidad.</summary>
public class CompatibilityResult
{
    public CompatibilityStatus Status { get; }
    public IReadOnlyList<string> MatchedTerms { get; }

    private CompatibilityResult(CompatibilityStatus status, IReadOnlyList<string> matchedTerms)
    {
        Status = status;
        MatchedTerms = matchedTerms;
    }

    public static CompatibilityResult Unverifiable() =>
        new(CompatibilityStatus.Unverifiable, Array.Empty<string>());

    public static CompatibilityResult FromMatches(IReadOnlyList<string> matchedTerms) =>
        matchedTerms.Count > 0
            ? new(CompatibilityStatus.HasWarnings, matchedTerms)
            : new(CompatibilityStatus.NoWarnings, Array.Empty<string>());
}