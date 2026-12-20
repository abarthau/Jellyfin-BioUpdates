<p align="center">
  <img src="assets/logo.svg" alt="Logo Bio Updates" width="140">
</p>

<h1 align="center">Jellyfin Bio Updates</h1>

<p align="center">
  <a href="https://github.com/abarthau/Jellyfin-BioUpdates/releases/latest"><img alt="Release" src="https://img.shields.io/github/v/release/abarthau/Jellyfin-BioUpdates?label=version"></a>
  <img alt="Jellyfin 12.x" src="https://img.shields.io/badge/Jellyfin-12.x-aa5cc3">
  <a href="LICENSE"><img alt="Licence GPL v3" src="https://img.shields.io/github/license/abarthau/Jellyfin-BioUpdates"></a>
  <a href="https://github.com/abarthau/Jellyfin-BioUpdates/wiki"><img alt="Wiki" src="https://img.shields.io/badge/docs-wiki-00a4dc"></a>
</p>

Plugin Jellyfin qui **complète et met à jour les photos et biographies des acteurs** (et de toutes les personnes : réalisateurs, scénaristes…).

![Avant / après](assets/before-after.svg)

- 🔍 **Recherche les éléments manquants** : photo, biographie, date et lieu de naissance, date de décès.
- 🔄 **Rafraîchit les fiches existantes** qui n'ont pas été mises à jour depuis plus d'un an (durée réglable).
- 📖 **Biographies les plus complètes possibles** : le plugin compare la biographie TMDb et l'article Wikipedia complet (jeunesse, carrière, vie privée…) dans votre langue et garde la plus riche. Filmographies, distinctions, références et liens externes sont retirés.
- 🖼️ **Meilleure photo** : la photo de profil TMDb la mieux notée, sinon l'image Wikidata / Wikimedia Commons.
- 🔒 Respecte les verrous Jellyfin (fiche verrouillée, champ « Présentation » verrouillé).
- 🧪 Mode simulation pour voir ce qui serait modifié sans rien enregistrer.

Compatible **Jellyfin 12.x** (.NET 10). Documentation complète dans le **[wiki](https://github.com/abarthau/Jellyfin-BioUpdates/wiki)**.

![Fonctionnement](assets/how-it-works.svg)

## Installation

### Depuis le dépôt de plugins (recommandé)

1. Tableau de bord → **Plugins** → **Dépôts** → **+**
2. Nom : `Bio Updates` — URL :
   ```
   https://raw.githubusercontent.com/abarthau/Jellyfin-BioUpdates/main/manifest.json
   ```
3. Onglet **Catalogue** → **Bio Updates** → Installer, puis redémarrer Jellyfin.

### Manuellement

1. Télécharger `bio-updates_x.y.z.w.zip` depuis les [Releases](https://github.com/abarthau/Jellyfin-BioUpdates/releases).
2. Le décompresser dans un dossier `Bio Updates_x.y.z.w` du répertoire `plugins` de Jellyfin
   (ex. `C:\ProgramData\Jellyfin\Server\plugins\` ou `/var/lib/jellyfin/plugins/`).
3. Redémarrer Jellyfin.

## Configuration

Tableau de bord → Plugins → **Bio Updates**.

| Réglage | Défaut | Description |
|---|---|---|
| Clé API TMDb | — | Clé v3 ou jeton v4, gratuite sur [themoviedb.org](https://www.themoviedb.org/settings/api). Fortement recommandée. |
| Langue préférée | langue du serveur | `fr`, `en`, `de`, `fr-CA`… |
| Repli sur l'anglais | oui | Si rien n'existe dans la langue préférée. |
| Utiliser Wikipedia / tout l'article | oui / oui | Biographies longues et détaillées. |
| Rafraîchir après (jours) | 365 | Âge au-delà duquel une fiche est remise à jour. |
| Remplacer seulement par une bio plus longue | oui | Protège vos biographies plus complètes ou écrites à la main. |
| Longueur maximale | 12 000 | Coupée à la fin d'un paragraphe. 0 = illimitée. |
| Mention de la source | oui | Obligatoire pour les textes Wikipedia (CC BY-SA 4.0). |
| Personnes interrogées par exécution | 0 (illimité) | Utile pour étaler une première passe sur une grosse bibliothèque. |
| Parallélisme | 3 | 1 à 8. |
| Simulation | non | Journalise sans enregistrer. |

La tâche **« Mettre à jour les photos et biographies des acteurs »** (catégorie *Bio Updates*) s'exécute chaque dimanche à 3 h. On peut la lancer depuis la page du plugin ou depuis *Tableau de bord → Tâches planifiées*.

## Fonctionnement

Pour chaque personne de la bibliothèque :

1. Elle est ignorée si elle est verrouillée, ou si rien ne manque **et** qu'elle a été mise à jour il y a moins d'un an.
2. Identification : identifiant TMDb → identifiant IMDb → recherche par nom (correspondance exacte, sans homonyme). Puis Wikidata (via TMDb ou IMDb).
3. Collecte : biographie TMDb (langue préférée, puis anglais), article Wikipedia, dates et lieu de naissance, photos.
4. Mise à jour des champs manquants ou obsolètes, et mémorisation de la date dans `person-state.json` (dossier de données du plugin).
   Une personne introuvable n'est réinterrogée qu'au bout de 30 jours.

## Compilation

Prérequis : SDK .NET 10.

```powershell
./build.ps1 -Version 1.0.0.0 -SkipManifest
```

L'archive est créée dans `artifacts/`.

## Publier une version

Le workflow GitHub Actions compile à chaque push. Pour une release :

```powershell
git tag -a v1.0.0.0 -m "Première version"
git push origin v1.0.0.0
```

Le workflow crée la release GitHub avec le zip, puis met à jour `manifest.json` sur `main` (version, somme MD5, URL).

## Licence et crédits

Code sous licence GNU GPL v3 (voir [LICENSE](LICENSE)).
Données : [TMDb](https://www.themoviedb.org) (ce produit utilise l'API TMDb mais n'est ni approuvé ni certifié par TMDb), [Wikipedia](https://www.wikipedia.org) (textes CC BY-SA 4.0), [Wikidata](https://www.wikidata.org) (CC0), [Wikimedia Commons](https://commons.wikimedia.org).
