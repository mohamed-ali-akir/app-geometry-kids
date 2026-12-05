# Héberger la démo

## Ce qui est hébergé, et pourquoi pas l'application elle-même

L'application est un programme **WPF pour Windows** : elle ne peut pas tourner dans un navigateur ni sur un serveur. Ce qui s'héberge, c'est une **page de présentation** (`docs/demo/index.html`) : capture d'écran, description, lien vers le téléchargement de la dernière release et vers le code. L'exécutable lui-même reste publié par le workflow `release.yml` dans les [releases](https://github.com/mohamed-ali-akir/app-geometry-kids/releases).

Une vraie démo jouable dans le navigateur demanderait de réécrire l'interface (Blazor WebAssembly par exemple) : ce n'est pas l'objet ici.

## Hébergeur : GitHub Pages

- Gratuit, sans nouveau compte : le dépôt est déjà sur GitHub.
- Adresse finale : `https://mohamed-ali-akir.github.io/app-geometry-kids/`.
- Aucun secret à créer : le workflow `.github/workflows/demo.yml` utilise le jeton OIDC fourni par GitHub pour déployer.

## Activer la publication (une seule fois)

1. Sur GitHub, ouvrir le dépôt → **Settings → Pages** → rubrique *Build and deployment* → **Source : GitHub Actions**.
2. **Settings → Secrets and variables → Actions → onglet Variables → New repository variable** :

   | Nom | Valeur |
   |---|---|
   | `DEMO_PAGES_ACTIVE` | `true` |

   C'est une **variable**, pas un secret : sa valeur n'a rien de confidentiel. Tant qu'elle est absente ou différente de `true`, le job est ignoré (« skipped ») et ne coûte rien.
3. Lancer le déploiement : onglet **Actions → Démo (GitHub Pages) → Run workflow**, ou pousser un changement dans `docs/demo/` sur `main`.
4. L'adresse de la page s'affiche dans le résumé du job (environnement `github-pages`) et dans Settings → Pages.

En ligne de commande, avec la CLI GitHub (`gh`) connectée au compte propriétaire :

```bash
gh variable set DEMO_PAGES_ACTIVE --body true --repo mohamed-ali-akir/app-geometry-kids
gh workflow run demo.yml --repo mohamed-ali-akir/app-geometry-kids
```

(Passer la source de Pages à « GitHub Actions » se fait dans l'interface, à l'étape 1.)

## Voir la page en local avant de publier

Depuis la racine du dépôt (Python 3 suffit, rien à installer) :

```bash
mkdir -p site && cp -r docs/demo/. site/ && cp docs/fenetre-principale.png site/
python3 -m http.server --directory site 8000
```

Puis ouvrir <http://localhost:8000>. Le dossier `site/` est ignoré par git ; le supprimer quand on a fini.

## Mettre à jour la page

Modifier `docs/demo/index.html` (ou la capture `docs/fenetre-principale.png`) et fusionner dans `main` : le workflow republie tout seul, si la variable est active.

## Désactiver

Supprimer la variable `DEMO_PAGES_ACTIVE` (ou la mettre à autre chose que `true`). Pour retirer aussi la page déjà publiée : Settings → Pages → *Unpublish site*.

## Publier une nouvelle version de l'application

Le tag n'est pas créé par ce guide ni par le code : il se pose après la fusion de la pull request.

1. Dans `CHANGELOG.md`, renommer la section `## [Non publié]` en `## [1.1.0] - AAAA-MM-JJ` (la version choisie, la date du jour).
2. Fusionner dans `main`, puis poser le tag sur le commit de fusion :

   ```bash
   git switch main && git pull
   git tag -a v1.1.0 -m "Version 1.1.0"
   git push origin v1.1.0
   ```
3. Le workflow `release.yml` compile l'exécutable autonome, l'archive en zip et crée la release : ses notes sont le texte de la section `[1.1.0]` du CHANGELOG (GitHub génère les notes lui-même si la section n'existe pas).
