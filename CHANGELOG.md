# Journal des modifications

Les changements notables du projet sont consignés ici.
Le format suit [Keep a Changelog](https://keepachangelog.com/fr/1.1.0/).

## [Non publié]

### Ajouté
- Page de présentation de l'application (`docs/demo/`), publiable sur GitHub Pages par le workflow `demo.yml` (inactif tant que la variable de dépôt `DEMO_PAGES_ACTIVE` n'est pas à `true`) ; guide pas à pas dans `docs/DEPLOIEMENT_DEMO.md`.
- Tests xUnit du ViewModel de la fenêtre principale (saisies, commandes, messages, confirmations, mini-jeu, sauvegarde abîmée).

### Modifié
- La fenêtre principale passe en MVVM, comme le Mode Aventure : `FenetrePrincipaleViewModel` (dans le Core) porte les saisies, les textes et les commandes des boutons, la fenêtre ne garde que le dessin sur le `Canvas`, l'animation du résultat et le focus. Mêmes textes, même accessibilité, même comportement.
- Une release publiée à partir d'un tag reprend les notes de la section correspondante de ce journal (notes générées par GitHub si la section manque).

## [1.0.0] - 2026-12-05

Première version publiée : application WPF (.NET 10) pour apprendre les aires et périmètres.

### Ajouté
- Application de départ : exercices d'aire et de périmètre, score, XP, badges, niveaux, mode Aventure et mini-jeu Snake caché.
- Licence MIT.
- Intégration continue GitHub Actions : compilation, mise en forme, tests, couverture du Core, tests sous Linux (actions épinglées par empreinte).
- `.editorconfig` et dossier technique.
- Journal des erreurs imprévues, borné, avec arrêt après trois erreurs.
- Accessibilité : usage au clavier, boutons à focus visible, annonces des badges.

### Modifié
- Architecture : logique métier séparée dans `Geometrie.Core`, testable et sans dépendance à Windows ; passage à .NET 10.
- Règles du Snake, choix de l'exercice suivant et règles de l'Aventure déplacés de l'interface vers le Core.
- Interface : textes (accords, tutoiement, typographie), police et couleurs définies une seule fois, fenêtres jamais plus grandes que l'écran, formes réduites dans une fenêtre étroite.

### Corrigé
- Sauvegarde : écriture atomique avec un fichier temporaire par écriture, fichier abîmé mis de côté une seule fois, lecture bornée, anciennes sauvegardes (sans champ `Version`, ancien encodage des badges) relues correctement, fichiers temporaires oubliés nettoyés au chargement.
- Triangle et ellipse : garde contre la division par zéro, hauteur proposée toujours acceptée, indice de l'ellipse avec la formule du périmètre.
- Rectangle : la largeur générée est plus petite que la longueur.
- Snake : la queue reste dans la grille de 4 ou 5 cases.
- Aventure : plus de « monde suivant » après le dernier monde, rejouer le dernier monde terminé ne fait plus sortir, plus d'étoile promise dans un monde qui les a toutes, bouton Jouer dans sa carte, « verrouillé » annoncé une seule fois.
- Anti-triche : la séance retient tous les exercices déjà récompensés.
- Badges : le badge « Niveau 5 » gagné avec Petit filou est annoncé.
- Réinitialisation : la progression remise à zéro abandonne aussi la séance.
- Démarrage : une erreur à l'ouverture ferme l'application.
