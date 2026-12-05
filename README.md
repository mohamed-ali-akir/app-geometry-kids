# Géométrie : apprendre les aires et périmètres en jouant

[![CI](https://github.com/mohamed-ali-akir/app-geometry-kids/actions/workflows/ci.yml/badge.svg)](https://github.com/mohamed-ali-akir/app-geometry-kids/actions/workflows/ci.yml)
[![Licence MIT](https://img.shields.io/badge/licence-MIT-blue.svg)](LICENSE)

Application de bureau **WPF (C# / .NET 10)** pour les élèves de CM1/CM2 : l'enfant choisit une forme (carré, rectangle,
cercle, triangle, ellipse), génère un exercice ou saisit ses propres dimensions, puis calcule le périmètre et la surface.
L'application corrige, affiche la formule et récompense la progression.

*Desktop app (WPF / .NET 10) that teaches kids how to compute area and perimeter, with XP, badges, an adventure mode and a hidden Snake game.*

![Fenêtre principale : un triangle généré, dessiné à l'échelle, avec la progression et les badges de l'enfant](docs/fenetre-principale.png)

## Fonctionnalités

- **Exercices** sur 5 formes, dessinées à l'échelle sur un `Canvas`, avec correction et formule (périmètre de l'ellipse par l'approximation de Ramanujan).
- **Triangles toujours réalistes** : les exercices générés ont des dimensions entières dont la hauteur correspond vraiment aux côtés, et une hauteur impossible saisie à la main est refusée avec la bonne valeur.
- **Correction adaptée à l'école** : une réponse arrondie au centième est juste, et pour le cercle et l'ellipse une réponse calculée avec π ≈ 3,14 est acceptée.
- **Validation des saisies** : champs vides, lettres, nombres négatifs, « NaN », exposants et valeurs démesurées refusés ; virgule ou point acceptés.
- **Gamification** : score, XP, niveaux, séries, record, défi rapide et 12 badges.
- **Bouton Formule** : un indice sans la réponse, en échange de la moitié de l'XP.
- **Mode Aventure** : 5 mondes à débloquer avec des étoiles, jusqu'au défi final du Château des Formes.
- **Easter egg** : un mini-jeu Snake caché, dessiné en WPF (`Canvas` et `DispatcherTimer`), dont les règles sont dans le Core.
- **Sauvegarde locale en JSON qui ne se perd pas** : écriture atomique, fichier abîmé mis de côté au lieu d'être écrasé, anciennes sauvegardes migrées.

## Stack

| Couche | Outil | Version |
|---|---|---|
| Langage | C# | `LangVersion` latest (SDK .NET 10) |
| Interface | WPF | `net10.0-windows` |
| Logique métier | bibliothèque `Geometrie.Core` | `net10.0`, sans dépendance à Windows |
| Tests | xUnit | 2.9.3 |
| Sauvegarde | `System.Text.Json` | inclus dans .NET 10 |
| CI | GitHub Actions | Windows (compilation, format, tests, couverture) et Linux (tests du Core) |

## Télécharger

Pas besoin d'installer .NET : un exécutable Windows autonome est publié dans les [releases](https://github.com/mohamed-ali-akir/app-geometry-kids/releases).

1. Ouvre la dernière release et télécharge l'archive `Geometrie-v…-win-x64.zip` (rubrique « Assets »).
2. Décompresse-la, puis lance `Geometrie.exe`.

L'exécutable n'est pas signé : Windows SmartScreen peut afficher « Windows a protégé votre ordinateur ». Clique sur « Informations complémentaires », puis sur « Exécuter quand même ». Les versions sont listées dans le [journal des modifications](CHANGELOG.md).

## Lancer le projet

Prérequis : Windows et le [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) (la version exacte est fixée dans `global.json`).

```powershell
git clone https://github.com/mohamed-ali-akir/app-geometry-kids.git
cd app-geometry-kids
dotnet run --project src\Geometrie.App
```

La progression est enregistrée dans `%LOCALAPPDATA%\Geometrie\progression.json`.

## Tests

```powershell
dotnet test
```

Les tests xUnit couvrent le Core : formules, exercices générés au hasard, lecture des saisies, correction, séance d'exercices, score, XP, badges, Mode Aventure, ViewModels de la fenêtre principale et de la carte d'aventure (saisies, commandes, messages), règles du Snake, messages affichés, sauvegarde (fichier abîmé, verrouillé, trop grand, fichier temporaire laissé par une coupure) et journal des erreurs.

Le Core ne dépend pas de Windows : ses tests tournent aussi sous Linux, et la CI le vérifie à chaque pull request et à chaque push sur `main`.

```bash
dotnet test tests/Geometrie.Core.Tests
```

La CI compile la solution en traitant les avertissements comme des erreurs, vérifie la mise en forme (`dotnet format`), lance les tests et publie la couverture du Core (au moins 85 % des lignes exigées).

## Architecture

```
src/
  Geometrie.App/     Application WPF : fenêtres, saisies, dessin (aucune règle du jeu)
  Geometrie.Core/    Bibliothèque métier, sans dépendance à Windows
tests/
  Geometrie.Core.Tests/   Tests xUnit du Core
```

| Élément du Core | Rôle |
|---|---|
| `FormeGeometrique` → `FormePolygone` (→ `FormeQuadrilatere` pour le carré et le rectangle) / `FormeRonde` → formes | Hiérarchie de classes abstraites : chaque forme calcule son périmètre et sa surface, se génère au hasard et valide ses dimensions |
| `CatalogueFormes`, `CatalogueBadges`, `Aventure` | Noms, formules, icônes, badges et mondes définis au même endroit pour le Core. L'interface en recopie encore une partie : nom du badge « Petit filou » et « 3 étoiles » dans quelques messages |
| `FenetrePrincipaleViewModel`, `ChoixFormeViewModel`, `BadgeViewModel` | ViewModel de la fenêtre principale (saisies, textes, commandes, séance) et ses éléments de liste ; `IServicesFenetrePrincipale` isole les boîtes de dialogue et les autres fenêtres |
| `ModeAventureViewModel`, `CommandeSimple` | ViewModel de la carte du Mode Aventure et commande liée aux boutons |
| `FiltreErreurs` | Réaction aux erreurs imprévues de l'interface : prévenir, fermer, ou rester silencieux si un message est déjà ouvert |
| `SessionExercice` | Déroulement d'une séance : exercice en cours, défi rapide, Mode Aventure, indice, anti-triche |
| `Progression` | Score, XP, niveaux, badges, étoiles ; `Normaliser()` répare une sauvegarde incohérente |
| `DepotProgression` | Lecture et écriture sûres de la sauvegarde |
| `Correcteur`, `LecteurNombre` | Correction des réponses et lecture des nombres tapés par l'enfant |
| `JeuSnake` | Règles du mini-jeu secret : déplacement, collisions, pommes, score |
| `MessagesJeu`, `MiseAEchelle`, `JournalErreurs` | Textes de résultat, échelle du dessin, journal des erreurs borné |

L'interface ne contient plus de règle du jeu : tout ce qui décide d'un score, d'un badge, d'une étoile ou d'une partie de Snake est dans le Core et couvert par les tests. La fenêtre principale et le Mode Aventure sont en MVVM (ViewModels dans le Core, testés) ; seul le Snake reste en code-behind : le [dossier technique](DOSSIER_TECHNIQUE.md#interface--mvvm-sauf-le-snake) explique pourquoi.

## Limites connues

- L'application ne tourne que sous Windows (WPF) ; seul le Core est multiplateforme.
- Le XAML et le code-behind des fenêtres (dessin sur le `Canvas`, liaisons) n'ont pas de test automatique : ils se vérifient en lançant l'application.
- Un seul profil d'élève par session Windows : deux enfants sur le même compte partagent la progression.
- Le périmètre de l'ellipse est une approximation (formule de Ramanujan) : l'écart avec la valeur exacte atteint 0,03 pour l'ellipse la plus aplatie proposée (10 × 1). La correction compare à cette approximation, celle que donne l'indice.
- Interface en français uniquement.

## Documentation

Les choix techniques, l'interface, les règles de jeu et la sauvegarde sont détaillés dans le [dossier technique](DOSSIER_TECHNIQUE.md).

Projet réalisé dans le cadre du BTS SIO option SLAM.

## Licence

[MIT](LICENSE)
