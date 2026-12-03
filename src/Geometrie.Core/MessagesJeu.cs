using System.Globalization;

namespace Geometrie.Core;

/// <summary>
/// Textes affichés à l'enfant après une réponse. Ils dépendent seulement des résultats du Core :
/// les construire ici permet de les tester sans ouvrir de fenêtre.
/// </summary>
public static class MessagesJeu
{
    private static readonly string[] MessagesReussite =
    [
        "Bravo champion ! Tu progresses super bien !",
        "Excellent travail, continue comme ça !",
        "Tu deviens un expert en géométrie !"
    ];

    private static readonly string[] MessagesPartiels =
    [
        "Bien joué, tu as trouvé une partie !",
        "Presque ! Tu es sur la bonne voie !",
        "Continue, tu vas y arriver !"
    ];

    private static readonly string[] MessagesErreur =
    [
        "Ce n'est pas grave, l'erreur aide à apprendre !",
        "Essaie encore, tu peux y arriver !",
        "Regarde la correction puis retente ta chance !"
    ];

    /// <summary>Phrase d'encouragement tirée au hasard selon la réussite.</summary>
    public static string Encouragement(ResultatValidation resultat, Random hasard)
    {
        ArgumentNullException.ThrowIfNull(resultat);
        ArgumentNullException.ThrowIfNull(hasard);

        string[] source = resultat.ToutCorrect ? MessagesReussite
            : resultat.UneReponseCorrecte ? MessagesPartiels
            : MessagesErreur;
        return source[hasard.Next(source.Length)];
    }

    /// <summary>Points, XP, niveau et badges gagnés, une information par ligne.</summary>
    public static string Progression(ProgressionResult resultat)
    {
        ArgumentNullException.ThrowIfNull(resultat);

        string message = $"\n+{resultat.PointsGagnes} point{(resultat.PointsGagnes > 1 ? "s" : string.Empty)}";

        if (resultat.XpGagne > 0)
        {
            message += $" et +{resultat.XpGagne} XP";
        }

        if (resultat.NiveauGagne)
        {
            message += "\n🏆 Nouveau niveau atteint !";
        }

        return message + NouveauxBadges(resultat.NouveauxBadges);
    }

    /// <summary>
    /// Annonce des badges gagnés, sur une ligne et accordée au nombre (« Nouveaux badges débloqués ! »),
    /// ou une chaîne vide s'il n'y en a aucun. Une seule phrase pour toutes les façons de gagner un badge.
    /// </summary>
    public static string NouveauxBadges(IReadOnlyCollection<string> badges)
    {
        ArgumentNullException.ThrowIfNull(badges);

        if (badges.Count == 0)
        {
            return string.Empty;
        }

        string liste = string.Join(", ", badges.Select(badge => $"{CatalogueBadges.Icone(badge)} {badge}"));
        return badges.Count > 1
            ? $"\nNouveaux badges débloqués ! {liste}"
            : $"\nNouveau badge débloqué ! {liste}";
    }

    /// <summary>Étoile gagnée, monde débloqué ou fin de l'aventure.</summary>
    public static string Aventure(AventureResult resultat)
    {
        ArgumentNullException.ThrowIfNull(resultat);

        string monde = Core.Aventure.NomDansUnePhrase(resultat.Niveau);

        if (!resultat.EtoileGagnee)
        {
            return $"\n{char.ToUpperInvariant(monde[0])}{monde[1..]} a déjà ses {Core.Aventure.ReussitesParMonde} étoiles.";
        }

        string message = $"\nBravo ! Tu as gagné une étoile dans {monde} {Core.Aventure.Etoiles(resultat.Reussites)}";

        if (resultat.NiveauSuivantDebloque)
        {
            message += $"\nSuper ! Nouveau monde débloqué : {Core.Aventure.NomDansUnePhrase(resultat.Niveau + 1)} !";
        }

        if (resultat.AventureTerminee)
        {
            message += "\nFélicitations ! Tu as terminé l'aventure des formes ! 🏆";
        }

        if (resultat.BadgeDebloque)
        {
            message += NouveauxBadges([CatalogueBadges.AventurierDesFormes]);
        }

        return message;
    }

    /// <summary>
    /// Mot de la mascotte à l'entrée d'un monde : le dernier monde n'en ouvre pas d'autre, il termine l'aventure.
    /// Un monde qui a déjà toutes ses étoiles n'a plus d'objectif : il se rejoue pour s'entraîner.
    /// </summary>
    public static string ObjectifMonde(int niveau, int reussites)
    {
        string monde = Core.Aventure.NomDansUnePhrase(niveau);

        if (reussites >= Core.Aventure.ReussitesParMonde)
        {
            return $"Bienvenue dans {monde}. Tu as déjà ses {Core.Aventure.ReussitesParMonde} étoiles : rejoue autant que tu veux !";
        }

        string objectif = niveau == Core.Aventure.NombreMondes ? "terminer l'aventure" : "ouvrir le monde suivant";
        return $"Bienvenue dans {monde}. Objectif : {Core.Aventure.ReussitesParMonde} réussites pour {objectif} !";
    }

    /// <summary>Consigne d'un exercice de l'aventure : pas d'étoile promise dans un monde qui les a déjà toutes.</summary>
    public static string ConsigneExerciceMonde(int niveau, int reussites)
    {
        string monde = Core.Aventure.NomDansUnePhrase(niveau);
        string etoile = reussites >= Core.Aventure.ReussitesParMonde
            ? $"Ce monde a déjà ses {Core.Aventure.ReussitesParMonde} étoiles : tu t'entraînes pour le plaisir."
            : "Réussis l'exercice pour gagner une étoile.";
        return $"Mode Aventure : {monde} ! {etoile} Ensuite, clique sur Suivant.";
    }

    /// <summary>Petit mot quand la série atteint 3 ou 5 réussites, sinon une chaîne vide.</summary>
    public static string Serie(int serieActuelle) => serieActuelle switch
    {
        3 => "\nSuper série !",
        5 => "\nIncroyable, tu es lancé !",
        _ => string.Empty
    };

    /// <summary>Nombre arrondi au centième, sans zéros inutiles (« 2,5 » et non « 2,50 »).</summary>
    public static string Nombre(double valeur, CultureInfo? culture = null) =>
        Math.Round(valeur, 2).ToString("0.##", culture ?? CultureInfo.CurrentCulture);
}
