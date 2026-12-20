# Installation

## Méthode 1 : depuis le catalogue (recommandée)

C'est la méthode à privilégier : Jellyfin vous signalera ensuite les nouvelles versions.

1. Ouvrez **Tableau de bord → Plugins → Dépôts** (*Repositories*).
2. Cliquez sur **+** et renseignez :
   - **Nom** : `Bio Updates`
   - **URL** :
     ```
     https://raw.githubusercontent.com/abarthau/Jellyfin-BioUpdates/main/manifest.json
     ```
3. Enregistrez, puis allez dans l'onglet **Catalogue**.
4. Dans la catégorie **Métadonnées**, choisissez **Bio Updates** puis **Installer**.
5. **Redémarrez Jellyfin** (Tableau de bord → Redémarrer).

Après le redémarrage, le plugin apparaît dans **Plugins → Mes plugins** avec le statut *Actif*.

## Méthode 2 : installation manuelle

Utile si le serveur n'a pas accès à GitHub, ou pour tester une version précise.

1. Téléchargez `bio-updates_<version>.zip` depuis la page des [Releases](https://github.com/abarthau/Jellyfin-BioUpdates/releases).
2. Arrêtez Jellyfin.
3. Dans le dossier `plugins` de Jellyfin, créez un dossier `Bio Updates_<version>` (ex. `Bio Updates_1.0.0.0`) et décompressez-y l'archive. Il doit contenir `Jellyfin.Plugin.BioUpdates.dll` et `meta.json`.

   | Système | Dossier `plugins` habituel |
   |---|---|
   | Windows | `C:\ProgramData\Jellyfin\Server\plugins\` |
   | Linux (paquet) | `/var/lib/jellyfin/plugins/` |
   | Docker | `/config/plugins/` (dans le volume de configuration) |
   | macOS | `~/.local/share/jellyfin/plugins/` |

4. Redémarrez Jellyfin.

## Mise à jour du plugin

- **Via le catalogue** : Jellyfin propose la nouvelle version dans *Mes plugins* (ou l'installe tout seul si la mise à jour automatique des plugins est activée). Redémarrez ensuite.
- **Manuellement** : supprimez l'ancien dossier `Bio Updates_<ancienne version>`, puis suivez la méthode 2.

Votre configuration et l'historique des mises à jour sont conservés.

## Désinstallation

**Plugins → Mes plugins → Bio Updates → Désinstaller**, puis redémarrez.
Les photos et biographies déjà enregistrées restent dans votre bibliothèque.

## Étape suivante

➡️ [[Configuration]]
