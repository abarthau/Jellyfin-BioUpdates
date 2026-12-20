using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.BioUpdates.Services;

/// <summary>
/// État mémorisé pour une personne.
/// </summary>
public sealed class PersonState
{
    /// <summary>Date de la dernière mise à jour complète.</summary>
    public DateTime? LastUpdatedUtc { get; set; }

    /// <summary>Date de la dernière vérification (même sans résultat).</summary>
    public DateTime? LastCheckedUtc { get; set; }

    /// <summary>URL source de la photo actuellement enregistrée.</summary>
    public string? ImageSource { get; set; }

    /// <summary>Source de la biographie actuelle.</summary>
    public string? BiographySource { get; set; }
}

/// <summary>
/// Stocke l'historique des mises à jour (fichier JSON dans le dossier de données du plugin).
/// </summary>
public sealed class UpdateStateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private readonly ILogger<UpdateStateStore> _logger;
    private readonly object _lock = new();
    private Dictionary<Guid, PersonState>? _states;

    public UpdateStateStore(ILogger<UpdateStateStore> logger)
    {
        _logger = logger;
    }

    private static string FilePath
    {
        get
        {
            var folder = Plugin.Instance?.DataFolderPath
                         ?? Path.Combine(AppContext.BaseDirectory, "BioUpdates");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "person-state.json");
        }
    }

    public PersonState Get(Guid personId)
    {
        lock (_lock)
        {
            var states = Load();
            if (!states.TryGetValue(personId, out var state))
            {
                state = new PersonState();
                states[personId] = state;
            }

            return state;
        }
    }

    public void Save()
    {
        lock (_lock)
        {
            if (_states is null)
            {
                return;
            }

            try
            {
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(_states, JsonOptions));
                File.Move(tmp, FilePath, true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Impossible d'enregistrer l'état du plugin Bio Updates");
            }
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _states = new Dictionary<Guid, PersonState>();
            Save();
        }
    }

    private Dictionary<Guid, PersonState> Load()
    {
        if (_states is not null)
        {
            return _states;
        }

        try
        {
            if (File.Exists(FilePath))
            {
                _states = JsonSerializer.Deserialize<Dictionary<Guid, PersonState>>(File.ReadAllText(FilePath), JsonOptions);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Fichier d'état illisible, il sera recréé");
        }

        _states ??= new Dictionary<Guid, PersonState>();
        return _states;
    }
}
