using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.BioUpdates.Services;

/// <summary>
/// Données d'une personne renvoyées par TMDb.
/// </summary>
public sealed class TmdbPerson
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Biography { get; init; }

    public DateTime? Birthday { get; init; }

    public DateTime? Deathday { get; init; }

    public string? PlaceOfBirth { get; init; }

    public string? ImdbId { get; init; }

    public string? WikidataId { get; init; }

    /// <summary>URL de la meilleure photo de profil (taille originale).</summary>
    public string? BestProfileUrl { get; init; }
}

/// <summary>
/// Client minimal de l'API TMDb v3.
/// </summary>
public sealed class TmdbClient
{
    private const string BaseUrl = "https://api.themoviedb.org/3/";
    private const string ImageBaseUrl = "https://image.tmdb.org/t/p/original";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<TmdbClient> _logger;

    public TmdbClient(IHttpClientFactory httpClientFactory, ILogger<TmdbClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <summary>Récupère une personne (avec images et identifiants externes).</summary>
    public async Task<TmdbPerson?> GetPersonAsync(int id, string language, bool withImages, string apiKey, CancellationToken ct)
    {
        var append = withImages ? "images,external_ids" : "external_ids";
        using var doc = await GetAsync(
            $"person/{id}?language={Uri.EscapeDataString(language)}&append_to_response={append}",
            apiKey,
            ct).ConfigureAwait(false);
        if (doc is null)
        {
            return null;
        }

        var root = doc.RootElement;
        var ext = root.TryGetProperty("external_ids", out var e) ? e : default;

        return new TmdbPerson
        {
            Id = root.GetProperty("id").GetInt32(),
            Name = root.Str("name") ?? string.Empty,
            Biography = Clean(root.Str("biography")),
            Birthday = ParseDate(root.Str("birthday")),
            Deathday = ParseDate(root.Str("deathday")),
            PlaceOfBirth = Clean(root.Str("place_of_birth")),
            ImdbId = Clean(root.Str("imdb_id")) ?? Clean(ext.Str("imdb_id")),
            WikidataId = Clean(ext.Str("wikidata_id")),
            BestProfileUrl = withImages ? PickBestProfile(root) : null
        };
    }

    /// <summary>Trouve l'identifiant TMDb à partir d'un identifiant IMDb (nmXXXXXXX).</summary>
    public async Task<int?> FindByImdbAsync(string imdbId, string apiKey, CancellationToken ct)
    {
        using var doc = await GetAsync(
            $"find/{Uri.EscapeDataString(imdbId)}?external_source=imdb_id",
            apiKey,
            ct).ConfigureAwait(false);
        if (doc is not null
            && doc.RootElement.TryGetProperty("person_results", out var results)
            && results.GetArrayLength() > 0)
        {
            return results[0].GetProperty("id").GetInt32();
        }

        return null;
    }

    /// <summary>
    /// Recherche par nom. Ne renvoie un résultat que s'il existe exactement une correspondance exacte
    /// sur le nom, pour éviter d'associer la mauvaise personne.
    /// </summary>
    public async Task<int?> SearchByNameAsync(string name, string apiKey, CancellationToken ct)
    {
        using var doc = await GetAsync(
            $"search/person?query={Uri.EscapeDataString(name)}&include_adult=false",
            apiKey,
            ct).ConfigureAwait(false);
        if (doc is null || !doc.RootElement.TryGetProperty("results", out var results))
        {
            return null;
        }

        var wanted = Normalize(name);
        var matches = results.EnumerateArray()
            .Where(r => Normalize(r.Str("name") ?? string.Empty) == wanted)
            .ToList();

        if (matches.Count == 1)
        {
            return matches[0].GetProperty("id").GetInt32();
        }

        if (matches.Count > 1)
        {
            _logger.LogDebug("Recherche TMDb ambiguë pour {Name} ({Count} homonymes), ignorée", name, matches.Count);
        }

        return null;
    }

    private async Task<JsonDocument?> GetAsync(string relativeUrl, string apiKey, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient();
        var isBearer = apiKey.Length > 40 && apiKey.StartsWith("eyJ", StringComparison.Ordinal);
        var url = BaseUrl + relativeUrl;
        if (!isBearer)
        {
            url += (relativeUrl.Contains('?', StringComparison.Ordinal) ? "&" : "?") + "api_key=" + Uri.EscapeDataString(apiKey);
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.TryAddWithoutValidation("User-Agent", HttpJson.UserAgent);
        if (isBearer)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        return await HttpJson.GetJsonAsync(client, request, ct).ConfigureAwait(false);
    }

    private static string? PickBestProfile(JsonElement root)
    {
        if (root.TryGetProperty("images", out var images)
            && images.TryGetProperty("profiles", out var profiles)
            && profiles.ValueKind == JsonValueKind.Array)
        {
            var best = profiles.EnumerateArray()
                .Select(p => new
                {
                    Path = p.Str("file_path"),
                    Votes = p.TryGetProperty("vote_count", out var vc) ? vc.GetInt32() : 0,
                    Average = p.TryGetProperty("vote_average", out var va) ? va.GetDouble() : 0,
                    Width = p.TryGetProperty("width", out var w) ? w.GetInt32() : 0
                })
                .Where(p => !string.IsNullOrEmpty(p.Path))
                .OrderByDescending(p => p.Average * Math.Log(p.Votes + 2))
                .ThenByDescending(p => p.Width)
                .FirstOrDefault();
            if (best is not null)
            {
                return ImageBaseUrl + best.Path;
            }
        }

        var profilePath = root.Str("profile_path");
        return string.IsNullOrEmpty(profilePath) ? null : ImageBaseUrl + profilePath;
    }

    private static DateTime? ParseDate(string? value)
    {
        return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)
            ? DateTime.SpecifyKind(d, DateTimeKind.Utc)
            : null;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    internal static string Normalize(string value)
    {
        var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && (char.IsLetterOrDigit(c) || c == ' '))
            {
                sb.Append(c);
            }
        }

        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
