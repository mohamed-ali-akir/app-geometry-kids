namespace Geometrie.Core;

/// <summary>CaseGrille de la grille du Snake (0, 0 en haut à gauche).</summary>
public readonly record struct CaseGrille(int X, int Y);

public enum ResultatDeplacement
{
    /// <summary>Le serpent a avancé d'une case.</summary>
    Avance,

    /// <summary>Le serpent a mangé une pomme : il grandit d'une case et le score augmente.</summary>
    PommeMangee,

    /// <summary>Le serpent a touché un mur ou son propre corps : la partie est finie.</summary>
    Perdu
}

/// <summary>
/// Règles du mini-jeu Snake : déplacement, collisions, pommes et score. La fenêtre ne fait qu'appeler
/// <see cref="Avancer"/> à chaque tic de son minuteur et dessiner <see cref="Serpent"/> et <see cref="Pommes"/>.
/// </summary>
public sealed class JeuSnake
{
    public const int TailleGrilleParDefaut = 18;
    public const int NombrePommesParDefaut = 3;

    private readonly List<CaseGrille> serpent = [];
    private readonly List<CaseGrille> pommes = [];
    private readonly Random hasard;

    private CaseGrille direction;
    private CaseGrille prochaineDirection;

    public JeuSnake(Random? hasard = null, int tailleGrille = TailleGrilleParDefaut, int nombrePommes = NombrePommesParDefaut)
    {
        // Le serpent de départ fait 3 cases : en dessous de 4 cases de côté, il ne tient pas dans la grille.
        ArgumentOutOfRangeException.ThrowIfLessThan(tailleGrille, 4);
        ArgumentOutOfRangeException.ThrowIfNegative(nombrePommes);

        this.hasard = hasard ?? Random.Shared;
        TailleGrille = tailleGrille;
        NombrePommes = nombrePommes;
        Demarrer();
    }

    public int TailleGrille { get; }

    public int NombrePommes { get; }

    /// <summary>Cases du serpent, de la tête (indice 0) à la queue.</summary>
    public IReadOnlyList<CaseGrille> Serpent => serpent;

    public IReadOnlyList<CaseGrille> Pommes => pommes;

    public CaseGrille Tete => serpent[0];

    /// <summary>Direction du dernier déplacement : (1, 0) vers la droite, (0, -1) vers le haut…</summary>
    public CaseGrille Direction => direction;

    public int Score { get; private set; }

    public bool PartieTerminee { get; private set; }

    /// <summary>Remet le serpent au milieu de la grille, vers la droite, avec un score nul.</summary>
    public void Demarrer()
    {
        // Au moins 2 : la queue est 2 cases derrière la tête. Sur une grille de 4 ou 5 cases,
        // TailleGrille / 2 - 1 vaut 1 et plaçait la queue hors de la grille (X = -1).
        int milieuX = Math.Max(TailleGrille / 2 - 1, 2);
        int milieuY = TailleGrille / 2;

        serpent.Clear();
        serpent.Add(new CaseGrille(milieuX, milieuY));
        serpent.Add(new CaseGrille(milieuX - 1, milieuY));
        serpent.Add(new CaseGrille(milieuX - 2, milieuY));
        direction = new CaseGrille(1, 0);
        prochaineDirection = direction;
        Score = 0;
        PartieTerminee = false;
        pommes.Clear();
        CompleterPommes();
    }

    /// <summary>
    /// Demande un changement de direction pour le prochain déplacement. Un demi-tour est refusé
    /// (le serpent se mordrait tout de suite) : renvoie alors <c>false</c>.
    /// </summary>
    public bool ChangerDirection(int dx, int dy)
    {
        bool unPas = Math.Abs(dx) + Math.Abs(dy) == 1;
        bool demiTour = dx + direction.X == 0 && dy + direction.Y == 0;

        if (!unPas || demiTour)
        {
            return false;
        }

        prochaineDirection = new CaseGrille(dx, dy);
        return true;
    }

    /// <summary>Fait avancer le serpent d'une case dans la direction demandée.</summary>
    public ResultatDeplacement Avancer()
    {
        if (PartieTerminee)
        {
            return ResultatDeplacement.Perdu;
        }

        direction = prochaineDirection;
        var nouvelleTete = new CaseGrille(Tete.X + direction.X, Tete.Y + direction.Y);
        int pommeMangee = pommes.IndexOf(nouvelleTete);

        // Sans pomme, la queue avance en même temps que la tête : sa case se libère et n'est pas un obstacle.
        int casesQuiRestent = pommeMangee >= 0 ? serpent.Count : serpent.Count - 1;

        if (!EstDansLaGrille(nouvelleTete) || serpent.Take(casesQuiRestent).Contains(nouvelleTete))
        {
            PartieTerminee = true;
            return ResultatDeplacement.Perdu;
        }

        serpent.Insert(0, nouvelleTete);

        if (pommeMangee < 0)
        {
            serpent.RemoveAt(serpent.Count - 1);
            return ResultatDeplacement.Avance;
        }

        Score++;
        pommes.RemoveAt(pommeMangee);
        CompleterPommes();
        return ResultatDeplacement.PommeMangee;
    }

    /// <summary>Remplace les pommes par celles données (pour les tests, qui ont besoin de pommes à une place connue).</summary>
    internal void PlacerPommes(params CaseGrille[] positions)
    {
        pommes.Clear();
        pommes.AddRange(positions);
    }

    private bool EstDansLaGrille(CaseGrille position) =>
        position.X >= 0 && position.X < TailleGrille && position.Y >= 0 && position.Y < TailleGrille;

    private void CompleterPommes()
    {
        // Sans cette limite, la recherche d'une case libre ne s'arrêterait jamais si le serpent remplissait la grille.
        int casesLibres = TailleGrille * TailleGrille - serpent.Count - pommes.Count;
        int aAjouter = Math.Min(NombrePommes - pommes.Count, casesLibres);

        for (int i = 0; i < aAjouter; i++)
        {
            CaseGrille nouvellePomme;

            do
            {
                nouvellePomme = new CaseGrille(hasard.Next(TailleGrille), hasard.Next(TailleGrille));
            }
            while (serpent.Contains(nouvellePomme) || pommes.Contains(nouvellePomme));

            pommes.Add(nouvellePomme);
        }
    }
}
