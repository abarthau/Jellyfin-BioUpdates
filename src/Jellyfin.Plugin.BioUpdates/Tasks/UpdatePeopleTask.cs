using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.BioUpdates.Configuration;
using Jellyfin.Plugin.BioUpdates.Services;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.BioUpdates.Tasks;

/// <summary>
/// Tâche planifiée : complète et rafraîchit photos et biographies des acteurs.
/// </summary>
public class UpdatePeopleTask : IScheduledTask
{
    private readonly ILibraryManager _libraryManager;
    private readonly IServerConfigurationManager _serverConfig;
    private readonly PersonUpdater _updater;
    private readonly UpdateStateStore _store;
    private readonly ILogger<UpdatePeopleTask> _logger;

    public UpdatePeopleTask(
        ILibraryManager libraryManager,
        IServerConfigurationManager serverConfig,
        PersonUpdater updater,
        UpdateStateStore store,
        ILogger<UpdatePeopleTask> logger)
    {
        _libraryManager = libraryManager;
        _serverConfig = serverConfig;
        _updater = updater;
        _store = store;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "Mettre à jour les photos et biographies des acteurs";

    /// <inheritdoc />
    public string Key => "BioUpdatesUpdatePeople";

    /// <inheritdoc />
    public string Description =>
        "Recherche les photos et biographies manquantes des acteurs et rafraîchit celles qui n'ont pas été mises à jour depuis plus d'un an.";

    /// <inheritdoc />
    public string Category => "Bio Updates";

    /// <inheritdoc />
    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        var config = Plugin.Instance?.Configuration ?? new PluginConfiguration();
        var settings = BuildSettings(config);

        if (string.IsNullOrWhiteSpace(config.TmdbApiKey))
        {
            _logger.LogWarning("Bio Updates : aucune clé API TMDb configurée, seules Wikipedia/Wikidata seront utilisées (les personnes sans identifiant IMDb ne pourront pas être trouvées)");
        }

        var people = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = [BaseItemKind.Person]
            })
            .OfType<Person>()
            .ToList();

        _logger.LogInformation("Bio Updates : {Count} personnes à examiner (langue {Language})", people.Count, settings.Language);

        var total = people.Count;
        var processed = 0;
        var changed = 0;
        var stats = new Dictionary<PersonUpdateResult, int>();
        var statsLock = new object();
        var limit = config.MaxPersonsPerRun > 0 ? config.MaxPersonsPerRun : int.MaxValue;
        var queried = 0;

        await Parallel.ForEachAsync(
                people,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = Math.Clamp(config.MaxParallelism, 1, 8),
                    CancellationToken = cancellationToken
                },
                async (person, ct) =>
                {
                    PersonUpdateResult result;
                    if (Volatile.Read(ref queried) >= limit)
                    {
                        result = PersonUpdateResult.Skipped;
                    }
                    else
                    {
                        try
                        {
                            result = await _updater.ProcessAsync(person, settings, ct).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Bio Updates : erreur pour {Name}", person.Name);
                            result = PersonUpdateResult.Error;
                        }

                        if (result != PersonUpdateResult.Skipped)
                        {
                            Interlocked.Increment(ref queried);
                        }
                    }

                    lock (statsLock)
                    {
                        foreach (var flag in Enum.GetValues<PersonUpdateResult>().Where(f => f != PersonUpdateResult.None && result.HasFlag(f)))
                        {
                            stats[flag] = stats.GetValueOrDefault(flag) + 1;
                        }

                        if ((result & (PersonUpdateResult.Biography | PersonUpdateResult.Image | PersonUpdateResult.BirthDeath)) != 0)
                        {
                            changed++;
                        }

                        processed++;
                        if (processed % 250 == 0)
                        {
                            _store.Save();
                        }

                        progress.Report(100.0 * processed / Math.Max(1, total));
                    }
                })
            .ConfigureAwait(false);

        _store.Save();

        _logger.LogInformation(
            "Bio Updates terminé : {Changed} personnes modifiées — biographies {Bio}, photos {Img}, dates/lieux {Birth}, introuvables {NotFound}, erreurs {Errors}, ignorées {Skipped}",
            changed,
            stats.GetValueOrDefault(PersonUpdateResult.Biography),
            stats.GetValueOrDefault(PersonUpdateResult.Image),
            stats.GetValueOrDefault(PersonUpdateResult.BirthDeath),
            stats.GetValueOrDefault(PersonUpdateResult.NotFound),
            stats.GetValueOrDefault(PersonUpdateResult.Error),
            stats.GetValueOrDefault(PersonUpdateResult.Skipped));
    }

    /// <inheritdoc />
    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        // Chaque semaine, le dimanche à 3h du matin.
        return
        [
            new TaskTriggerInfo
            {
                Type = TaskTriggerInfoType.WeeklyTrigger,
                DayOfWeek = DayOfWeek.Sunday,
                TimeOfDayTicks = TimeSpan.FromHours(3).Ticks
            }
        ];
    }

    private RunSettings BuildSettings(PluginConfiguration config)
    {
        var language = config.PreferredLanguage?.Trim();
        if (string.IsNullOrEmpty(language))
        {
            language = _serverConfig.Configuration.PreferredMetadataLanguage;
        }

        if (string.IsNullOrEmpty(language))
        {
            language = "en";
        }

        // "fr-FR" -> "fr"
        var twoLetter = language.Split('-', '_')[0].ToLowerInvariant();
        var parts = language.Split('-', '_');
        var country = parts.Length > 1 && parts[1].Length == 2
            ? parts[1].ToUpperInvariant()
            : twoLetter switch
            {
                "en" => "US",
                "ja" => "JP",
                "ko" => "KR",
                "zh" => "CN",
                "sv" => "SE",
                "da" => "DK",
                "cs" => "CZ",
                "el" => "GR",
                "uk" => "UA",
                _ => twoLetter.ToUpperInvariant()
            };

        return new RunSettings
        {
            Config = config,
            Language = twoLetter,
            TmdbLanguage = $"{twoLetter}-{country}"
        };
    }
}
