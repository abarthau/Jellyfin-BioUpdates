# Configuration

Ouvrez **Tableau de bord → Plugins → Mes plugins → Bio Updates** (ou cliquez sur le nom du plugin).
N'oubliez pas de cliquer sur **Enregistrer** en bas de page.

## Obtenir une clé API TMDb

TMDb (The Movie Database) fournit les photos de profil et une biographie pour la plupart des acteurs. La clé est gratuite :

1. Créez un compte sur [themoviedb.org](https://www.themoviedb.org/signup).
2. Allez dans **Paramètres → API** et demandez une clé (usage *Personnel*).
3. Copiez soit la **Clé d'API (v3)**, soit le **Jeton d'accès en lecture (v4)**. Le plugin accepte les deux.
4. Collez-la dans le champ **Clé API TMDb** du plugin.

> Sans clé, le plugin passe par Wikidata, à condition que la personne ait déjà un identifiant TMDb ou IMDb dans Jellyfin. Il trouve donc moins de personnes, et les photos viennent seulement de Wikimedia Commons.

## Sources

| Réglage | Défaut | Rôle |
|---|---|---|
| **Clé API TMDb** | vide | Voir ci-dessus. |
| **Langue préférée** | vide | Code langue : `fr`, `en`, `de`, `es`, `fr-CA`… Vide = la langue des métadonnées du serveur (*Tableau de bord → Général*). |
| **Utiliser l'anglais si rien n'existe dans la langue préférée** | ✅ | Si aucune biographie n'existe dans votre langue, le plugin prend la version anglaise plutôt que de laisser la fiche vide. |
| **Utiliser Wikipedia** | ✅ | Ajoute l'article Wikipedia aux sources possibles. C'est ce qui donne les biographies les plus complètes. |
| **Inclure tout l'article** | ✅ | Coché : introduction **et** sections (jeunesse, carrière, vie privée…). Décoché : seulement l'introduction. |
| **Rechercher par nom** | ✅ | Pour les personnes sans identifiant TMDb/IMDb. N'accepte qu'un résultat au nom **identique** et **sans homonyme**, sinon la personne est laissée de côté. |

## Que mettre à jour ?

| Réglage | Défaut | Rôle |
|---|---|---|
| **Biographies** | ✅ | Champ *Présentation* de la personne. |
| **Photos** | ✅ | Image principale (*Primary*). |
| **Remplacer les photos existantes des fiches obsolètes** | ✅ | Si une fiche a plus d'un an, sa photo est remplacée par la meilleure photo actuelle. Décochez pour ne **jamais** toucher une photo existante. |
| **Dates de naissance / décès et lieu de naissance** | ✅ | Remplit la date de naissance, la date de décès et le lieu de naissance. |

## Règles

| Réglage | Défaut | Rôle |
|---|---|---|
| **Rafraîchir les fiches non mises à jour depuis (jours)** | 365 | Au-delà de cet âge, la fiche est revue même si rien ne manque. |
| **Ne remplacer une biographie existante que par une plus longue** | ✅ | Protège les biographies écrites à la main ou déjà plus détaillées. Une fiche **sans** biographie est toujours complétée. |
| **Longueur maximale de la biographie** | 12 000 | En caractères. Le texte est coupé à la fin d'un paragraphe ou d'une phrase. `0` = sans limite. |
| **Ajouter la source en fin de biographie** | ✅ | Ajoute par exemple *« Source : Wikipedia, « Nom » (lien), texte sous licence CC BY-SA 4.0. »*. **Laissez-le coché** si vous utilisez Wikipedia : la licence l'exige. |

## Performances

| Réglage | Défaut | Rôle |
|---|---|---|
| **Nombre maximal de personnes interrogées par exécution** | 0 | `0` = illimité. Seules les personnes réellement interrogées comptent (les fiches à jour ne comptent pas). Pratique pour étaler un premier passage sur une très grosse bibliothèque, par exemple `2000` par nuit. |
| **Traitements en parallèle** | 3 | De 1 à 8. Au-delà de 4, TMDb ou Wikipedia risquent de limiter le débit (le plugin attend et réessaie automatiquement). |
| **Mode simulation** | ❌ | Rien n'est enregistré : les modifications prévues sont seulement écrites dans les journaux. Idéal pour un premier essai. |

## Réglages conseillés

**Premier essai :**
- Mode simulation ✅
- Nombre maximal de personnes : `50`

Lancez la tâche, lisez les journaux (voir [[Utilisation]]), puis décochez la simulation et remettez `0`.

**Bibliothèque très soignée à la main :**
- Remplacer les photos existantes ❌
- Ne remplacer que par une bio plus longue ✅
- Pensez aussi à **verrouiller** les fiches que vous ne voulez pas voir modifiées (voir [[Fonctionnement]]).

**Biographies courtes :**
- Inclure tout l'article ❌, ou une longueur maximale de `2500`.
