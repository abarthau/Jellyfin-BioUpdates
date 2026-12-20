# FAQ et dépannage

## Installation

### Le plugin n'apparaît pas dans le catalogue
- Vérifiez l'URL du dépôt : `https://raw.githubusercontent.com/abarthau/Jellyfin-BioUpdates/main/manifest.json`.
- Vérifiez que votre serveur est en **Jellyfin 12.x**. Le catalogue masque les plugins dont la version cible ne correspond pas.
- Vérifiez que le serveur a accès à `raw.githubusercontent.com` et `github.com`.

### Le plugin est marqué « Non pris en charge » ou « Erreur » après le redémarrage
- Il faut Jellyfin **12.0 ou plus récent**. Sur 10.x, le plugin ne peut pas se charger.
- Lors d'une installation manuelle, vérifiez que le dossier contient bien `Jellyfin.Plugin.BioUpdates.dll` **directement**, sans sous-dossier supplémentaire.
- Le journal de démarrage indique la cause exacte : cherchez `BioUpdates`.

## Résultats

### Beaucoup de personnes « introuvables »
- **Pas de clé TMDb ?** Sans clé, seules les personnes qui ont déjà un identifiant TMDb ou IMDb peuvent être trouvées (via Wikidata). Ajoutez une clé (voir [[Configuration]]).
- Les **homonymes** sans identifiant sont volontairement ignorés, pour ne pas associer la mauvaise personne. Ajoutez l'identifiant TMDb à la main dans *Modifier les métadonnées → Identifiants externes*, et la fiche sera traitée au passage suivant.
- Les personnes peu connues (figurants, membres d'équipe technique) n'ont souvent ni page TMDb détaillée ni article Wikipedia.

### La biographie est en anglais alors que je veux le français
Aucun texte français n'existait, ni sur TMDb ni sur Wikipedia, et l'option *Utiliser l'anglais* est cochée. Décochez-la si vous préférez une fiche vide à une bio en anglais. Au passage suivant après un an, la version française sera prise si elle existe entre-temps.

### Une biographie que j'avais écrite a été remplacée
Par défaut, une biographie n'est remplacée que par une **plus longue**. Pour qu'elle ne soit jamais modifiée, **verrouillez le champ *Présentation*** (*Modifier les métadonnées → Verrouiller les champs*) ou toute la fiche.

### La biographie est trop longue
Réduisez la **longueur maximale** (ex. `3000`) ou décochez **Inclure tout l'article** pour ne garder que l'introduction Wikipedia. Les fiches existantes seront raccourcies lors de leur prochaine revue si l'option *Ne remplacer que par une plus longue* est décochée. Pour l'appliquer tout de suite, voir *Tout reprendre à zéro* plus bas.

### La biographie se termine par « Source : … »
C'est l'attribution exigée par la licence de Wikipedia (CC BY-SA). Vous pouvez la désactiver dans la configuration, mais ce n'est pas recommandé pour les textes Wikipedia.

### La photo n'a pas changé
- Le cache du navigateur ou de l'application conserve l'ancienne image : rafraîchissez la page ou videz le cache.
- Par défaut, une photo existante n'est remplacée que lors de la revue annuelle, et seulement si la meilleure photo TMDb a changé.

### Une mauvaise personne a été associée
Rare : la recherche par nom n'accepte que les correspondances exactes et uniques. Corrigez l'identifiant TMDb ou IMDb de la fiche, puis :
- soit effacez la biographie et la photo, qui seront récupérées au passage suivant ;
- soit faites *Actualiser les métadonnées → Remplacer toutes les métadonnées*.

Vous pouvez aussi désactiver **Rechercher par nom** pour être encore plus prudent.

## Performances et réseau

### Erreurs « 429 Too Many Requests »
Le plugin attend et réessaie automatiquement (jusqu'à 3 tentatives). Si ces erreurs persistent, réduisez **Traitements en parallèle** à `1` ou `2`.

### La tâche est très longue
Le premier passage traite toutes les fiches incomplètes. Utilisez **Nombre maximal de personnes par exécution** pour l'étaler. Les passages suivants sont bien plus rapides, car la plupart des fiches sont à jour.

## Divers

### Tout reprendre à zéro
Arrêtez Jellyfin, supprimez le fichier `person-state.json` du dossier de données du plugin, puis redémarrez. Toutes les fiches seront considérées comme jamais revues par le plugin. Celles actualisées par Jellyfin il y a moins d'un an et complètes resteront ignorées.

### Activer les journaux détaillés
Ajoutez dans le fichier `logging.json` de Jellyfin (dossier `config`), dans `Serilog → MinimumLevel → Override` :
```json
"Jellyfin.Plugin.BioUpdates": "Debug"
```
puis redémarrez.

### Signaler un problème
Ouvrez une [issue](https://github.com/abarthau/Jellyfin-BioUpdates/issues) en indiquant :
- la version de Jellyfin et du plugin ;
- les lignes de journal concernées (masquez votre clé API) ;
- si possible, le nom de la personne et son identifiant TMDb.
