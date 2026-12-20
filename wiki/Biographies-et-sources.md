# Biographies et sources

## Pourquoi Wikipedia ?

Sur TMDb, les biographies tiennent souvent en quelques lignes, et sont parfois absentes ou seulement en anglais. Un article Wikipedia retrace en général toute la vie de la personne : jeunesse, formation, carrière, vie privée.

Exemple réel (acteur français connu) :

| Source | Longueur de la biographie en français |
|---|---|
| TMDb | souvent quelques lignes, parfois vide |
| Wikipedia, introduction seule | ~2 000 caractères |
| Wikipedia, article complet (filtré) | ~12 000 caractères (limite par défaut atteinte) |

## Comment le texte Wikipedia est préparé

1. L'article est récupéré **en texte brut** (sans mise en forme wiki, sans tableaux ni infobox).
2. Les sections **sans intérêt pour une biographie** sont retirées, avec leurs sous-sections :
   - filmographie, théâtre, discographie, bibliographie, doublage, voix françaises, clips, jeux vidéo, télévision, cinéma, spectacles, box-office ;
   - distinctions, récompenses, nominations, prix ;
   - notes, références, sources, voir aussi, articles connexes, liens externes.

   Les équivalents en anglais, allemand, espagnol, italien, portugais et néerlandais sont aussi reconnus.
3. Les titres des sections conservées sont gardés **en majuscules** (ex. `JEUNESSE`, `CARRIÈRE`) pour structurer le texte.
4. Les petits défauts dus aux modèles retirés sont nettoyés (parenthèses vides, espaces avant une virgule…).
5. Le texte est limité à la **longueur maximale** configurée, coupé à la fin d'un paragraphe.

## Choix final

1. Candidats **dans votre langue** : la bio TMDb et l'article Wikipedia.
2. S'il n'y en a aucun et que le repli est activé : les mêmes, **en anglais**.
3. Le **plus long** l'emporte.
4. Si une biographie existe déjà sur la fiche, elle n'est remplacée que si la nouvelle est différente et, par défaut, **plus longue**.

## Photos

1. **TMDb** : parmi toutes les photos de profil, celle qui a la meilleure note (pondérée par le nombre de votes), puis la meilleure résolution. Elle est téléchargée en taille originale.
2. **Wikimedia Commons** (photo indiquée par Wikidata), redimensionnée à 1 200 px de large, si TMDb n'a rien.

Lors d'une revue annuelle, la photo n'est remplacée que si la meilleure photo **a changé** depuis le dernier passage. Pas de téléchargement inutile.

## Licences et attribution

| Source | Licence | Ce que ça implique |
|---|---|---|
| **Wikipedia** | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/deed.fr) | Il faut citer la source. C'est pourquoi l'option *Ajouter la source* est cochée par défaut : elle ajoute le titre et le lien de l'article. |
| **Wikidata** | CC0 (domaine public) | Aucune contrainte. |
| **Wikimedia Commons** | variable selon l'image (souvent CC BY-SA) | Usage privé dans votre médiathèque. |
| **TMDb** | [Conditions d'utilisation de l'API TMDb](https://www.themoviedb.org/api-terms-of-use) | Usage non commercial avec votre propre clé. *Ce produit utilise l'API TMDb mais n'est ni approuvé ni certifié par TMDb.* |

Bio Updates s'identifie auprès des serveurs Wikimedia avec un *User-Agent* qui donne l'adresse du projet, comme le demandent leurs règles d'utilisation.
