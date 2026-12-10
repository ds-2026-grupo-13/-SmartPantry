using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using SmartPantry.Metrics;

namespace SmartPantry.ExternalProducts;

/// <summary>
/// Cliente HTTP de Open Food Facts. Es la única clase que conoce las URLs, los encabezados,
/// los códigos HTTP y el JSON de los proveedores. El HttpClient llega por constructor desde IHttpClientFactory.
/// Consume dos servicios del mismo proveedor:
///   - API v3 (https://world.openfoodfacts.org/api/v3/)      para buscar por código de barras (RF-05/RF-07)
///   - Search-a-licious (https://search.openfoodfacts.org/)  para buscar por texto libre (RF-06)
/// </summary>
public class OpenFoodFactsProductCatalogClient : IExternalProductCatalogClient
{
    // Solo pedimos al proveedor los campos que SmartPantry necesita (RF-05 y RF-07).
    private const string Fields =
        "code,product_name,product_name_es,brands,quantity,image_front_url," +
        "categories,ingredients_text,allergens,nutriscore_grade,nova_group";

    // Search-a-licious vive en otro host que la API v3, por eso se usa una URL absoluta.
    // La BaseAddress del HttpClient sigue apuntando a la API v3 y no se ve afectada.
    private const string SearchUrl = "https://search.openfoodfacts.org/search";

    // Campos que la búsqueda por texto sí tiene disponibles. No se piden quantity ni product_name_es:
    // Search-a-licious no los indexa y pedirlos provocaría que falten en la respuesta.
    private static readonly string[] SearchFields =
    {
        "code", "product_name", "brands", "image_front_url", "categories",
        "ingredients_text", "allergens", "nutriscore_grade", "nova_group"
    };

    private readonly HttpClient _httpClient;
    private readonly IExternalApiMetricRecorder? _metricRecorder;

    public OpenFoodFactsProductCatalogClient(
        HttpClient httpClient,
        IExternalApiMetricRecorder? metricRecorder = null)
    {
        _httpClient = httpClient;
        _metricRecorder = metricRecorder;
    }

    public async Task<ExternalProductDto?> GetByBarcodeAsync(string barcode)
    {
        // La BaseAddress (https://world.openfoodfacts.org/api/v3/) se configura en el registro del módulo.
        var path = $"product/{Uri.EscapeDataString(barcode)}?fields={Uri.EscapeDataString(Fields)}";
        var stopwatch = Stopwatch.StartNew();
        int? statusCode = null;

        try
        {
            using var response = await _httpClient.GetAsync(path);
            statusCode = (int)response.StatusCode;

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                await RecordMetricAsync(ExternalApiQueryType.Barcode, stopwatch, ExternalApiCallOutcome.NotFound, statusCode);
                return null;
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                await RecordMetricAsync(ExternalApiQueryType.Barcode, stopwatch, ExternalApiCallOutcome.Error, statusCode, "RateLimited");
                throw new ExternalCatalogRateLimitException("Open Food Facts limitó temporalmente las consultas.");
            }

            if (!response.IsSuccessStatusCode)
            {
                await RecordMetricAsync(ExternalApiQueryType.Barcode, stopwatch, ExternalApiCallOutcome.Error, statusCode, "HttpError");
                throw new ExternalCatalogUnavailableException(
                    $"Open Food Facts respondió HTTP {(int)response.StatusCode}.");
            }

            var payload = await response.Content.ReadFromJsonSafeAsync();
            if (payload?.Product is null)
            {
                await RecordMetricAsync(ExternalApiQueryType.Barcode, stopwatch, ExternalApiCallOutcome.NotFound, statusCode);
                return null;
            }

            await RecordMetricAsync(ExternalApiQueryType.Barcode, stopwatch, ExternalApiCallOutcome.Success, statusCode);
            return MapProduct(payload.Product, barcode);
        }
        catch (TaskCanceledException ex)
        {
            await RecordMetricAsync(ExternalApiQueryType.Barcode, stopwatch, ExternalApiCallOutcome.Error, statusCode, "Timeout");
            throw new ExternalCatalogUnavailableException("La consulta a Open Food Facts excedió el tiempo de espera.", ex);
        }
        catch (HttpRequestException ex)
        {
            await RecordMetricAsync(ExternalApiQueryType.Barcode, stopwatch, ExternalApiCallOutcome.Error, statusCode, "NetworkError");
            throw new ExternalCatalogUnavailableException("No se pudo conectar con Open Food Facts.", ex);
        }
        catch (JsonException ex)
        {
            await RecordMetricAsync(ExternalApiQueryType.Barcode, stopwatch, ExternalApiCallOutcome.Error, statusCode, "InvalidPayload");
            throw new ExternalCatalogUnavailableException("Open Food Facts devolvió una respuesta que no pudo interpretarse.", ex);
        }
    }

    public async Task<ExternalProductSearchPage> SearchByTextAsync(string text, int page, int pageSize)
    {
        var query = new SearchAliciousRequest
        {
            Query = text,
            Page = page,
            PageSize = pageSize,
            Fields = SearchFields
        };

        var stopwatch = Stopwatch.StartNew();
        int? statusCode = null;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, SearchUrl)
            {
                Content = JsonContent.Create(query)
            };

            using var response = await _httpClient.SendAsync(request);
            statusCode = (int)response.StatusCode;

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                await RecordMetricAsync(ExternalApiQueryType.TextSearch, stopwatch, ExternalApiCallOutcome.Error, statusCode, "RateLimited");
                throw new ExternalCatalogRateLimitException("Search-a-licious limitó temporalmente las consultas.");
            }

            if (!response.IsSuccessStatusCode)
            {
                await RecordMetricAsync(ExternalApiQueryType.TextSearch, stopwatch, ExternalApiCallOutcome.Error, statusCode, "HttpError");
                throw new ExternalCatalogUnavailableException(
                    $"Search-a-licious respondió HTTP {(int)response.StatusCode}.");
            }

            var payload = await response.Content.ReadSearchFromJsonSafeAsync();

            // Sin payload no hay nada confiable que devolver: mejor comunicar que el proveedor
            // no respondió correctamente que inventar una lista vacía (RF-09).
            if (payload is null)
            {
                await RecordMetricAsync(ExternalApiQueryType.TextSearch, stopwatch, ExternalApiCallOutcome.Error, statusCode, "InvalidPayload");
                throw new ExternalCatalogUnavailableException(
                    "Search-a-licious devolvió una respuesta que no pudo interpretarse.");
            }

            var items = (payload.Hits ?? Array.Empty<SearchAliciousHit>())
                .Select(hit => MapHit(hit))
                .ToList();

            var outcome = payload.Count > 0
                ? ExternalApiCallOutcome.Success
                : ExternalApiCallOutcome.NotFound;

            await RecordMetricAsync(ExternalApiQueryType.TextSearch, stopwatch, outcome, statusCode);

            return new ExternalProductSearchPage(
                items,
                payload.Count,
                payload.Page > 0 ? payload.Page : page,
                payload.PageSize > 0 ? payload.PageSize : pageSize,
                payload.PageCount);
        }
        catch (TaskCanceledException ex)
        {
            await RecordMetricAsync(ExternalApiQueryType.TextSearch, stopwatch, ExternalApiCallOutcome.Error, statusCode, "Timeout");
            throw new ExternalCatalogUnavailableException("La consulta a Search-a-licious excedió el tiempo de espera.", ex);
        }
        catch (HttpRequestException ex)
        {
            await RecordMetricAsync(ExternalApiQueryType.TextSearch, stopwatch, ExternalApiCallOutcome.Error, statusCode, "NetworkError");
            throw new ExternalCatalogUnavailableException("No se pudo conectar con Search-a-licious.", ex);
        }
        catch (JsonException ex)
        {
            await RecordMetricAsync(ExternalApiQueryType.TextSearch, stopwatch, ExternalApiCallOutcome.Error, statusCode, "InvalidPayload");
            throw new ExternalCatalogUnavailableException(
                "Search-a-licious devolvió una respuesta que no pudo interpretarse.", ex);
        }
    }

    private Task RecordMetricAsync(
        ExternalApiQueryType queryType,
        Stopwatch stopwatch,
        ExternalApiCallOutcome outcome,
        int? httpStatusCode,
        string? errorCategory = null)
    {
        stopwatch.Stop();

        if (_metricRecorder is null)
        {
            return Task.CompletedTask;
        }

        return _metricRecorder.RecordAsync(
            queryType,
            stopwatch.ElapsedMilliseconds,
            outcome,
            httpStatusCode,
            errorCategory,
            ExternalApiMetricLogConsts.DefaultProvider);
    }

    /// <summary>Convierte un producto de la API v3 al modelo interno del grupo.</summary>
    private static ExternalProductDto MapProduct(OpenFoodFactsProduct product, string fallbackBarcode) => new()
    {
        Barcode = FirstText(product.Code) ?? fallbackBarcode,
        Name = FirstText(product.ProductNameEs, product.ProductName),
        // La API v3 devuelve la marca ya como texto separado por comas ("Ferrero, Nutella"),
        // a diferencia de Search-a-licious que la trae como array de etiquetas.
        Brand = FirstText(product.Brands),
        Quantity = FirstText(product.Quantity),
        ImageUrl = FirstText(product.ImageFrontUrl),
        Categories = SplitTags(product.Categories),
        IngredientsText = FirstText(product.IngredientsText),
        Allergens = SplitTags(product.Allergens),
        NutriScore = NormalizeNutriScore(product.NutriScoreGrade),
        NovaGroup = NormalizeNovaGroup(product.NovaGroup)
    };

    /// <summary>Convierte un resultado de Search-a-licious al modelo interno del grupo.</summary>
    private static ExternalProductDto MapHit(SearchAliciousHit hit) => new()
    {
        Barcode = FirstText(hit.Code) ?? string.Empty,
        Name = FirstText(hit.ProductName),
        Brand = JoinTags(hit.Brands),
        Quantity = null, // Search-a-licious no indexa la cantidad.
        ImageUrl = FirstText(hit.ImageFrontUrl),
        Categories = NormalizeTags(hit.Categories),
        IngredientsText = FirstText(hit.IngredientsText),
        Allergens = NormalizeTags(hit.Allergens),
        NutriScore = NormalizeNutriScore(hit.NutriScoreGrade),
        NovaGroup = NormalizeNovaGroup(hit.NovaGroup)
    };
    /// <summary>Devuelve el primer texto no vacío; si no hay ninguno, null (no se inventan valores).</summary>
    private static string? FirstText(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }

    /// <summary>
    /// Divide un texto separado por comas en una lista de categorías o alérgenos.
    /// Es el formato en el que la API v3 los devuelve.
    /// </summary>
    private static IReadOnlyList<string> SplitTags(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Array.Empty<string>();
        }

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Normaliza una lista de etiquetas de taxonomía quitando el prefijo de idioma
    /// (por ejemplo "en:breakfasts" o "xx:nutella" queda "breakfasts" y "nutella").
    /// Search-a-licious devuelve siempre este formato.
    /// </summary>
    private static IReadOnlyList<string> NormalizeTags(string[]? values)
    {
        if (values is null || values.Length == 0)
        {
            return Array.Empty<string>();
        }

        return values
            .Select(RemoveLanguagePrefix)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Une una lista de etiquetas en un texto separado por comas, que es el formato
    /// en el que SmartPantry representa la marca de un producto.
    /// </summary>
    private static string? JoinTags(string[]? values)
    {
        var normalized = NormalizeTags(values);
        return normalized.Count == 0 ? null : string.Join(", ", normalized);
    }

    /// <summary>
    /// Quita el prefijo de la taxonomía ("en:", "fr:", "xx:") conservando el valor.
    /// Si el texto no tiene prefijo, se devuelve tal cual.
    /// </summary>
    private static string RemoveLanguagePrefix(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var text = value.Trim();
        var separatorIndex = text.IndexOf(':');

        // Un prefijo de taxonomía es corto ("en", "fr", "xx"). Un texto legible con dos puntos
        // (como "Ingredientes: azúcar") no se toca.
        if (separatorIndex <= 0 || separatorIndex > 3)
        {
            return text;
        }

        return text[(separatorIndex + 1)..].Trim();
    }

    /// <summary>
    /// Normaliza el Nutri-Score a una letra entre A y E.
    /// El proveedor puede informar "unknown" o valores fuera del rango: en ese caso se devuelve null,
    /// porque comunicar un valor que no existe sería inventar datos (RF-09).
    /// </summary>
    private static string? NormalizeNutriScore(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var letter = value.Trim();
        if (letter.Length != 1)
        {
            return null;
        }

        letter = letter.ToUpperInvariant();
        return letter[0] is >= 'A' and <= 'E' ? letter : null;
    }

    /// <summary>
    /// Normaliza el grupo NOVA a un valor entre 1 y 4.
    /// Fuera de ese rango se devuelve null, por el mismo motivo que el Nutri-Score (RF-09).
    /// </summary>
    private static int? NormalizeNovaGroup(int? value)
    {
        return value.HasValue && value.Value is >= 1 and <= 4 ? value : null;
    }
}

internal static class OpenFoodFactsHttpContentExtensions
{
    public static async Task<OpenFoodFactsResponse?> ReadFromJsonSafeAsync(this HttpContent content)
    {
        await using var stream = await content.ReadAsStreamAsync();
        return await JsonSerializer.DeserializeAsync<OpenFoodFactsResponse>(stream);
    }

    public static async Task<SearchAliciousResponse?> ReadSearchFromJsonSafeAsync(this HttpContent content)
    {
        await using var stream = await content.ReadAsStreamAsync();
        return await JsonSerializer.DeserializeAsync<SearchAliciousResponse>(stream);
    }
}

// ---- Clases internas para deserializar SOLO los campos necesarios. No son contrato público. ----

internal class OpenFoodFactsResponse
{
    [JsonPropertyName("product")]
    public OpenFoodFactsProduct? Product { get; set; }
}

internal class OpenFoodFactsProduct
{
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("product_name")]
    public string? ProductName { get; set; }

    [JsonPropertyName("product_name_es")]
    public string? ProductNameEs { get; set; }

    [JsonPropertyName("brands")]
    public string? Brands { get; set; }

    [JsonPropertyName("quantity")]
    public string? Quantity { get; set; }

    [JsonPropertyName("image_front_url")]
    public string? ImageFrontUrl { get; set; }

    [JsonPropertyName("categories")]
    public string? Categories { get; set; }

    [JsonPropertyName("ingredients_text")]
    public string? IngredientsText { get; set; }

    [JsonPropertyName("allergens")]
    public string? Allergens { get; set; }

    [JsonPropertyName("nutriscore_grade")]
    public string? NutriScoreGrade { get; set; }

    [JsonPropertyName("nova_group")]
    public int? NovaGroup { get; set; }
}

/// <summary>Cuerpo enviado a Search-a-licious. Los nombres coinciden con su API.</summary>
internal class SearchAliciousRequest
{
    [JsonPropertyName("q")]
    public string Query { get; set; } = string.Empty;

    [JsonPropertyName("page")]
    public int Page { get; set; } = 1;

    [JsonPropertyName("page_size")]
    public int PageSize { get; set; } = 10;

    [JsonPropertyName("fields")]
    public string[] Fields { get; set; } = Array.Empty<string>();
}

/// <summary>Respuesta exitosa de Search-a-licious (SuccessSearchResponse).</summary>
internal class SearchAliciousResponse
{
    [JsonPropertyName("hits")]
    public SearchAliciousHit[]? Hits { get; set; }

    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("page_size")]
    public int PageSize { get; set; }

    [JsonPropertyName("page_count")]
    public int PageCount { get; set; }

    [JsonPropertyName("timed_out")]
    public bool TimedOut { get; set; }
}

/// <summary>Un resultado dentro de <see cref="SearchAliciousResponse.Hits"/>.</summary>
internal class SearchAliciousHit
{
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("product_name")]
    public string? ProductName { get; set; }

    // En Search-a-licious las marcas, categorías y alérgenos vienen como arrays de etiquetas
    // de taxonomía, a diferencia de la API v3 que los devuelve como texto separado por comas.
    [JsonPropertyName("brands")]
    public string[]? Brands { get; set; }

    [JsonPropertyName("image_front_url")]
    public string? ImageFrontUrl { get; set; }

    [JsonPropertyName("categories")]
    public string[]? Categories { get; set; }

    [JsonPropertyName("ingredients_text")]
    public string? IngredientsText { get; set; }

    [JsonPropertyName("allergens")]
    public string[]? Allergens { get; set; }

    [JsonPropertyName("nutriscore_grade")]
    public string? NutriScoreGrade { get; set; }

    [JsonPropertyName("nova_group")]
    public int? NovaGroup { get; set; }
}
