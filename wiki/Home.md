<p align="center">
  <img src="https://raw.githubusercontent.com/abarthau/Jellyfin-BioUpdates/main/assets/thumb.png" alt="Bio Updates" width="640">
</p>

# Bienvenue sur le wiki de Bio Updates

**Bio Updates** est un plugin pour [Jellyfin](https://jellyfin.org) qui complète et tient à jour les **photos** et les **biographies** des acteurs, réalisateurs et autres personnes de votre médiathèque.

![Avant / après](https://raw.githubusercontent.com/abarthau/Jellyfin-BioUpdates/main/assets/before-after.svg)

## En bref

| | |
|---|---|
| 🔍 **Complète ce qui manque** | photo, biographie, date et lieu de naissance, date de décès |
| 🔄 **Rafraîchit ce qui vieillit** | toute fiche non mise à jour depuis plus d'un an (durée réglable) |
| 📖 **Biographies détaillées** | l'article Wikipedia complet (jeunesse, carrière, vie privée…) ou la bio TMDb : la plus riche des deux, dans votre langue |
| 🖼️ **Meilleure photo** | la photo TMDb la mieux notée, sinon celle de Wikimedia Commons |
| 🔒 **Respectueux** | ne touche pas aux fiches ni aux champs verrouillés, ne remplace pas une bio par une plus courte |
| 🧪 **Sans risque** | mode simulation pour tout vérifier avant d'enregistrer |

## Sommaire

1. [[Installation]] : depuis le catalogue Jellyfin ou à la main
2. [[Configuration]] : chaque réglage expliqué
3. [[Fonctionnement]] : comment le plugin décide quoi mettre à jour
4. [[Biographies et sources|Biographies-et-sources]] : d'où viennent les textes et les photos, licences
5. [[Utilisation]] : lancer la tâche, lire les journaux, premier passage
6. [[FAQ et dépannage|FAQ-et-depannage]]
7. [[Développement|Developpement]] : compiler, publier une version, architecture du code

## Prérequis

- **Jellyfin 12.x**. Le plugin ne se charge pas sur Jellyfin 10.x.
- Une **clé API TMDb** gratuite est fortement recommandée (voir [[Configuration]]).
- Un accès Internet sortant vers `api.themoviedb.org`, `image.tmdb.org`, `*.wikipedia.org`, `www.wikidata.org` et `commons.wikimedia.org`.
