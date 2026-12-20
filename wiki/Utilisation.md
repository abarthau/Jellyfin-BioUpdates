# Utilisation

## La tâche planifiée

Le plugin ajoute la tâche **« Mettre à jour les photos et biographies des acteurs »**, dans la catégorie **Bio Updates** de *Tableau de bord → Tâches planifiées*.

- **Par défaut** : chaque **dimanche à 3 h**.
- Pour changer l'horaire : cliquez sur la tâche, puis ajoutez ou modifiez un déclencheur (quotidien, hebdomadaire, toutes les X heures, au démarrage…).

## Lancer une mise à jour tout de suite

Deux possibilités :
- dans la page du plugin, le bouton **Lancer la mise à jour maintenant** ;
- dans *Tâches planifiées*, le bouton ▶ à côté de la tâche.

La progression s'affiche dans *Tâches planifiées*. La tâche peut être arrêtée à tout moment : ce qui a été fait est conservé.

## Premier passage conseillé

1. Dans la configuration, cochez **Mode simulation** et réglez **Nombre maximal de personnes** sur `50`.
2. Lancez la tâche.
3. Lisez les journaux (voir ci-dessous) pour vérifier les choix du plugin.
4. Décochez la simulation, remettez `0`, et relancez.

Sur une grosse bibliothèque (plusieurs dizaines de milliers de personnes), le premier passage complet peut prendre plusieurs heures. Il est normal, et sans danger, de l'étaler sur plusieurs nuits avec la limite par exécution.

## Lire les journaux

*Tableau de bord → Journaux*, puis ouvrez le fichier `log_<date>.log` le plus récent. Les lignes du plugin ressemblent à :

```
Bio Updates : 18452 personnes à examiner (langue fr)
Jean Exemple : biographie mise à jour depuis Wikipedia (fr) (0 → 9874 caractères)
Jean Exemple : photo mise à jour (https://image.tmdb.org/t/p/original/xxxx.jpg)
[Simulation] Marie Exemple : nouvelle photo https://image.tmdb.org/t/p/original/yyyy.jpg
Bio Updates terminé : 1240 personnes modifiées — biographies 1102, photos 389, dates/lieux 954, introuvables 211, erreurs 0, ignorées 16897
```

| Compteur | Signification |
|---|---|
| **personnes modifiées** | au moins un élément a été écrit |
| **introuvables** | aucune correspondance sur TMDb ni Wikidata (nouvel essai dans 30 jours) |
| **erreurs** | problème réseau ou API pour cette personne (le détail est dans le journal) |
| **ignorées** | fiche à jour, verrouillée, ou limite par exécution atteinte |

Pour plus de détails (recherches ambiguës, personnes non trouvées), passez le niveau de journalisation du plugin en `Debug`. Voir [[FAQ et dépannage|FAQ-et-depannage]].

## Voir le résultat

Ouvrez la page d'un acteur dans Jellyfin. Si la photo ne change pas tout de suite, videz le cache du navigateur ou de l'application : Jellyfin met les images en cache.
