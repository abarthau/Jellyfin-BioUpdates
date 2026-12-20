using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.BioUpdates.Services;

/// <summary>
/// Données Wikidata d'une personne.
/// </summary>
public sealed class WikidataPerson
{
    public string Id { get; init; } = string.Empty;

    /// <summary>Titres d'articles Wikipedia par code de langue (ex: "fr" -> "Jean Dujardin").</summary>
    public Dictionary<string, string> WikipediaTitles { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string? CommonsImage { get; init; }

    public DateTime? Birthday { get; init; }

    public DateTime? Deathday { get; init; }

    public string? BirthPlaceId { get; init; }

    public string? TmdbId { get; init; }

    public string? ImdbId { get; init; }

    /// <summary>URL de l'image Wikimedia Commons (redimensionnée).</summary>
    public string? CommonsImageUrl => string.IsNullOrEmpty(CommonsImage)
        ? null
        : "https://commons.wikimedia.org/wiki/Special:FilePath/" + Uri.EscapeDataString(CommonsImage.Replace(' ', '_')) + "?width=1200";
}

/// <summary>
/// Client Wikidata / Wikipedia.
/// </summary>
public sealed partial class WikiClient
{
    // Sections sans intérêt pour une biographie (filmographies, références...), toutes langues confondues.
    private static readonly string[] ExcludedSectionPrefixes =
    [
        // Français
        "filmographie", "theatre", "discographie", "bibliographie", "distinction", "recompense", "nomination",
        "notes", "reference", "voir aussi", "liens externes", "doublage", "voix francaise", "publication",
        "oeuvre", "œuvre", "clip", "videographie", "jeux video", "television", "cinema", "spectacle", "box-office",
        "articles connexes", "source", "prix",
        // Anglais
        "filmography", "discography", "bibliography", "award", "accolade", "see also", "external link",
        "further reading", "works", "selected works", "stage", "film", "videography", "honours", "honors",
        "citations", "footnotes",
        // Allemand / espagnol / italien / portugais / néerlandais
        "filmografie", "auszeichnung", "einzelnachweise", "weblinks", "literatur", "filmografia", "premios",
        "referencias", "enlaces externos", "vease tambien", "premi e", "riconosciment", "note", "voci correlate", "collegamenti esterni",
        "altri progetti", "ligacoes externas", "externe links", "prijzen"
    ];

    private readonly IHttpClientFactory _httpClientFactory;

    public WikiClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>Recherche l'entité Wikidata ayant l'identifiant IMDb donné (propriété P345).</summary>
    public async Task<string?> FindWikidataIdByImdbAsync(string imdbId, CancellationToken ct)
    {
        var url = "https://www.wikidata.org/w/api.php?action=query&list=search&format=json&srlimit=2&srsearch="
                  + Uri.EscapeDataString($"haswbstatement:P345={imdbId}");
        return await SearchSingleAsync(url, ct).ConfigureAwait(false);
    }

    /// <summary>Recherche l'entité Wikidata ayant l'identifiant de personne TMDb donné (propriété P4985).</summary>
    public async Task<string?> FindWikidataIdByTmdbAsync(string tmdbId, CancellationToken ct)
    {
        var url = "https://www.wikidata.org/w/api.php?action=query&list=search&format=json&srlimit=2&srsearch="
                  + Uri.EscapeDataString($"haswbstatement:P4985={tmdbId}");
        return await SearchSingleAsync(url, ct).ConfigureAwait(false);
    }

    /// <summary>Lit une entité Wikidata.</summary>
    public async Task<WikidataPerson?> GetEntityAsync(string qid, CancellationToken ct)
    {
        if (!QidRegex().IsMatch(qid))
        {
            return null;
        }

        using var doc = await GetAsync($"https://www.wikidata.org/wiki/Special:EntityData/{qid}.json", ct).ConfigureAwait(false);
        if (doc is null
            || !doc.RootElement.TryGetProperty("entities", out var entities))
        {
            return null;
        }

        // L'entité peut avoir été redirigée : on prend la première.
        var entity = entities.EnumerateObject().Select(p => p.Value).FirstOrDefault();
        if (entity.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var claims = entity.TryGetProperty("claims", out var c) ? c : default;
        var person = new WikidataPerson
        {
            Id = entity.Str("id") ?? qid,
            CommonsImage = ClaimString(claims, "P18"),
            Birthday = ClaimTime(claims, "P569"),
            Deathday = ClaimTime(claims, "P570"),
            BirthPlaceId = ClaimEntityId(claims, "P19"),
            ImdbId = ClaimString(claims, "P345"),
            TmdbId = ClaimString(claims, "P4985")
        };

        if (entity.TryGetProperty("sitelinks", out var sitelinks))
        {
            foreach (var link in sitelinks.EnumerateObject())
            {
                // On ne garde que les Wikipedia (xxwiki), pas wikiquote, wikisource, commonswiki...
                var key = link.Name;
                if (key.EndsWith("wiki", StringComparison.Ordinal)
                    && key != "commonswiki" && key != "specieswiki" && key != "metawiki"
                    && link.Value.Str("title") is { } title)
                {
                    person.WikipediaTitles[key[..^4].Replace('_', '-')] = title;
                }
            }
        }

        return person;
    }

    /// <summary>Renvoie le libellé d'une entité (ex: lieu de naissance) dans la langue demandée.</summary>
    public async Task<string?> GetLabelAsync(string qid, string language, CancellationToken ct)
    {
        if (!QidRegex().IsMatch(qid))
        {
            return null;
        }

        var url = $"https://www.wikidata.org/w/api.php?action=wbgetentities&format=json&props=labels&ids={qid}&languages={Uri.EscapeDataString(language)}|en&languagefallback=1";
        using var doc = await GetAsync(url, ct).ConfigureAwait(false);
        if (doc is null
            || !doc.RootElement.TryGetProperty("entities", out var entities)
            || !entities.TryGetProperty(qid, out var entity)
            || !entity.TryGetProperty("labels", out var labels))
        {
            return null;
        }

        foreach (var lang in new[] { language, "en" })
        {
            if (labels.TryGetProperty(lang, out var label) && label.Str("value") is { } value)
            {
                return value;
            }
        }

        return null;
    }

    /// <summary>
    /// Récupère le texte de l'article Wikipedia : introduction et, si demandé, les sections biographiques
    /// (en excluant filmographies, distinctions, références...).
    /// </summary>
    public async Task<string?> GetBiographyAsync(string language, string title, bool includeSections, int maxLength, CancellationToken ct)
    {
        var url = $"https://{Uri.EscapeDataString(language)}.wikipedia.org/w/api.php?action=query&prop=extracts&explaintext=1"
                  + "&exsectionformat=wiki&redirects=1&format=json&formatversion=2"
                  + (includeSections ? string.Empty : "&exintro=1")
                  + "&titles=" + Uri.EscapeDataString(title);

        using var doc = await GetAsync(url, ct).ConfigureAwait(false);
        if (doc is null
            || !doc.RootElement.TryGetProperty("query", out var query)
            || !query.TryGetProperty("pages", out var pages)
            || pages.GetArrayLength() == 0)
        {
            return null;
        }

        var extract = pages[0].Str("extract");
        if (string.IsNullOrWhiteSpace(extract))
        {
            return null;
        }

        return CleanExtract(extract, maxLength);
    }

    /// <summary>
    /// Nettoie le texte brut : retire les sections exclues, les lignes vides multiples et tronque proprement.
    /// </summary>
    internal static string CleanExtract(string extract, int maxLength)
    {
        var output = new List<string>();
        int? skipLevel = null;
        string? pendingHeading = null;

        foreach (var rawLine in extract.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n'))
        {
            var line = rawLine.Trim();
            var heading = HeadingRegex().Match(line);
            if (heading.Success)
            {
                var level = heading.Groups[1].Value.Length;
                var text = heading.Groups[2].Value.Trim();

                if (skipLevel.HasValue && level > skipLevel.Value)
                {
                    continue; // Sous-section d'une section exclue.
                }

                skipLevel = IsExcluded(text) ? level : null;
                pendingHeading = skipLevel.HasValue ? null : text;
                continue;
            }

            if (skipLevel.HasValue || line.Length == 0)
            {
                continue;
            }

            if (pendingHeading is not null)
            {
                output.Add(pendingHeading.ToUpper(CultureInfo.CurrentCulture));
                pendingHeading = null;
            }

            // Artefacts laissés par les modèles retirés (prononciation, références) : "( )", " ,", doubles espaces.
            line = EmptyParenRegex().Replace(line, string.Empty);
            line = SpaceBeforePunctRegex().Replace(line, "$1");
            line = MultiSpaceRegex().Replace(line, " ");
            output.Add(line);
        }

        // Assemble les paragraphes sans couper au milieu d'un paragraphe.
        var sb = new StringBuilder();
        foreach (var paragraph in output)
        {
            var addition = (sb.Length > 0 ? "\n\n" : string.Empty) + paragraph;
            if (maxLength > 0 && sb.Length + addition.Length > maxLength)
            {
                break;
            }

            sb.Append(addition);
        }

        var result = sb.ToString().Trim();
        return result;
    }

    private static bool IsExcluded(string heading)
    {
        var normalized = TmdbClient.Normalize(heading);
        return ExcludedSectionPrefixes.Any(p => normalized.StartsWith(p, StringComparison.Ordinal));
    }

    private async Task<string?> SearchSingleAsync(string url, CancellationToken ct)
    {
        using var doc = await GetAsync(url, ct).ConfigureAwait(false);
        if (doc is not null
            && doc.RootElement.TryGetProperty("query", out var query)
            && query.TryGetProperty("search", out var search)
            && search.GetArrayLength() == 1)
        {
            return search[0].Str("title");
        }

        return null;
    }

    private async Task<JsonDocument?> GetAsync(string url, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("User-Agent", HttpJson.UserAgent);
        request.Headers.TryAddWithoutValidation("Accept", "application/json");
        return await HttpJson.GetJsonAsync(client, request, ct).ConfigureAwait(false);
    }

    private static JsonElement? FirstClaimValue(JsonElement claims, string property)
    {
        if (claims.ValueKind != JsonValueKind.Object
            || !claims.TryGetProperty(property, out var list)
            || list.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        // Préfère le rang "preferred", sinon le premier "normal".
        var ordered = list.EnumerateArray()
            .Where(x => x.Str("rank") != "deprecated")
            .OrderByDescending(x => x.Str("rank") == "preferred");
        foreach (var claim in ordered)
        {
            if (claim.TryGetProperty("mainsnak", out var snak)
                && snak.TryGetProperty("datavalue", out var dv)
                && dv.TryGetProperty("value", out var value))
            {
                return value;
            }
        }

        return null;
    }

    private static string? ClaimString(JsonElement claims, string property)
    {
        var value = FirstClaimValue(claims, property);
        return value is { ValueKind: JsonValueKind.String } v ? v.GetString() : null;
    }

    private static string? ClaimEntityId(JsonElement claims, string property)
    {
        var value = FirstClaimValue(claims, property);
        return value is { ValueKind: JsonValueKind.Object } v ? v.Str("id") : null;
    }

    private static DateTime? ClaimTime(JsonElement claims, string property)
    {
        var value = FirstClaimValue(claims, property);
        if (value is not { ValueKind: JsonValueKind.Object } v)
        {
            return null;
        }

        // Précision 11 = jour. On ignore les dates moins précises (année seule...).
        if (!v.TryGetProperty("precision", out var precision) || precision.GetInt32() < 11)
        {
            return null;
        }

        var time = v.Str("time"); // ex: "+1972-06-19T00:00:00Z"
        if (time is null || time.Length < 11 || time[0] != '+')
        {
            return null;
        }

        return DateTime.TryParseExact(time.Substring(1, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)
            ? DateTime.SpecifyKind(d, DateTimeKind.Utc)
            : null;
    }

    [GeneratedRegex("^Q[0-9]+$")]
    private static partial Regex QidRegex();

    [GeneratedRegex("^(={2,6})\\s*(.*?)\\s*\\1$")]
    private static partial Regex HeadingRegex();

    [GeneratedRegex("\\s*\\(\\s*[,;]?\\s*\\)")]
    private static partial Regex EmptyParenRegex();

    [GeneratedRegex("\\s+([,.])")]
    private static partial Regex SpaceBeforePunctRegex();

    [GeneratedRegex("[ \\t]{2,}")]
    private static partial Regex MultiSpaceRegex();
}
