using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.BioUpdates.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.BioUpdates.Services;

/// <summary>
/// Résultat du traitement d'une personne.
/// </summary>
[Flags]
public enum PersonUpdateResult
{
    None = 0,
    Skipped = 1,
    Biography = 2,
    Image = 4,
    BirthDeath = 8,
    NotFound = 16,
    Error = 32
}

/// <summary>
/// Paramètres résolus pour une exécution.
/// </summary>
public sealed class RunSettings
{
    public required PluginConfiguration Config { get; init; }

    /// <summary>Code langue à deux lettres (ex: "fr").</summary>
    public required string Language { get; init; }

    /// <summary>Langue au format TMDb (ex: "fr-FR").</summary>
    public required string TmdbLanguage { get; init; }
}

/// <summary>
/// Met à jour la photo, la biographie et les dates d'une personne.
/// </summary>
public sealed class PersonUpdater
{
    /// <summary>Si une recherche n'a rien donné, on ne réessaie pas avant ce délai.</summary>
    private static readonly TimeSpan RetryMissingAfter = TimeSpan.FromDays(30);

    private readonly TmdbClient _tmdb;
    private readonly WikiClient _wiki;
    private readonly UpdateStateStore _store;
    private readonly IProviderManager _providerManager;
    private readonly ILogger<PersonUpdater> _logger;

    public PersonUpdater(
        TmdbClient tmdb,
        WikiClient wiki,
        UpdateStateStore store,
        IProviderManager providerManager,
        ILogger<PersonUpdater> logger)
    {
        _tmdb = tmdb;
        _wiki = wiki;
        _store = store;
        _providerManager = providerManager;
        _logger = logger;
    }

    public async Task<PersonUpdateResult> ProcessAsync(Person person, RunSettings settings, CancellationToken ct)
    {
        var config = settings.Config;
        if (person.IsLocked)
        {
            return PersonUpdateResult.Skipped;
        }

        var state = _store.Get(person.Id);
        var now = DateTime.UtcNow;

        var lockedFields = person.LockedFields ?? [];
        var canEditBio = config.UpdateBiographies && !lockedFields.Contains(MetadataField.Overview);
        var canEditImage = config.UpdateImages;
        var canEditBirth = config.UpdateBirthDeath;

        var missingBio = canEditBio && string.IsNullOrWhiteSpace(person.Overview);
        var missingImage = canEditImage && !person.HasImage(ImageType.Primary, 0);
        var missingBirth = canEditBirth && person.PremiereDate is null;

        var lastUpdate = state.LastUpdatedUtc ?? (person.DateLastRefreshed > DateTime.MinValue ? person.DateLastRefreshed : (DateTime?)null);
        var outdated = lastUpdate is null || now - lastUpdate.Value > TimeSpan.FromDays(Math.Max(1, config.RefreshAfterDays));

        var hasMissing = missingBio || missingImage || missingBirth;
        if (!outdated && !hasMissing)
        {
            return PersonUpdateResult.Skipped;
        }

        // Évite d'interroger les API à chaque exécution pour une personne introuvable.
        if (!outdated && state.LastCheckedUtc is { } checkedAt && now - checkedAt < RetryMissingAfter)
        {
            return PersonUpdateResult.Skipped;
        }

        var data = await CollectAsync(person, settings, ct).ConfigureAwait(false);
        state.LastCheckedUtc = now;

        if (data is null)
        {
            return PersonUpdateResult.NotFound;
        }

        var result = PersonUpdateResult.None;
        var updateType = ItemUpdateType.None;

        // ---------- Identifiants ----------
        if (data.TmdbId is { } tmdbId && string.IsNullOrEmpty(person.GetProviderId(MetadataProvider.Tmdb)))
        {
            person.SetProviderId(MetadataProvider.Tmdb, tmdbId.ToString(CultureInfo.InvariantCulture));
            updateType |= ItemUpdateType.MetadataEdit;
        }

        if (!string.IsNullOrEmpty(data.ImdbId) && string.IsNullOrEmpty(person.GetProviderId(MetadataProvider.Imdb)))
        {
            person.SetProviderId(MetadataProvider.Imdb, data.ImdbId);
            updateType |= ItemUpdateType.MetadataEdit;
        }

        // ---------- Biographie ----------
        if (canEditBio && (missingBio || outdated) && data.Biography is { } bio)
        {
            var current = person.Overview ?? string.Empty;
            var shouldReplace = missingBio
                                || (!string.Equals(current.Trim(), bio.Text.Trim(), StringComparison.Ordinal)
                                    && (!config.OnlyReplaceWithLongerBio || bio.Text.Length > current.Length));
            if (shouldReplace)
            {
                _logger.LogInformation(
                    "{Name} : biographie mise à jour depuis {Source} ({Old} → {New} caractères)",
                    person.Name,
                    bio.Source,
                    current.Length,
                    bio.Text.Length);
                person.Overview = bio.Text;
                state.BiographySource = bio.Source;
                updateType |= ItemUpdateType.MetadataEdit;
                result |= PersonUpdateResult.Biography;
            }
        }

        // ---------- Naissance / décès ----------
        if (canEditBirth)
        {
            if (data.Birthday is { } birth && (person.PremiereDate is null || (outdated && person.PremiereDate.Value.Date != birth.Date)))
            {
                person.PremiereDate = birth;
                person.ProductionYear = birth.Year;
                updateType |= ItemUpdateType.MetadataEdit;
                result |= PersonUpdateResult.BirthDeath;
            }

            if (data.Deathday is { } death && person.EndDate?.Date != death.Date)
            {
                person.EndDate = death;
                updateType |= ItemUpdateType.MetadataEdit;
                result |= PersonUpdateResult.BirthDeath;
            }

            var locations = person.ProductionLocations ?? [];
            if (!string.IsNullOrWhiteSpace(data.BirthPlace)
                && !lockedFields.Contains(MetadataField.ProductionLocations)
                && (locations.Length == 0 || (outdated && !locations.Contains(data.BirthPlace))))
            {
                person.ProductionLocations = [data.BirthPlace];
                updateType |= ItemUpdateType.MetadataEdit;
                result |= PersonUpdateResult.BirthDeath;
            }
        }

        // ---------- Photo ----------
        if (canEditImage
            && (missingImage || (outdated && config.ReplaceExistingImages))
            && data.ImageUrl is { } imageUrl
            && !(person.HasImage(ImageType.Primary, 0) && string.Equals(state.ImageSource, imageUrl, StringComparison.Ordinal)))
        {
            if (config.DryRun)
            {
                _logger.LogInformation("[Simulation] {Name} : nouvelle photo {Url}", person.Name, imageUrl);
                result |= PersonUpdateResult.Image;
            }
            else
            {
                try
                {
                    await _providerManager.SaveImage(person, imageUrl, ImageType.Primary, null, ct).ConfigureAwait(false);
                    state.ImageSource = imageUrl;
                    updateType |= ItemUpdateType.ImageUpdate;
                    result |= PersonUpdateResult.Image;
                    _logger.LogInformation("{Name} : photo mise à jour ({Url})", person.Name, imageUrl);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "{Name} : échec du téléchargement de la photo {Url}", person.Name, imageUrl);
                }
            }
        }

        if (updateType != ItemUpdateType.None)
        {
            if (config.DryRun)
            {
                _logger.LogInformation("[Simulation] {Name} : modifications {Result} non enregistrées", person.Name, result);
                return result;
            }

            await person.UpdateToRepositoryAsync(updateType, ct).ConfigureAwait(false);
        }

        if (!config.DryRun)
        {
            state.LastUpdatedUtc = now;
        }

        return result;
    }

    private async Task<CollectedData?> CollectAsync(Person person, RunSettings settings, CancellationToken ct)
    {
        var config = settings.Config;
        var hasTmdbKey = !string.IsNullOrWhiteSpace(config.TmdbApiKey);
        var apiKey = config.TmdbApiKey.Trim();
        var imdbId = person.GetProviderId(MetadataProvider.Imdb);

        // ---------- Identification TMDb ----------
        int? tmdbId = int.TryParse(person.GetProviderId(MetadataProvider.Tmdb), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;

        TmdbPerson? tmdb = null;
        TmdbPerson? tmdbEnglish = null;
        if (hasTmdbKey)
        {
            if (tmdbId is null && !string.IsNullOrEmpty(imdbId))
            {
                tmdbId = await _tmdb.FindByImdbAsync(imdbId, apiKey, ct).ConfigureAwait(false);
            }

            if (tmdbId is null && config.AllowNameSearch && !string.IsNullOrWhiteSpace(person.Name))
            {
                tmdbId = await _tmdb.SearchByNameAsync(person.Name, apiKey, ct).ConfigureAwait(false);
            }

            if (tmdbId is not null)
            {
                tmdb = await _tmdb.GetPersonAsync(tmdbId.Value, settings.TmdbLanguage, true, apiKey, ct).ConfigureAwait(false);
                if (tmdb is not null
                    && config.FallbackToEnglish
                    && !settings.Language.Equals("en", StringComparison.OrdinalIgnoreCase))
                {
                    tmdbEnglish = await _tmdb.GetPersonAsync(tmdbId.Value, "en-US", false, apiKey, ct).ConfigureAwait(false);
                }
            }
        }

        imdbId ??= tmdb?.ImdbId;

        // ---------- Wikidata / Wikipedia ----------
        WikidataPerson? wikidata = null;
        if (config.UseWikipedia || config.UpdateImages || config.UpdateBirthDeath)
        {
            var qid = tmdb?.WikidataId;
            if (qid is null && tmdbId is not null)
            {
                qid = await _wiki.FindWikidataIdByTmdbAsync(tmdbId.Value.ToString(CultureInfo.InvariantCulture), ct).ConfigureAwait(false);
            }

            if (qid is null && !string.IsNullOrEmpty(imdbId))
            {
                qid = await _wiki.FindWikidataIdByImdbAsync(imdbId, ct).ConfigureAwait(false);
            }

            if (qid is not null)
            {
                wikidata = await _wiki.GetEntityAsync(qid, ct).ConfigureAwait(false);
            }
        }

        if (tmdb is null && wikidata is null)
        {
            _logger.LogDebug("{Name} : aucune correspondance TMDb/Wikidata", person.Name);
            return null;
        }

        imdbId ??= wikidata?.ImdbId;
        if (tmdbId is null && int.TryParse(wikidata?.TmdbId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var wdTmdb))
        {
            tmdbId = wdTmdb;
        }

        // ---------- Biographie : on retient la plus complète dans la langue préférée ----------
        BiographyCandidate? biography = null;
        if (config.UpdateBiographies)
        {
            var preferred = new List<BiographyCandidate>();
            var english = new List<BiographyCandidate>();

            if (!string.IsNullOrWhiteSpace(tmdb?.Biography))
            {
                preferred.Add(new BiographyCandidate(tmdb.Biography!, "TMDb", false));
            }

            if (config.UseWikipedia && wikidata is not null)
            {
                if (wikidata.WikipediaTitles.TryGetValue(settings.Language, out var title))
                {
                    var text = await _wiki.GetBiographyAsync(settings.Language, title, config.IncludeWikipediaSections, config.MaxBiographyLength, ct).ConfigureAwait(false);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        preferred.Add(new BiographyCandidate(text, $"Wikipedia ({settings.Language})", true, title, settings.Language));
                    }
                }

                if (preferred.Count == 0
                    && config.FallbackToEnglish
                    && !settings.Language.Equals("en", StringComparison.OrdinalIgnoreCase)
                    && wikidata.WikipediaTitles.TryGetValue("en", out var enTitle))
                {
                    var text = await _wiki.GetBiographyAsync("en", enTitle, config.IncludeWikipediaSections, config.MaxBiographyLength, ct).ConfigureAwait(false);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        english.Add(new BiographyCandidate(text, "Wikipedia (en)", true, enTitle, "en"));
                    }
                }
            }

            if (preferred.Count == 0 && !string.IsNullOrWhiteSpace(tmdbEnglish?.Biography))
            {
                english.Add(new BiographyCandidate(tmdbEnglish.Biography!, "TMDb (en)", false));
            }

            var chosen = (preferred.Count > 0 ? preferred : english)
                .OrderByDescending(c => c.Text.Length)
                .FirstOrDefault();

            if (chosen is not null)
            {
                biography = chosen with { Text = Finalize(chosen, config) };
            }
        }

        // ---------- Lieu de naissance ----------
        var birthPlace = tmdb?.PlaceOfBirth;
        if (birthPlace is null && wikidata?.BirthPlaceId is { } placeId && config.UpdateBirthDeath)
        {
            birthPlace = await _wiki.GetLabelAsync(placeId, settings.Language, ct).ConfigureAwait(false);
        }

        return new CollectedData
        {
            TmdbId = tmdbId,
            ImdbId = imdbId,
            Biography = biography,
            Birthday = tmdb?.Birthday ?? wikidata?.Birthday,
            Deathday = tmdb?.Deathday ?? wikidata?.Deathday,
            BirthPlace = birthPlace,
            ImageUrl = tmdb?.BestProfileUrl ?? wikidata?.CommonsImageUrl
        };
    }

    private static string Finalize(BiographyCandidate candidate, PluginConfiguration config)
    {
        var text = candidate.Text.Trim();
        var max = config.MaxBiographyLength;
        if (max > 0 && text.Length > max)
        {
            // Coupe à la fin de la dernière phrase complète.
            var cut = text.LastIndexOfAny(['.', '!', '?'], max - 1);
            text = (cut > max / 2 ? text[..(cut + 1)] : text[..max]).TrimEnd();
        }

        if (config.AppendSourceAttribution)
        {
            var source = candidate.IsWikipedia && candidate.WikiTitle is not null
                ? $"Source : Wikipedia, « {candidate.WikiTitle} » (https://{candidate.WikiLanguage}.wikipedia.org/wiki/{Uri.EscapeDataString(candidate.WikiTitle.Replace(' ', '_'))}), texte sous licence CC BY-SA 4.0."
                : $"Source : {candidate.Source}.";
            text += "\n\n" + source;
        }

        return text;
    }

    private sealed record BiographyCandidate(
        string Text,
        string Source,
        bool IsWikipedia,
        string? WikiTitle = null,
        string? WikiLanguage = null);

    private sealed class CollectedData
    {
        public int? TmdbId { get; init; }

        public string? ImdbId { get; init; }

        public BiographyCandidate? Biography { get; init; }

        public DateTime? Birthday { get; init; }

        public DateTime? Deathday { get; init; }

        public string? BirthPlace { get; init; }

        public string? ImageUrl { get; init; }
    }
}
