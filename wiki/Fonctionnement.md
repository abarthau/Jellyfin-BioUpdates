# Fonctionnement

![Schéma de fonctionnement](https://raw.githubusercontent.com/abarthau/Jellyfin-BioUpdates/main/assets/how-it-works.svg)

La tâche planifiée parcourt **toutes les personnes** de la bibliothèque Jellyfin et applique les étapes ci-dessous à chacune.

## 1. Tri : faut-il traiter cette personne ?

Une personne est **ignorée** si :

- sa fiche est **verrouillée** (*Modifier les métadonnées → Verrouiller cet élément*) ;
- **ou** rien ne lui manque **et** elle a été mise à jour il y a moins d'un an (réglage *Rafraîchir après… jours*).

Il lui « manque » quelque chose si elle n'a **pas de biographie**, **pas de photo** ou **pas de date de naissance** (selon ce que vous avez choisi de mettre à jour).

**« Mise à jour il y a moins d'un an »** signifie :
- la date du dernier passage de Bio Updates sur cette fiche ;
- à défaut, la date de dernière actualisation de la fiche par Jellyfin.

**Personnes introuvables :** si une personne a déjà été cherchée sans résultat, elle n'est réinterrogée qu'au bout de **30 jours**. Cela évite de solliciter TMDb et Wikipedia à chaque exécution pour rien.

## 2. Identification

Le plugin cherche la bonne personne, dans cet ordre :

1. l'**identifiant TMDb** déjà connu de Jellyfin ;
2. sinon l'**identifiant IMDb** (conversion via TMDb) ;
3. sinon une **recherche par nom** sur TMDb, si elle est autorisée. Elle n'est acceptée que si **un seul** résultat porte exactement le même nom (sans tenir compte des accents ni de la casse).

Il retrouve ensuite l'entité **Wikidata** correspondante (lien fourni par TMDb, ou recherche par identifiant TMDb ou IMDb). C'est elle qui donne le titre de l'article Wikipedia dans chaque langue.

Les identifiants TMDb et IMDb trouvés sont **ajoutés à la fiche** s'ils manquaient, ce qui accélère les passages suivants et aide les autres plugins.

## 3. Collecte

| Source | Ce qui est récupéré |
|---|---|
| **TMDb** | biographie (votre langue, puis anglais), toutes les photos de profil, dates de naissance et de décès, lieu de naissance, identifiants IMDb et Wikidata |
| **Wikipedia** | l'article complet, en texte brut |
| **Wikidata** | dates de naissance et de décès, lieu de naissance, photo (Wikimedia Commons) |

## 4. Choix

- **Biographie** : parmi les textes disponibles **dans votre langue** (TMDb et Wikipedia), le plus long l'emporte. S'il n'y en a aucun et que le repli est activé, le même choix est fait parmi les textes anglais. Détails dans [[Biographies et sources|Biographies-et-sources]].
- **Photo** : la photo de profil TMDb la mieux notée (note pondérée par le nombre de votes, puis la meilleure résolution). À défaut, l'image Wikidata/Commons.
- **Dates et lieu** : TMDb en priorité, sinon Wikidata. Les dates Wikidata ne sont prises que si elles sont précises au jour près.

## 5. Mise à jour

| Élément | Quand est-il écrit ? |
|---|---|
| **Biographie** | si elle manque ; ou si la fiche a plus d'un an et que le nouveau texte est différent (et plus long, si l'option est cochée). Jamais si le champ *Présentation* est verrouillé. |
| **Photo** | si elle manque ; ou si la fiche a plus d'un an, que l'option *Remplacer les photos existantes* est cochée et que la meilleure photo a **changé** depuis le dernier passage. |
| **Date de naissance** | si elle manque ; ou si la fiche a plus d'un an et que la date est différente. |
| **Date de décès** | dès qu'elle est connue et différente de celle de la fiche. |
| **Lieu de naissance** | s'il manque ; ou si la fiche a plus d'un an et que le lieu a changé. Jamais si le champ *Lieux de production* est verrouillé. |

La date du passage est ensuite mémorisée. La fiche ne sera revue qu'après le délai configuré, sauf s'il lui manque encore quelque chose.

## Protéger une fiche

- **Toute la fiche** : *Modifier les métadonnées* → cochez **Verrouiller cet élément**. Bio Updates n'y touchera plus.
- **Seulement la biographie** : *Modifier les métadonnées* → **Verrouiller les champs** → cochez **Présentation**.

## Historique mémorisé

Le plugin garde, pour chaque personne, la date du dernier passage, la date de la dernière vérification, l'adresse de la photo enregistrée et la source de la biographie. Ces informations sont dans le fichier `person-state.json`, dans le dossier de données du plugin.

Pour **tout reprendre à zéro** (forcer la revue de toutes les fiches) : arrêtez Jellyfin, supprimez `person-state.json`, puis redémarrez.
