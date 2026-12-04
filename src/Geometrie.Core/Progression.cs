using System.Text;

namespace Geometrie.Core;

/// <summary>
/// Progression de l'enfant (score, niveau, badges, Mode Aventure). Elle est enregistrée telle quelle en JSON :
/// garder les noms des propriétés, et passer par <see cref="Normaliser"/> après chaque chargement.
/// </summary>
public class Progression
{
    public const int VersionActuelle = 2;
    public const int XpParNiveau = 100;
    public const int ReussitesPourExpert = 3;

    /// <summary>Points en plus d'un défi rapide tout juste : la fenêtre annonce cette même valeur.</summary>
    public const int BonusDefiRapide = 5;

    /// <summary>
    /// Plafond des compteurs relus dans une sauvegarde : un fichier modifié à la main ne peut pas les faire
    /// déborder (un <c>int</c> qui dépasse sa limite devient négatif).
    /// </summary>
    public const int CompteurMax = 1_000_000_000;

    /// <summary>
    /// Version du format de sauvegarde, pour pouvoir migrer les anciennes sauvegardes. Une sauvegarde écrite
    /// avant l'ajout de ce champ ne le contient pas : elle doit se relire en version 1, pas en version actuelle,
    /// sinon une future migration ne la reconnaîtrait pas. <see cref="DepotProgression.Sauvegarder"/> écrit
    /// toujours la version actuelle.
    /// </summary>
    public int Version { get; set; } = 1;
    public int Score { get; set; }
    public int Niveau { get; set; } = 1;
    public int XP { get; set; }
    public int SerieActuelle { get; set; }
    public int MeilleureSerie { get; set; }
    public int ExercicesValides { get; set; }
    public int ReussitesParfaites { get; set; }
    public List<string> Badges { get; set; } = [];

    /// <summary>Réussites parfaites par forme, indexées par le nom affiché de la forme (« Carré »…).</summary>
    public Dictionary<string, int> ReussitesParForme { get; set; } = [];
    public Dictionary<int, int> ReussitesAventure { get; set; } = [];

    public ProgressionResult EnregistrerResultat(
        TypeForme forme,
        bool perimetreCorrect,
        bool surfaceCorrect,
        bool defiRapide,
        bool formuleUtilisee = false)
    {
        bool toutCorrect = perimetreCorrect && surfaceCorrect;
        bool uneReponseCorrecte = perimetreCorrect || surfaceCorrect;
        int points = toutCorrect ? 10 : uneReponseCorrecte ? 5 : 0;
        int xpGagne = toutCorrect ? 20 : uneReponseCorrecte ? 10 : 0;

        if (formuleUtilisee)
        {
            xpGagne /= 2;
        }

        if (toutCorrect && defiRapide)
        {
            points += BonusDefiRapide;
        }

        Score += points;
        XP += xpGagne;
        ExercicesValides++;

        if (toutCorrect)
        {
            string nom = CatalogueFormes.Infos(forme).Nom;
            SerieActuelle++;
            MeilleureSerie = Math.Max(MeilleureSerie, SerieActuelle);
            ReussitesParfaites++;
            ReussitesParForme[nom] = ReussitesParForme.GetValueOrDefault(nom) + 1;
        }
        else
        {
            SerieActuelle = 0;
        }

        bool niveauGagne = false;
        while (XP >= XpParNiveau)
        {
            XP -= XpParNiveau;
            Niveau++;
            niveauGagne = true;
        }

        List<string> nouveauxBadges = DebloquerBadges();

        return new ProgressionResult(points, xpGagne, niveauGagne, nouveauxBadges);
    }

    public void Reinitialiser()
    {
        Score = 0;
        Niveau = 1;
        XP = 0;
        SerieActuelle = 0;
        MeilleureSerie = 0;
        ExercicesValides = 0;
        ReussitesParfaites = 0;
        Badges.Clear();
        ReussitesParForme.Clear();
        ReussitesAventure.Clear();
    }

    /// <summary>
    /// Badge du mini-jeu secret : il donne aussi un niveau, une seule fois. Renvoie les badges débloqués
    /// (Petit filou, plus « Niveau 5 » si ce niveau l'atteint), ou null si le badge était déjà là.
    /// </summary>
    public IReadOnlyList<string>? DebloquerPetitFilou()
    {
        if (Badges.Contains(CatalogueBadges.PetitFilou))
        {
            return null;
        }

        Badges.Add(CatalogueBadges.PetitFilou);
        Niveau++;
        return [CatalogueBadges.PetitFilou, .. DebloquerBadges()];
    }

    public bool NiveauAventureDebloque(int niveau)
    {
        if (!Aventure.Existe(niveau))
        {
            return false;
        }

        return niveau == 1 || ReussitesNiveauAventure(niveau - 1) >= Aventure.ReussitesParMonde;
    }

    public int ReussitesNiveauAventure(int niveau)
    {
        if (!Aventure.Existe(niveau))
        {
            return 0;
        }

        return Math.Clamp(ReussitesAventure.GetValueOrDefault(niveau), 0, Aventure.ReussitesParMonde);
    }

    public AventureResult EnregistrerReussiteAventure(int niveau)
    {
        bool dernierMonde = niveau == Aventure.NombreMondes;

        if (!NiveauAventureDebloque(niveau))
        {
            return new AventureResult(niveau, ReussitesNiveauAventure(niveau), false, false, false, false);
        }

        int avant = ReussitesNiveauAventure(niveau);

        // Monde rejoué alors qu'il a déjà ses étoiles : rien ne change. Même pour le dernier monde,
        // l'aventure n'est pas « terminée » une seconde fois (sinon l'enfant en sortait dès le premier exercice).
        if (avant >= Aventure.ReussitesParMonde)
        {
            return new AventureResult(niveau, avant, false, false, false, false);
        }

        int apres = avant + 1;
        ReussitesAventure[niveau] = apres;

        bool mondeTermine = apres == Aventure.ReussitesParMonde;
        bool niveauSuivantDebloque = mondeTermine && !dernierMonde;
        bool aventureTerminee = mondeTermine && dernierMonde;
        bool badgeDebloque = false;

        if (aventureTerminee && !Badges.Contains(CatalogueBadges.AventurierDesFormes))
        {
            Badges.Add(CatalogueBadges.AventurierDesFormes);
            badgeDebloque = true;
        }

        return new AventureResult(niveau, apres, true, niveauSuivantDebloque, aventureTerminee, badgeDebloque);
    }

    /// <summary>
    /// Remet une progression chargée depuis le disque dans un état cohérent : listes absentes, valeurs négatives
    /// ou trop grandes, badges inconnus ou en double, ancien encodage des accents.
    /// </summary>
    public void Normaliser()
    {
        Badges ??= [];
        ReussitesParForme ??= [];
        ReussitesAventure ??= [];

        Score = Math.Clamp(Score, 0, CompteurMax);
        ExercicesValides = Math.Clamp(ExercicesValides, 0, CompteurMax);
        ReussitesParfaites = Math.Clamp(ReussitesParfaites, 0, ExercicesValides);

        // Une série ne compte que des réussites parfaites : elle ne peut pas en avoir plus que le total.
        SerieActuelle = Math.Clamp(SerieActuelle, 0, ReussitesParfaites);
        MeilleureSerie = Math.Clamp(MeilleureSerie, SerieActuelle, ReussitesParfaites);

        // Une division plutôt qu'une boucle : un XP énorme dans le fichier ne bloque pas le chargement.
        XP = Math.Max(0, XP);
        long niveauCalcule = (long)Math.Max(1, Niveau) + XP / XpParNiveau;
        Niveau = (int)Math.Min(niveauCalcule, CompteurMax);
        XP %= XpParNiveau;

        HashSet<string> badgesConnus = [.. CatalogueBadges.Tous.Select(badge => badge.Nom)];
        Badges = [.. Badges
            .OfType<string>()
            .Select(badge => ReparerEncodage(badge, badgesConnus))
            .Where(badgesConnus.Contains)
            .Distinct()];

        ReussitesParForme = NormaliserReussitesParForme(ReussitesParForme, ReussitesParfaites);

        foreach (int niveau in ReussitesAventure.Keys.ToList())
        {
            if (Aventure.Existe(niveau))
            {
                ReussitesAventure[niveau] = Math.Clamp(ReussitesAventure[niveau], 0, Aventure.ReussitesParMonde);
            }
            else
            {
                ReussitesAventure.Remove(niveau);
            }
        }

        // Un monde ne se joue qu'après tous les précédents : les étoiles d'un monde placé après un monde
        // inachevé viennent d'un fichier modifié à la main, elles sont retirées.
        bool mondesPrecedentsTermines = true;

        for (int niveau = 1; niveau <= Aventure.NombreMondes; niveau++)
        {
            if (!mondesPrecedentsTermines)
            {
                ReussitesAventure.Remove(niveau);
                continue;
            }

            mondesPrecedentsTermines = ReussitesNiveauAventure(niveau) >= Aventure.ReussitesParMonde;
        }

        Version = VersionActuelle;
    }

    /// <summary>
    /// Garde seulement les formes connues, avec des valeurs bornées : ensemble, les formes ne peuvent pas avoir
    /// plus de réussites parfaites que le total. Si elles en ont trop, les plus grandes valeurs (les plus
    /// suspectes) sont réduites d'abord. Une clé enregistrée avec l'ancien encodage des accents (« CarrÃ© »)
    /// est réparée au lieu d'être perdue.
    /// </summary>
    private static Dictionary<string, int> NormaliserReussitesParForme(Dictionary<string, int> reussites, int reussitesParfaites)
    {
        HashSet<string> formesConnues = [.. CatalogueFormes.Toutes.Select(forme => forme.Nom)];
        var lues = new Dictionary<string, int>();

        foreach ((string cle, int valeur) in reussites)
        {
            string forme = ReparerEncodage(cle, formesConnues);

            if (formesConnues.Contains(forme))
            {
                lues[forme] = Math.Max(lues.GetValueOrDefault(forme), Math.Clamp(valeur, 0, reussitesParfaites));
            }
        }

        var resultat = new Dictionary<string, int>();
        int restant = reussitesParfaites;

        // OrderBy est stable : à valeur égale, l'ordre du catalogue décide, le résultat ne dépend pas du fichier.
        foreach (InfosForme forme in CatalogueFormes.Toutes.Where(forme => lues.ContainsKey(forme.Nom)).OrderBy(forme => lues[forme.Nom]))
        {
            int valeur = Math.Min(lues[forme.Nom], restant);
            resultat[forme.Nom] = valeur;
            restant -= valeur;
        }

        return resultat;
    }

    /// <summary>
    /// Répare un nom enregistré avec l'ancien encodage des accents (« SÃ©rie de 3 » au lieu de « Série de 3 »).
    /// Un nom déjà connu est gardé tel quel.
    /// </summary>
    private static string ReparerEncodage(string nom, HashSet<string> nomsConnus) =>
        nomsConnus.Contains(nom) ? nom : Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(nom));

    private List<string> DebloquerBadges()
    {
        var nouveauxBadges = new List<string>();

        AjouterBadge(CatalogueBadges.PremierExercice, ExercicesValides >= 1, nouveauxBadges);
        AjouterBadge(CatalogueBadges.TroisBonnesReponses, ReussitesParfaites >= 3, nouveauxBadges);

        foreach (InfosForme forme in CatalogueFormes.Toutes)
        {
            bool expert = ReussitesParForme.GetValueOrDefault(forme.Nom) >= ReussitesPourExpert;
            AjouterBadge(CatalogueBadges.Expert(forme.Type), expert, nouveauxBadges);
        }

        AjouterBadge(CatalogueBadges.Serie3, MeilleureSerie >= 3, nouveauxBadges);
        AjouterBadge(CatalogueBadges.Serie5, MeilleureSerie >= 5, nouveauxBadges);
        AjouterBadge(CatalogueBadges.Niveau5, Niveau >= 5, nouveauxBadges);

        return nouveauxBadges;
    }

    private void AjouterBadge(string badge, bool condition, List<string> nouveauxBadges)
    {
        if (!condition || Badges.Contains(badge))
        {
            return;
        }

        Badges.Add(badge);
        nouveauxBadges.Add(badge);
    }
}

public sealed record ProgressionResult(int PointsGagnes, int XpGagne, bool NiveauGagne, IReadOnlyList<string> NouveauxBadges);

public sealed record AventureResult(
    int Niveau,
    int Reussites,
    bool EtoileGagnee,
    bool NiveauSuivantDebloque,
    bool AventureTerminee,
    bool BadgeDebloque);
