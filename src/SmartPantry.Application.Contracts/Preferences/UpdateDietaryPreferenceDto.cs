using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SmartPantry.Preferences;

public class UpdateDietaryPreferenceDto : IValidatableObject
{
    [Required]
    [MaxLength(DietaryPreferenceConsts.MaxTermsCount,
        ErrorMessage = "Se pueden vigilar como máximo 30 términos.")]
    public List<string> WatchedTerms { get; set; } = new();

    public bool ShowAlertsOnScreen { get; set; }

    // Validaciones por término: devuelven 400 con un mensaje claro en vez de un error 500
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var term in WatchedTerms)
        {
            if (term == null) continue;

            if (term.Trim().Length > DietaryPreferenceConsts.MaxTermLength)
            {
                yield return new ValidationResult(
                    $"El término '{term.Trim()}' supera los {DietaryPreferenceConsts.MaxTermLength} caracteres.",
                    new[] { nameof(WatchedTerms) });
            }

            if (term.Contains(DietaryPreferenceConsts.TermsSeparator))
            {
                yield return new ValidationResult(
                    $"El término '{term.Trim()}' no puede contener el carácter ';'.",
                    new[] { nameof(WatchedTerms) });
            }
        }
    }
}