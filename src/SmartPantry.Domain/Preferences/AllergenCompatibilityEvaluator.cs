using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Volo.Abp.Domain.Services;

namespace SmartPantry.Preferences;

/// <summary>
/// Contrasta los datos de un producto con los términos que vigila el usuario (RF-12 / RN-02).
/// No depende de Product ni de la base: recibe datos simples para poder usarse con
/// productos internos o del catálogo externo.
/// </summary>
public class AllergenCompatibilityEvaluator : DomainService
{
    /// <summary>
    /// Sinónimos para que términos en castellano coincidan con datos en inglés de Open Food Facts.
    /// Las claves y valores están normalizados (minúsculas y sin tildes).
    /// </summary>
    private static readonly Dictionary<string, string[]> Synonyms = new()
    {
        ["gluten"] = new[] { "trigo", "wheat", "cebada", "barley", "centeno", "rye", "avena", "oats" },
        ["leche"] = new[] { "milk", "lactosa", "lactose" },
        ["huevo"] = new[] { "egg" },
        ["mani"] = new[] { "peanut", "cacahuate" },
        ["soja"] = new[] { "soy", "soya" },
        ["frutos secos"] = new[] { "nuts", "nuez", "nueces", "almendra", "avellana" },
        ["pescado"] = new[] { "fish" },
        ["mariscos"] = new[] { "crustaceans", "molluscs" },
        ["sesamo"] = new[] { "sesame" },
        ["mostaza"] = new[] { "mustard" },
        ["apio"] = new[] { "celery" },
        ["sulfitos"] = new[] { "sulphite", "sulphur-dioxide" }
    };

    public CompatibilityResult Evaluate(
        string? ingredientsText,
        IEnumerable<string>? allergens,
        IEnumerable<string>? watchedTerms)
    {
        var normalizedIngredients = string.IsNullOrWhiteSpace(ingredientsText)
            ? null
            : Normalize(ingredientsText);

        var normalizedAllergens = (allergens ?? Enumerable.Empty<string>())
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Select(NormalizeAllergenTag)
            .ToList();

        // RN-02: sin ingredientes ni alérgenos NO se puede afirmar que el producto sea compatible
        if (normalizedIngredients == null && normalizedAllergens.Count == 0)
        {
            return CompatibilityResult.Unverifiable();
        }

        var matches = new List<string>();

        foreach (var term in watchedTerms ?? Enumerable.Empty<string>())
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                continue;
            }

            var candidates = GetCandidates(Normalize(term));

            var found = candidates.Any(candidate =>
                (normalizedIngredients != null && normalizedIngredients.Contains(candidate)) ||
                normalizedAllergens.Any(allergen => allergen.Contains(candidate)));

            if (found && !matches.Contains(term))
            {
                matches.Add(term); // Se devuelve el término tal como lo vigila el usuario
            }
        }

        return CompatibilityResult.FromMatches(matches);
    }

    /// <summary>El término del usuario más sus sinónimos conocidos.</summary>
    private static IEnumerable<string> GetCandidates(string normalizedTerm)
    {
        yield return normalizedTerm;

        if (Synonyms.TryGetValue(normalizedTerm, out var synonyms))
        {
            foreach (var synonym in synonyms)
            {
                yield return synonym;
            }
        }
    }

    /// <summary>Quita el prefijo de idioma de Open Food Facts: "en:milk" → "milk".</summary>
    private static string NormalizeAllergenTag(string tag)
    {
        var value = tag.Trim();
        var colonIndex = value.IndexOf(':');
        if (colonIndex >= 0)
        {
            value = value.Substring(colonIndex + 1);
        }
        return Normalize(value);
    }

    /// <summary>Minúsculas y sin tildes: "Maní" → "mani".</summary>
    private static string Normalize(string text)
    {
        var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}