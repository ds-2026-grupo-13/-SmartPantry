using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.Domain.Entities;

namespace SmartPantry.Preferences;

/// <summary>
/// Preferencias alimentarias de un usuario (RF-03 / HU-01).
/// Existe como máximo una por usuario (índice único sobre OwnerId en la base).
/// </summary>
public class UserDietaryPreference : AggregateRoot<Guid>
{
    /// <summary>Usuario dueño de estas preferencias.</summary>
    public Guid OwnerId { get; private set; }

    /// <summary>Si el usuario quiere ver las advertencias en pantalla.</summary>
    public bool ShowAlertsOnScreen { get; private set; }

    /// <summary>
    /// Términos guardados en una sola columna, separados por ';' (ej.: "gluten;maní").
    /// Es un detalle de persistencia: el resto del sistema usa WatchedTerms.
    /// </summary>
    public string WatchedTermsValue { get; private set; } = string.Empty;

    /// <summary>Lista de alérgenos/ingredientes a vigilar, ya normalizada (solo lectura).</summary>
    public IReadOnlyList<string> WatchedTerms =>
        string.IsNullOrEmpty(WatchedTermsValue)
            ? Array.Empty<string>()
            : WatchedTermsValue.Split(DietaryPreferenceConsts.TermsSeparator);

    // Constructor privado requerido por Entity Framework Core
    private UserDietaryPreference() { }

    public UserDietaryPreference(Guid id, Guid ownerId, bool showAlertsOnScreen = true)
        : base(id)
    {
        if (ownerId == Guid.Empty)
        {
            throw new ArgumentException("El identificador del propietario (OwnerId) no puede ser vacío.", nameof(ownerId));
        }

        OwnerId = ownerId;
        ShowAlertsOnScreen = showAlertsOnScreen;
    }

    public void SetShowAlertsOnScreen(bool showAlertsOnScreen)
    {
        ShowAlertsOnScreen = showAlertsOnScreen;
    }

    /// <summary>
    /// Reemplaza la lista completa de términos.
    /// Normaliza (Trim + minúsculas), ignora vacíos y repetidos, y valida los límites.
    /// Si algún término es inválido, lanza la excepción ANTES de modificar el estado:
    /// la entidad nunca queda con cambios parciales.
    /// </summary>
    public void SetWatchedTerms(IEnumerable<string>? terms)
    {
        var normalized = new List<string>();

        foreach (var term in terms ?? Enumerable.Empty<string>())
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                continue; // Los vacíos se ignoran
            }

            var value = term.Trim().ToLowerInvariant();

            if (value.Length > DietaryPreferenceConsts.MaxTermLength)
            {
                throw new ArgumentException(
                    $"Cada término puede tener como máximo {DietaryPreferenceConsts.MaxTermLength} caracteres.",
                    nameof(terms));
            }

            if (value.Contains(DietaryPreferenceConsts.TermsSeparator))
            {
                throw new ArgumentException(
                    $"Un término no puede contener el carácter '{DietaryPreferenceConsts.TermsSeparator}'.",
                    nameof(terms));
            }

            if (!normalized.Contains(value))
            {
                normalized.Add(value); // Evita repetidos conservando el orden ingresado
            }
        }

        if (normalized.Count > DietaryPreferenceConsts.MaxTermsCount)
        {
            throw new ArgumentException(
                $"Se pueden vigilar como máximo {DietaryPreferenceConsts.MaxTermsCount} términos.",
                nameof(terms));
        }

        // Recién acá, con todo validado, se modifica el estado
        WatchedTermsValue = string.Join(DietaryPreferenceConsts.TermsSeparator, normalized);
    }
}