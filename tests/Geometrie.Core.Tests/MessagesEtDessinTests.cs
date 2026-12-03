using System.Globalization;
using Geometrie.Core;

namespace Geometrie.Core.Tests;

public class MessagesEtDessinTests
{
    private static ResultatValidation Resultat(bool perimetre, bool surface) =>
        new(perimetre, surface, 0, 0, null, null, false);

    [Fact]
    public void LEncouragementSuitLaReussite()
    {
        string[] reussites =
        [
            "Bravo champion ! Tu progresses super bien !",
            "Excellent travail, continue comme ça !",
            "Tu deviens un expert en géométrie !"
        ];

        string[] partiels =
        [
            "Bien joué, tu as trouvé une partie !",
            "Presque ! Tu es sur la bonne voie !",
            "Continue, tu vas y arriver !"
        ];
        string[] erreurs =
        [
            "Ce n'est pas grave, l'erreur aide à apprendre !",
            "Essaie encore, tu peux y arriver !",
            "Regarde la correction puis retente ta chance !"
        ];

        // Chaque cas a ses propres phrases : une réussite partielle n'est ni fêtée ni traitée comme un échec.
        for (int graine = 0; graine < 50; graine++)
        {
            Assert.Contains(MessagesJeu.Encouragement(Resultat(true, true), new Random(graine)), reussites);
            Assert.Contains(MessagesJeu.Encouragement(Resultat(true, false), new Random(graine)), partiels);
            Assert.Contains(MessagesJeu.Encouragement(Resultat(false, true), new Random(graine)), partiels);
            Assert.Contains(MessagesJeu.Encouragement(Resultat(false, false), new Random(graine)), erreurs);
        }
    }

    [Fact]
    public void LObjectifDuDernierMondeEstDeTerminerLAventure()
    {
        Assert.EndsWith("pour ouvrir le monde suivant !", MessagesJeu.ObjectifMonde(1, 0));
        Assert.EndsWith("pour terminer l'aventure !", MessagesJeu.ObjectifMonde(Aventure.NombreMondes, 2));
    }

    [Fact]
    public void UnMondeQuiADejaSesEtoilesNEnPrometPlus()
    {
        int toutes = Aventure.ReussitesParMonde;

        Assert.Contains("Réussis l'exercice pour gagner une étoile.", MessagesJeu.ConsigneExerciceMonde(1, toutes - 1), StringComparison.Ordinal);

        foreach (int niveau in Enumerable.Range(1, Aventure.NombreMondes))
        {
            Assert.DoesNotContain("gagner une étoile", MessagesJeu.ConsigneExerciceMonde(niveau, toutes), StringComparison.Ordinal);
            Assert.Contains("déjà ses 3 étoiles", MessagesJeu.ConsigneExerciceMonde(niveau, toutes), StringComparison.Ordinal);
            Assert.DoesNotContain("Objectif", MessagesJeu.ObjectifMonde(niveau, toutes), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void LeMessageDeProgressionAccordeEtListeLesBadges()
    {
        Assert.Equal("\n+5 points et +10 XP", MessagesJeu.Progression(new ProgressionResult(5, 10, false, [])));
        Assert.Equal("\n+0 point", MessagesJeu.Progression(new ProgressionResult(0, 0, false, [])));

        string message = MessagesJeu.Progression(new ProgressionResult(10, 20, true, [CatalogueBadges.Serie3]));
        Assert.Contains("Nouveau niveau atteint", message, StringComparison.Ordinal);
        Assert.Contains("🔥 Série de 3", message, StringComparison.Ordinal);
        Assert.Contains("Nouveau badge débloqué !", message, StringComparison.Ordinal);

        // Deux badges gagnés d'un coup (premier exercice et série de 3, par exemple) : le titre s'accorde.
        string deux = MessagesJeu.Progression(
            new ProgressionResult(10, 20, false, [CatalogueBadges.PremierExercice, CatalogueBadges.Serie3]));
        Assert.Contains("Nouveaux badges débloqués !", deux, StringComparison.Ordinal);
    }

    [Fact]
    public void LesBadgesSontAnnoncesPartoutParLaMemePhrase()
    {
        string aventurier = CatalogueBadges.AventurierDesFormes;

        Assert.Equal(string.Empty, MessagesJeu.NouveauxBadges([]));
        Assert.Equal($"\nNouveau badge débloqué ! {CatalogueBadges.Icone(aventurier)} {aventurier}", MessagesJeu.NouveauxBadges([aventurier]));
        Assert.EndsWith(
            MessagesJeu.NouveauxBadges([aventurier]),
            MessagesJeu.Aventure(new AventureResult(Aventure.NombreMondes, Aventure.ReussitesParMonde, true, false, true, true)),
            StringComparison.Ordinal);
    }

    [Fact]
    public void LesBadgesSontDecritsCommeUnDefiAFaire()
    {
        // La description s'affiche aussi sur un badge verrouillé : elle dit quoi faire, pas « Tu as terminé ».
        foreach (InfosBadge badge in CatalogueBadges.Tous)
        {
            Assert.DoesNotContain("Tu as", badge.Description, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void LeMessageDAventureAnnonceLeMondeSuivantEtLaFin()
    {
        string etoile = MessagesJeu.Aventure(new AventureResult(1, 3, true, true, false, false));
        Assert.Contains("le Village du Carré ★★★", etoile, StringComparison.Ordinal);
        Assert.Contains("Nouveau monde débloqué : la Forêt du Rectangle", etoile, StringComparison.Ordinal);

        Assert.Equal("\nLe Village du Carré a déjà ses 3 étoiles.", MessagesJeu.Aventure(new AventureResult(1, 3, false, false, false, false)));

        string fin = MessagesJeu.Aventure(new AventureResult(5, 3, true, false, true, true));
        Assert.Contains("terminé l'aventure", fin, StringComparison.Ordinal);
        Assert.Contains(CatalogueBadges.AventurierDesFormes, fin, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(2, "")]
    [InlineData(3, "\nSuper série !")]
    [InlineData(5, "\nIncroyable, tu es lancé !")]
    public void LaSerieEstFeteeA3Et5(int serie, string attendu)
    {
        Assert.Equal(attendu, MessagesJeu.Serie(serie));
    }

    [Theory]
    [InlineData(2.5, "2,5")]
    [InlineData(28.274333, "28,27")]
    [InlineData(4, "4")]
    public void LesNombresSontArrondisAuCentieme(double valeur, string attendu)
    {
        Assert.Equal(attendu, MessagesJeu.Nombre(valeur, CultureInfo.GetCultureInfo("fr-FR")));
    }

    [Theory]
    [InlineData(5, 5, 46)]       // petite forme : l'échelle est plafonnée
    [InlineData(10, 4, 25)]      // le plus grand côté fait 250 pixels
    [InlineData(1000, 1, 0.25)]
    [InlineData(0, 0, 1)]
    [InlineData(double.NaN, 3, 1)]
    public void LEchelleGardeLaFormeDansLaZoneDeDessin(double largeur, double hauteur, double attendue)
    {
        Assert.Equal(attendue, MiseAEchelle.Echelle(largeur, hauteur), 9);
    }

    [Theory]
    [InlineData(10, 4, 200, 20)]                 // zone étroite : le plus grand côté fait 200 pixels
    [InlineData(10, 4, 400, 25)]                 // zone large : on garde 250 pixels au plus
    [InlineData(5, 5, 100, 20)]                  // même une petite forme se réduit si la place manque
    [InlineData(10, 4, 0, 25)]                   // place inconnue : taille habituelle
    [InlineData(10, 4, double.NaN, 25)]
    public void LEchelleSeReduitQuandLaZoneDeDessinEstEtroite(double largeur, double hauteur, double place, double attendue)
    {
        Assert.Equal(attendue, MiseAEchelle.Echelle(largeur, hauteur, place), 9);
    }
}
