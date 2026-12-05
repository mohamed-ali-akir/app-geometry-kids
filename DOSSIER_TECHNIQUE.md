# Dossier technique - Géométrie

## Présentation

Géométrie est une application WPF autonome destinée à des élèves de CM1/CM2. Elle aide les enfants à s'entraîner sur les périmètres et les surfaces de figures simples : carré, rectangle, cercle, triangle et ellipse.

L'enfant choisit une forme, génère un exercice ou saisit ses propres dimensions, puis entre ses réponses. L'application affiche un message clair, la correction, la formule utilisée et une progression motivante.

## Choix techniques

- C# avec .NET 10, version à support long (LTS) : .NET 8 n'est plus maintenu après novembre 2026.
- WPF pour l'interface graphique.
- Projet `Geometrie.Core` pour toute la logique métier, sans dépendance à Windows.
- Projet `Geometrie.App` pour l'application WPF, qui ne fait qu'afficher et lire les saisies.
- Projet `Geometrie.Core.Tests` avec xUnit.
- Sauvegarde locale en JSON pour la progression.
- Réglages communs dans `Directory.Build.props` : nullabilité, analyseurs .NET recommandés, avertissements traités comme des erreurs, audit de sécurité des paquets NuGet.
- Version du SDK fixée dans `global.json` pour que la compilation soit identique sur tous les postes.
- Intégration continue GitHub Actions à chaque pull request et à chaque push sur `main` : sous Windows, compilation, vérification de la mise en forme (`dotnet format`, règles dans `.editorconfig`), tests et couverture du Core (85 % des lignes au minimum) ; sous Linux, tests du Core. Les actions sont épinglées par empreinte (SHA) et Dependabot propose les mises à jour.

## Structure de la solution

- `Geometrie.slnx` : solution Visual Studio.
- `src/Geometrie.App/` : application WPF (`App`, `MainWindow`, `ServicesFenetrePrincipale`, `ModeAventureWindow`, `MiniJeuSnakeWindow`, `Couleurs`, `Ecran`).
- `src/Geometrie.Core/` : bibliothèque métier.
  - `FormeGeometrique` et ses classes filles : les formes. La classe mère déclare `Perimetre()` et `Surface()`, que chaque forme redéfinit, et donne une version de `Init()` et `Valider()` que les formes complètent quand elles en ont besoin (rectangle, triangle, ellipse) : l'interface n'a plus besoin de savoir de quelle forme il s'agit pour calculer.
  - `CatalogueFormes`, `CatalogueBadges`, `Aventure` : noms, formules, conseils, badges et mondes, définis une seule fois pour le Core. L'interface recopie encore le nom du badge « Petit filou » dans les messages du mini-jeu et les « 3 étoiles » de la carte d'aventure.
  - `FenetrePrincipaleViewModel` (avec `ChoixFormeViewModel`, `BadgeViewModel`, `ChampSaisie`, `PaletteResultat` et `IServicesFenetrePrincipale`) : ViewModel de la fenêtre principale.
  - `ModeAventureViewModel` et `CommandeSimple` : ViewModel de la carte du Mode Aventure et commande liée aux boutons (voir plus bas).
  - `FiltreErreurs` : décide s'il faut prévenir l'enfant, fermer l'application ou ne rien montrer quand une erreur imprévue arrive (pas de message empilé).
  - `SessionExercice` : déroulement d'une séance (exercice en cours, défi rapide, Mode Aventure, indice).
  - `Progression` : score, XP, niveaux, badges et étoiles.
  - `DepotProgression` : lecture et écriture de la sauvegarde.
  - `Correcteur` et `LecteurNombre` : correction des réponses et lecture des saisies.
  - `JeuSnake` : règles du mini-jeu secret (déplacement, collisions, pommes, score).
  - `MessagesJeu` et `MiseAEchelle` : textes affichés après une réponse et échelle du dessin.
  - `JournalErreurs` : journal des erreurs imprévues, de taille bornée.
- `tests/Geometrie.Core.Tests/` : tests automatisés du Core.

## Interface : MVVM, sauf le Snake

Le Mode Aventure est le premier écran passé en MVVM, parce que c'est le plus simple : une carte de cinq mondes qui ne change pas pendant que la fenêtre est ouverte. `ModeAventureViewModel` (dans `Geometrie.Core`, donc testé sous Linux comme le reste) décide quels mondes sont ouverts, avec quels textes et quel nom pour un lecteur d'écran ; `ModeAventureWindow.xaml` les affiche avec un `ItemsControl` et des liaisons, et chaque bouton `Jouer` est lié à une commande (`CommandeSimple`) qui est désactivée tant que le monde est verrouillé. Le code-behind de la fenêtre ne fait plus que la fermer. Pas de `INotifyPropertyChanged` : rien ne change après l'ouverture, en ajouter serait du code inutile.

La fenêtre principale suit le même modèle, avec `INotifyPropertyChanged` cette fois, parce que tout change pendant la séance. `FenetrePrincipaleViewModel` (dans `Geometrie.Core`, testé sous Linux) porte :

- les douze zones de saisie (une propriété de texte chacune, liée avec `UpdateSourceTrigger=PropertyChanged` pour que la touche Entrée valide aussi ce qui vient d'être tapé) ;
- les textes affichés (résultat avec ses couleurs, mascotte, dimensions, score, niveau, XP, série, record) et les cinq indicateurs de forme qui montrent ou cachent les champs de dimensions ;
- les neuf commandes des boutons (`CommandeSimple`), dont la logique est celle de l'ancien code-behind, texte pour texte ;
- la liste des cinq boutons de forme (`ChoixFormeViewModel`, dont le nom accessible annonce « forme choisie ») et celle des badges (`BadgeViewModel`), affichées avec des `ItemsControl` et des déclencheurs de style.

Tout ce qui touche WPF passe par `IServicesFenetrePrincipale` (confirmer, ouvrir la carte d'aventure ou le mini-jeu, fermer), implémentée dans `ServicesFenetrePrincipale` côté application et remplacée par une version factice dans les tests. Deux événements parlent à la fenêtre : `ResultatAffiche` (animer et annoncer le résultat à un lecteur d'écran, même si le texte est identique) et `FocusDemande` (remettre le curseur dans la zone refusée).

Il reste dans le code-behind de `MainWindow` ce qui n'a pas de sens ailleurs : dessiner la forme sur le `Canvas` à l'échelle de sa taille réelle (et la redessiner quand la fenêtre change de taille), l'animation et l'annonce du résultat, le focus. La forme à dessiner est exposée par le ViewModel (`FormeDessinee`), la fenêtre la dessine.

`MiniJeuSnakeWindow` reste en code-behind : son dessin se fait en créant des éléments sur un `Canvas` à chaque tick d'un minuteur, ce qui se prête mal aux liaisons de données sans écrire de contrôles personnalisés. Ses règles sont déjà dans `JeuSnake`, testées.

Limite : le XAML et le code-behind n'ont pas de test automatique (les liaisons se vérifient en lançant l'application sous Windows). Une liaison mal orthographiée ne fait pas échouer la compilation : elle s'affiche seulement dans la fenêtre « Sortie » de Visual Studio.

### Noms des propriétés des formes

Les formes gardent les noms de la première version du projet. Pour les lire :

- `UneValeur` : la dimension principale, c'est-à-dire le côté du carré, la longueur du rectangle, le rayon du cercle, la base du triangle ou le grand rayon de l'ellipse ;
- `Largeur` : la largeur du rectangle ;
- `C1` et `C2` : les deux autres côtés du triangle (gauche et droit), `Haut` : sa hauteur ;
- `PR` : le petit rayon de l'ellipse.

## Formules utilisées

- Carré : périmètre = `4 × côté`, surface = `côté × côté`.
- Rectangle : périmètre = `2 × (longueur + largeur)`, surface = `longueur × largeur`.
- Cercle : périmètre = `2 × π × rayon`, surface = `π × rayon²`.
- Triangle : périmètre = `base + côté 1 + côté 2`, surface = `(base × hauteur) / 2`.
- Ellipse : surface = `π × grand rayon × petit rayon`.
- Ellipse : périmètre approximé avec la formule de Ramanujan.

## Gestion des erreurs

- Les champs vides sont refusés.
- Les lettres sont refusées, ainsi que « NaN », « Infinity » et les exposants (`1e5`), que .NET accepterait sinon comme des nombres.
- Les nombres avec virgule ou point sont acceptés.
- Les nombres négatifs ou égaux à 0 sont refusés, et les dimensions sont limitées à 1000.
- Les trois côtés du triangle sont vérifiés, et la hauteur doit correspondre aux côtés (calculée par la formule de Héron, à 2 % près pour accepter les valeurs arrondies, et au moins à un demi-centième pour les petits triangles).
- Le petit rayon d'une ellipse ne peut pas dépasser le grand rayon.
- Les réponses sont comparées avec une tolérance de `0,01`. Pour le cercle et l'ellipse, une réponse calculée avec π ≈ 3,14 est aussi acceptée, puisque c'est la valeur apprise en classe.
- Les erreurs sont affichées dans la zone de résultat, sans message technique.
- Une erreur imprévue est notée dans `%LOCALAPPDATA%\Geometrie\erreurs.log` et l'enfant voit un message simple au lieu d'une fermeture brutale. Le journal est mis de côté (`erreurs.ancien.log`) quand il dépasse 256 Ko, et après 3 erreurs dans la même séance l'application se ferme proprement au lieu d'enchaîner les messages. Une erreur à l'ouverture de la fenêtre principale est notée, expliquée à l'enfant, puis l'application se ferme : elle ne reste jamais lancée sans fenêtre.

## Sauvegarde

La progression est enregistrée dans `%LOCALAPPDATA%\Geometrie\progression.json`.

- L'écriture passe par un fichier temporaire, ensuite renommé : une coupure de courant ne laisse jamais un fichier à moitié écrit. Chaque écriture a son propre fichier temporaire : deux fenêtres de l'application ouvertes en même temps ne se gênent pas. Un fichier temporaire laissé par une écriture coupée est supprimé au chargement suivant, s'il a plus d'une heure (plus jeune, il peut appartenir à une autre fenêtre en train d'enregistrer).
- Si le fichier est abîmé, il est renommé en `progression.abimee-<date>.json` avant de repartir de zéro : rien n'est perdu définitivement, et l'ouverture suivante ne refait pas de copie.
- Si le fichier ne peut pas être lu (verrouillé par un autre programme), il n'est pas écrasé pendant la séance.
- Si le disque refuse l'écriture, l'application continue et prévient l'enfant.
- Un fichier de plus de 1 Mo (une vraie progression pèse moins de 2 Ko) est traité comme abîmé : mis de côté, sans être lu en mémoire.
- Après le chargement, `Progression.Normaliser()` répare les valeurs incohérentes (listes absentes, nombres négatifs ou démesurés, badges et formes inconnus, séries plus longues que le nombre d'exercices réussis, réussites par forme dont la somme le dépasse, étoiles d'un monde d'aventure placé après un monde inachevé) et migre les anciennes sauvegardes (ancien encodage des accents, dans les noms des badges comme des formes). Les compteurs sont plafonnés à un milliard pour ne jamais déborder. Le champ `Version` permettra les migrations futures : une sauvegarde écrite avant ce champ se relit en version 1, et chaque enregistrement écrit la version actuelle.

## Anti-triche

Un exercice n'est compté qu'une fois par séance : la séance retient tous les exercices déjà récompensés, pas seulement le dernier (alterner deux exercices ne rapporte rien). Un exercice proposé par l'application compte toujours, même si le hasard redonne des dimensions déjà vues. Le bonus du défi rapide et les étoiles du Mode Aventure ne sont donnés que si l'enfant garde les dimensions proposées : il ne peut pas les remplacer par des valeurs plus faciles.

## Fonctionnalités ludiques

- Score : +10 points si le périmètre et la surface sont corrects, +5 points si une seule réponse est correcte.
- XP : +20 XP pour une réussite complète, +10 XP pour une réussite partielle.
- Niveaux : tous les 100 XP, l'enfant passe au niveau suivant.
- Série : augmente seulement quand l'exercice est entièrement réussi.
- Record : meilleure série conservée.
- Défi rapide : génère une forme aléatoire avec un bonus de +5 points si tout est juste.
- Sauvegarde locale : score, niveau, XP, série, meilleure série, badges et réussites par forme.
- Réinitialisation de progression : remet tout à zéro après confirmation.

## Amélioration de l'interface enfant

L'interface a été retravaillée pour être plus attirante et moins intimidante :

- fond clair avec dégradé bleu, violet et jaune pastel ;
- cartes blanches arrondies avec ombre légère ;
- boutons arrondis, grands et colorés ;
- choix des formes par boutons visuels au lieu d'une ComboBox visible ;
- forme sélectionnée mise en avant en jaune ;
- zone de dessin encadrée, douce et lumineuse ;
- tableau de bord enfant avec score, niveau, XP, série et record ;
- barre d'XP verte et lisible ;
- zone résultat très visible, avec couleur selon réussite, erreur, réussite partielle ou badge ;
- petite animation d'apparition sur le résultat ;
- mascotte "Géo le robot" avec icône et bulle de conseil ;
- badges affichés sous forme de petites cartes visuelles.

Ces choix sont adaptés à des enfants parce qu'ils donnent des repères visuels simples, rendent l'erreur moins stressante, encouragent la progression et transforment les réussites en récompenses claires sans rendre l'application manipulatrice.

## Badges visuels

Chaque badge est affiché dans une carte arrondie avec une icône, un nom court et une infobulle, qui s'ouvre aussi au clavier ; un lecteur d'écran lit son nom, son état et sa description. Les badges verrouillés sont grisés avec un cadenas. Les badges débloqués sont dorés et plus visibles.

- 🎯 Premier exercice
- ✅ 3 bonnes réponses
- ◼ Expert carré
- ▭ Expert rectangle
- ⚪ Expert cercle
- 🔺 Expert triangle
- 🥚 Expert ellipse
- 🏆 Niveau 5
- 🔥 Série de 3
- ⚡ Série de 5
- 🕵️ Petit filou
- 🗺️ Aventurier des formes

## Bouton Formule

Le bouton `💡 Formule` aide l'enfant sans donner la réponse numérique finale.

- Il affiche uniquement la formule à utiliser pour la forme sélectionnée.
- Il indique clairement que l'aide a été utilisée.
- En échange, l'XP gagnée sur l'exercice est divisée par deux.
- Le score reste normal.
- La pénalité ne s'applique qu'une seule fois par exercice, même si l'enfant clique plusieurs fois.
- La pénalité est réinitialisée quand un nouvel exercice est généré, quand la forme change, avec le bouton Réinitialiser, avec le Défi rapide ou en lançant un monde du Mode Aventure. La mascotte retire alors la formule affichée.

Ce choix encourage l'apprentissage : l'enfant peut demander un indice, comprendre la méthode, puis garder un petit défi pour progresser.

## Easter egg : mini-jeu secret

Un petit bouton `?` discret est placé dans l'en-tête de l'application. Il ouvre un mini-jeu Snake simple, dessiné avec WPF, un `Canvas` et un `DispatcherTimer`. Les règles du jeu sont dans `JeuSnake` (Core) : la fenêtre appelle `Avancer()` à chaque tic du minuteur et redessine le serpent et les pommes.

- Le mini-jeu se joue avec les flèches du clavier.
- Le serpent est vert, avec une tête un peu différente.
- Il perd s'il touche un mur ou son propre corps ; la case que sa queue quitte au même moment n'est pas un obstacle.
- Un demi-tour direct est refusé.
- Les objectifs sont des pommes rouges, plusieurs pommes restant visibles en même temps.
- Le bouton `Quitter` est toujours visible dans la fenêtre du mini-jeu.
- Quand l'enfant quitte le mini-jeu, le badge secret `Petit filou` est débloqué.
- Le badge `Petit filou` apparaît dans la grille des badges comme les autres badges, verrouillé puis débloqué.
- Le premier déblocage donne aussi +1 niveau.
- Le bonus de niveau est donné une seule fois : si le badge existe déjà dans la sauvegarde, quitter le mini-jeu ne redonne pas de niveau.
- La progression est sauvegardée en JSON comme le score, l'XP et les autres badges.

Ce clin d'œil reste positif et enfant-friendly : il récompense la curiosité sans modifier les calculs, le score, les formules ni les exercices.

## Mode Aventure

Le bouton `🗺️ Mode Aventure` ouvre une fenêtre dédiée appelée `ModeAventureWindow`. Elle affiche une petite carte de progression avec des mondes, des cadenas, des étoiles et un bouton `Jouer` par monde.

Parcours :

- 🟦 Village du Carré : exercices sur le carré.
- ▭ Forêt du Rectangle : exercices sur le rectangle.
- ⚪ Lac du Cercle : exercices sur le cercle.
- 🔺 Montagne du Triangle : exercices sur le triangle.
- 🏰 Château des Formes : défi final avec formes mélangées, y compris l'ellipse.

Au départ, seul le premier monde est débloqué. Chaque monde demande 3 réussites complètes pour ouvrir le suivant. Les étoiles appartiennent au Mode Aventure et ne remplacent pas les badges :

- 1 réussite : `★☆☆`
- 2 réussites : `★★☆`
- 3 réussites : `★★★`

Quand l'enfant clique sur `Jouer`, l'application revient sur l'exercice principal avec une forme adaptée au monde choisi. Le bouton `Générer` devient alors `Suivant` : l'enfant peut enchaîner les exercices du Mode Aventure sans rouvrir la carte après chaque réponse. Si le périmètre et la surface sont tous les deux corrects, une étoile est ajoutée au monde actif. Après 3 réussites, le monde suivant est déverrouillé et `Suivant` prépare automatiquement ce nouveau monde.

Le Château des Formes génère aléatoirement un carré, un rectangle, un cercle, un triangle ou une ellipse. Quand il atteint 3 réussites, l'application affiche un message spécial de fin d'aventure et débloque le badge `Aventurier des formes`.

La sauvegarde JSON existante est étendue avec les réussites du Mode Aventure. Une ancienne sauvegarde reste compatible : si les données d'aventure n'existent pas encore, elles démarrent vides, avec seulement le niveau 1 débloqué. Le reset global remet aussi l'aventure à zéro, retire ses étoiles et supprime le badge final.

L'intérêt pédagogique est de donner un objectif court et lisible : l'enfant travaille une famille de formes à la fois, voit sa progression avec des étoiles, puis passe à un défi final mélangé.

## Tests réalisés

Le projet `Geometrie.Core.Tests` (xUnit) vérifie :

- périmètre et surface des formes, et leur utilisation polymorphe ;
- validité de 500 exercices générés au hasard pour chaque forme, et rectangle généré plus long que large ;
- cohérence de la hauteur des triangles générés avec leurs côtés, et refus d'une hauteur impossible ;
- lecture des saisies (virgule, point, « NaN », exposants, valeurs trop grandes) ;
- correction avec arrondi au centième et avec π ≈ 3,14 ;
- déroulement d'une séance : exercice compté une seule fois, défi rapide, Mode Aventure, anti-triche ;
- sauvegarde : relecture à l'identique, ancienne sauvegarde (relue en version 1), fichier abîmé ou trop grand mis de côté, fichier verrouillé jamais écrasé, disque qui refuse l'écriture ;
- messages affichés après une réponse, échelle du dessin, journal des erreurs borné et sûr quand plusieurs erreurs arrivent en même temps ;
- réparation d'une progression incohérente ;
- augmentation du score ;
- augmentation de l'XP ;
- division par deux de l'XP quand la formule est utilisée ;
- bonus du défi rapide ;
- passage de niveau à 100 XP ;
- série de bonnes réponses ;
- remise à zéro de la série après une erreur ;
- déblocage des badges ;
- badges de série 3 et 5 ;
- badge secret Petit filou et bonus de niveau unique ;
- progression du Mode Aventure ;
- règles du Snake : déplacement, murs, morsure, demi-tour refusé, pommes jamais sur le serpent ;
- déblocage des mondes après 3 réussites ;
- badge final Aventurier des formes ;
- remise à zéro du Mode Aventure ;
- réinitialisation complète de la progression.

Commande :

```powershell
dotnet test
```

L'application se lance avec :

```powershell
dotnet run --project src\Geometrie.App
```
