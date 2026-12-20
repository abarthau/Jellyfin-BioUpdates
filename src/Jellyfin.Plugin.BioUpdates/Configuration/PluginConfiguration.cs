using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.BioUpdates.Configuration;

/// <summary>
/// Configuration du plugin Bio Updates.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Clé API TMDb (v3) ou jeton de lecture v4 (Bearer).</summary>
    public string TmdbApiKey { get; set; } = string.Empty;

    /// <summary>Langue préférée (ex: "fr"). Vide = langue des métadonnées du serveur.</summary>
    public string PreferredLanguage { get; set; } = string.Empty;

    /// <summary>Utiliser l'anglais si aucune bio n'existe dans la langue préférée.</summary>
    public bool FallbackToEnglish { get; set; } = true;

    /// <summary>Nombre de jours après lesquels une fiche existante est considérée comme obsolète.</summary>
    public int RefreshAfterDays { get; set; } = 365;

    /// <summary>Mettre à jour les biographies.</summary>
    public bool UpdateBiographies { get; set; } = true;

    /// <summary>Mettre à jour les photos.</summary>
    public bool UpdateImages { get; set; } = true;

    /// <summary>Remplacer les photos existantes lorsque la fiche est obsolète.</summary>
    public bool ReplaceExistingImages { get; set; } = true;

    /// <summary>Compléter date/lieu de naissance et date de décès.</summary>
    public bool UpdateBirthDeath { get; set; } = true;

    /// <summary>Utiliser Wikipedia pour obtenir une biographie plus complète.</summary>
    public bool UseWikipedia { get; set; } = true;

    /// <summary>Inclure les sections de l'article Wikipedia (pas seulement l'introduction).</summary>
    public bool IncludeWikipediaSections { get; set; } = true;

    /// <summary>Longueur maximale de la biographie (caractères).</summary>
    public int MaxBiographyLength { get; set; } = 12000;

    /// <summary>Ne remplacer une bio existante que si la nouvelle est plus longue.</summary>
    public bool OnlyReplaceWithLongerBio { get; set; } = true;

    /// <summary>Ajouter la mention de la source (obligatoire pour Wikipedia, licence CC BY-SA).</summary>
    public bool AppendSourceAttribution { get; set; } = true;

    /// <summary>Autoriser la recherche par nom si la personne n'a pas d'identifiant TMDb/IMDb.</summary>
    public bool AllowNameSearch { get; set; } = true;

    /// <summary>Nombre maximal de personnes traitées par exécution (0 = illimité).</summary>
    public int MaxPersonsPerRun { get; set; } = 0;

    /// <summary>Nombre de traitements en parallèle.</summary>
    public int MaxParallelism { get; set; } = 3;

    /// <summary>Simulation : n'enregistre rien, journalise seulement.</summary>
    public bool DryRun { get; set; } = false;
}
