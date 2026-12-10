using System;
using System.Collections.Generic;

namespace SmartPantry.ExternalProducts;

/// <summary>
/// DTO interno del grupo: datos útiles de un producto del catálogo externo.
/// No es la respuesta JSON completa del proveedor. Todo salvo el código es opcional.
/// </summary>
public class ExternalProductDto
{
    public string Barcode { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? Brand { get; set; }
    public string? Quantity { get; set; }
    public string? ImageUrl { get; set; }

    // ---- RF-07: ficha de detalle ----
    // Los datos ausentes quedan en null o en lista vacía: no se inventan valores (RF-09).

    /// <summary>Categorías del producto, sin el prefijo de idioma de la taxonomía.</summary>
    public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();

    /// <summary>Lista de ingredientes tal como la informó el proveedor.</summary>
    public string? IngredientsText { get; set; }

    /// <summary>Alérgenos detectados, sin el prefijo de idioma de la taxonomía.</summary>
    public IReadOnlyList<string> Allergens { get; set; } = Array.Empty<string>();

    /// <summary>Letra del Nutri-Score entre A y E, o null si el proveedor no lo informa.</summary>
    public string? NutriScore { get; set; }

    /// <summary>Grupo NOVA entre 1 y 4, o null si el proveedor no lo informa.</summary>
    public int? NovaGroup { get; set; }
}
