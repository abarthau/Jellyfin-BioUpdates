# Développement

## Prérequis

- [SDK .NET 10](https://dotnet.microsoft.com/download)
- PowerShell (Windows PowerShell 5.1 ou PowerShell 7) pour `build.ps1`
- Un serveur Jellyfin 12.x pour tester

## Compiler

```powershell
dotnet build src/Jellyfin.Plugin.BioUpdates -c Release
```

Pour produire l'archive installable `artifacts/bio-updates_<version>.zip` (DLL + `meta.json`) :

```powershell
./build.ps1 -Version 1.0.1.0 -SkipManifest
```

Sans `-SkipManifest`, le script ajoute aussi la version à `manifest.json` (somme MD5, URL de téléchargement, date).

## Tester sur un serveur local

1. `./build.ps1 -Version 1.0.0.1 -SkipManifest`
2. Arrêtez Jellyfin.
3. Décompressez l'archive dans `plugins/Bio Updates_1.0.0.1/` (supprimez l'ancienne version).
4. Redémarrez Jellyfin, puis lancez la tâche en **mode simulation**.

## Publier une version

Tout est automatisé par GitHub Actions (`.github/workflows/release.yml`) :

```powershell
git tag -a v1.0.1.0 -m "Description des changements (deviendra le changelog)"
git push origin v1.0.1.0
```

Le workflow :
1. compile le plugin ;
2. crée l'archive `bio-updates_1.0.1.0.zip` ;
3. publie la **release GitHub** avec l'archive ;
4. ajoute la version à `manifest.json` (avec le message de l'étiquette comme changelog), puis pousse ce changement sur `main`.

Les serveurs qui ont ajouté le dépôt voient alors la nouvelle version dans leur catalogue.

> Numérotation : `MAJEUR.MINEUR.CORRECTIF.0`. Une étiquette à 3 chiffres (`v1.0.1`) est complétée automatiquement en `1.0.1.0`.

## Architecture du code

```
src/Jellyfin.Plugin.BioUpdates/
├── Plugin.cs                      Point d'entrée, page de configuration
├── PluginServiceRegistrator.cs    Enregistrement des services (injection de dépendances)
├── PluginInfo.cs                  Dépôt GitHub (User-Agent)
├── Configuration/
│   └── PluginConfiguration.cs     Tous les réglages
├── Services/
│   ├── TmdbClient.cs              API TMDb v3 : personne, photos, recherche, /find IMDb
│   ├── WikiClient.cs              Wikidata (entité, recherche par P345/P4985, libellés)
│   │                              et Wikipedia (extraction et nettoyage de l'article)
│   ├── PersonUpdater.cs           Logique de décision et d'écriture pour une personne
│   ├── UpdateStateStore.cs        Historique person-state.json
│   └── HttpJson.cs                HTTP + nouvelles tentatives (429 / 5xx)
├── Tasks/
│   └── UpdatePeopleTask.cs        Tâche planifiée : parcours, parallélisme, statistiques
└── Web/
    └── configPage.html            Page de configuration (ressource intégrée)
```

### API externes utilisées

| Service | Points d'accès |
|---|---|
| TMDb | `/3/person/{id}?append_to_response=images,external_ids`, `/3/find/{imdb}`, `/3/search/person` |
| Wikidata | `Special:EntityData/{Q}.json`, `w/api.php?action=query&list=search&srsearch=haswbstatement:…`, `action=wbgetentities` |
| Wikipedia | `w/api.php?action=query&prop=extracts&explaintext=1&exsectionformat=wiki` |
| Commons | `Special:FilePath/{fichier}?width=1200` |

## Wiki

Les sources du wiki sont dans le dossier `wiki/` du dépôt. Pour publier les modifications :

```powershell
./publish-wiki.ps1
```

## Contribuer

Les *pull requests* sont bienvenues, en particulier pour :
- les listes de sections exclues dans d'autres langues (`WikiClient.ExcludedSectionPrefixes`) ;
- d'autres sources de photos ou de biographies.

Licence du code : **GNU GPL v3**.
