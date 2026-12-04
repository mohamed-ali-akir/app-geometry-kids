using System.Text;
using Geometrie.Core;

namespace Geometrie.Core.Tests;

public class ProgressionTests
{
    [Fact]
    public void UneReussiteParfaiteDonneDixPointsEtVingtXp()
    {
        var progression = new Progression();

        ProgressionResult resultat = progression.EnregistrerResultat(TypeForme.Carre, true, true, defiRapide: false);

        Assert.Equal(10, progression.Score);
        Assert.Equal(20, progression.XP);
        Assert.Equal(1, progression.SerieActuelle);
        Assert.Equal(10, resultat.PointsGagnes);
        Assert.Contains(CatalogueBadges.PremierExercice, progression.Badges);
    }

    [Fact]
    public void UneReussitePartielleDonneLaMoitieEtCasseLaSerie()
    {
        var progression = new Progression();
        progression.EnregistrerResultat(TypeForme.Carre, true, true, defiRapide: false);

        progression.EnregistrerResultat(TypeForme.Carre, true, false, defiRapide: false);

        Assert.Equal(15, progression.Score);
        Assert.Equal(30, progression.XP);
        Assert.Equal(0, progression.SerieActuelle);
        Assert.Equal(1, progression.MeilleureSerie);
    }

    [Fact]
    public void LaFormuleDiviseLXpParDeuxMaisPasLeScore()
    {
        var progression = new Progression();

        ProgressionResult resultat = progression.EnregistrerResultat(TypeForme.Cercle, true, true, defiRapide: false, formuleUtilisee: true);

        Assert.Equal(10, progression.Score);
        Assert.Equal(10, resultat.XpGagne);
    }

    [Fact]
    public void LeDefiRapideDonneCinqPointsBonusSeulementSiToutEstJuste()
    {
        var progression = new Progression();

        progression.EnregistrerResultat(TypeForme.Carre, true, false, defiRapide: true);
        Assert.Equal(5, progression.Score);

        progression.EnregistrerResultat(TypeForme.Carre, true, true, defiRapide: true);
        Assert.Equal(20, progression.Score);
    }

    [Fact]
    public void CentXpFontGagnerUnNiveauEtLeSurplusEstGarde()
    {
        var progression = new Progression();

        for (int i = 0; i < 6; i++)
        {
            progression.EnregistrerResultat(TypeForme.Carre, true, true, defiRapide: false);
        }

        Assert.Equal(2, progression.Niveau);
        Assert.Equal(20, progression.XP);
    }

    [Fact]
    public void LesBadgesDeSerieEtDExpertSeDebloquent()
    {
        var progression = new Progression();

        for (int i = 0; i < 3; i++)
        {
            progression.EnregistrerResultat(TypeForme.Carre, true, true, defiRapide: false);
        }

        Assert.Contains(CatalogueBadges.TroisBonnesReponses, progression.Badges);
        Assert.Contains("Expert carré", progression.Badges);
        Assert.Contains(CatalogueBadges.Serie3, progression.Badges);
        Assert.DoesNotContain(CatalogueBadges.Serie5, progression.Badges);

        progression.EnregistrerResultat(TypeForme.Triangle, true, true, defiRapide: false);
        progression.EnregistrerResultat(TypeForme.Rectangle, true, true, defiRapide: false);

        Assert.Contains(CatalogueBadges.Serie5, progression.Badges);
        Assert.DoesNotContain("Expert triangle", progression.Badges);
    }

    [Fact]
    public void LesReussitesParFormeGardentLeNomAfficheCommeCle()
    {
        // Les anciennes sauvegardes utilisent « Carré » comme clé : il ne faut pas en changer.
        var progression = new Progression();

        progression.EnregistrerResultat(TypeForme.Carre, true, true, defiRapide: false);

        Assert.Equal(1, progression.ReussitesParForme["Carré"]);
    }

    [Fact]
    public void LeBadgeSecretDonneUnNiveauUneSeuleFois()
    {
        var progression = new Progression();

        Assert.Equal([CatalogueBadges.PetitFilou], progression.DebloquerPetitFilou());
        Assert.Null(progression.DebloquerPetitFilou());
        Assert.Equal(2, progression.Niveau);
        Assert.Contains(CatalogueBadges.PetitFilou, progression.Badges);
    }

    [Fact]
    public void LeNiveauGagneParLeBadgeSecretPeutDebloquerLeBadgeNiveau5()
    {
        var progression = new Progression { Niveau = 4 };

        // Le badge « Niveau 5 » est aussi renvoyé, pour que la fenêtre l'annonce.
        Assert.Equal([CatalogueBadges.PetitFilou, CatalogueBadges.Niveau5], progression.DebloquerPetitFilou());
        Assert.Contains(CatalogueBadges.Niveau5, progression.Badges);
    }

    [Fact]
    public void LAventureSeDebloqueMondeParMonde()
    {
        var progression = new Progression();

        Assert.True(progression.NiveauAventureDebloque(1));
        Assert.False(progression.NiveauAventureDebloque(2));
        Assert.False(progression.NiveauAventureDebloque(0));
        Assert.False(progression.NiveauAventureDebloque(6));

        AventureResult premiere = progression.EnregistrerReussiteAventure(1);
        Assert.True(premiere.EtoileGagnee);
        Assert.Equal(1, progression.ReussitesNiveauAventure(1));

        progression.EnregistrerReussiteAventure(1);
        AventureResult troisieme = progression.EnregistrerReussiteAventure(1);

        Assert.True(troisieme.NiveauSuivantDebloque);
        Assert.True(progression.NiveauAventureDebloque(2));

        AventureResult enTrop = progression.EnregistrerReussiteAventure(1);
        Assert.False(enTrop.EtoileGagnee);
        Assert.Equal(3, progression.ReussitesNiveauAventure(1));
    }

    [Fact]
    public void UnMondeVerrouilleNeDonnePasDEtoile()
    {
        var progression = new Progression();

        AventureResult resultat = progression.EnregistrerReussiteAventure(3);

        Assert.False(resultat.EtoileGagnee);
        Assert.Equal(0, progression.ReussitesNiveauAventure(3));
    }

    [Fact]
    public void TerminerLAventureDonneLeBadgeFinal()
    {
        var progression = new Progression();

        AventureResult? dernier = null;
        for (int niveau = 1; niveau <= Aventure.NombreMondes; niveau++)
        {
            for (int i = 0; i < Aventure.ReussitesParMonde; i++)
            {
                dernier = progression.EnregistrerReussiteAventure(niveau);
            }
        }

        Assert.NotNull(dernier);
        Assert.True(dernier.AventureTerminee);
        Assert.True(dernier.BadgeDebloque);
        Assert.Contains(CatalogueBadges.AventurierDesFormes, progression.Badges);
    }

    [Fact]
    public void ReinitialiserRemetToutAZero()
    {
        var progression = new Progression();
        progression.EnregistrerResultat(TypeForme.Carre, true, true, defiRapide: false);
        progression.EnregistrerReussiteAventure(1);
        progression.DebloquerPetitFilou();

        progression.Reinitialiser();

        Assert.Equal(0, progression.Score);
        Assert.Equal(1, progression.Niveau);
        Assert.Equal(0, progression.XP);
        Assert.Equal(0, progression.SerieActuelle);
        Assert.Empty(progression.Badges);
        Assert.Equal(0, progression.ReussitesNiveauAventure(1));
        Assert.False(progression.NiveauAventureDebloque(2));
    }

    [Fact]
    public void NormaliserRepareUneProgressionIncoherente()
    {
        var progression = new Progression
        {
            Version = 1,
            Score = -5,
            Niveau = 0,
            XP = 250,
            SerieActuelle = 4,
            MeilleureSerie = 2,
            ExercicesValides = 3,
            ReussitesParfaites = 10,
            Badges = ["3 bonnes rÃ©ponses", "Badge inventé", CatalogueBadges.Serie3, CatalogueBadges.Serie3],
            ReussitesParForme = new() { ["Carré"] = -2 },
            ReussitesAventure = new() { [1] = 9, [42] = 3 },
        };

        progression.Normaliser();

        Assert.Equal(Progression.VersionActuelle, progression.Version);
        Assert.Equal(0, progression.Score);
        Assert.Equal(3, progression.Niveau);
        Assert.Equal(50, progression.XP);
        Assert.Equal(3, progression.ReussitesParfaites);
        Assert.Equal(3, progression.SerieActuelle);
        Assert.Equal(3, progression.MeilleureSerie);
        Assert.Equal([CatalogueBadges.TroisBonnesReponses, CatalogueBadges.Serie3], progression.Badges);
        Assert.Equal(0, progression.ReussitesParForme["Carré"]);
        Assert.Equal(3, progression.ReussitesAventure[1]);
        Assert.False(progression.ReussitesAventure.ContainsKey(42));
    }

    [Fact]
    public void NormaliserBorneLesCompteursEnormesSansBoucler()
    {
        var progression = new Progression
        {
            Score = int.MaxValue,
            Niveau = int.MaxValue,
            XP = int.MaxValue,
            ExercicesValides = int.MaxValue,
            ReussitesParfaites = int.MaxValue,
            MeilleureSerie = int.MaxValue,
        };

        progression.Normaliser();

        Assert.Equal(Progression.CompteurMax, progression.Score);
        Assert.Equal(Progression.CompteurMax, progression.Niveau);
        Assert.InRange(progression.XP, 0, Progression.XpParNiveau - 1);
        Assert.Equal(Progression.CompteurMax, progression.MeilleureSerie);

        // Les gains suivants ne font pas déborder les compteurs dans le négatif. L'XP est mise juste sous un
        // niveau : sans cela, le gain ne faisait pas monter de niveau et le test ne prouvait rien sur Niveau.
        progression.XP = Progression.XpParNiveau - 1;
        ProgressionResult gain = progression.EnregistrerResultat(TypeForme.Carre, true, true, defiRapide: true);
        Assert.True(gain.NiveauGagne);
        Assert.True(progression.Score > 0);
        Assert.True(progression.Niveau > 0);
    }

    [Fact]
    public void NormaliserGardeSeulementLesFormesConnues()
    {
        var progression = new Progression
        {
            ExercicesValides = int.MaxValue,
            ReussitesParfaites = int.MaxValue,
            ReussitesParForme = new() { ["CarrÃ©"] = 2, ["Hexagone"] = 5, ["Triangle"] = 1, ["Cercle"] = int.MaxValue },
        };

        progression.Normaliser();

        Assert.Equal(3, progression.ReussitesParForme.Count);
        Assert.Equal(2, progression.ReussitesParForme["Carré"]);
        Assert.Equal(1, progression.ReussitesParForme["Triangle"]);

        // La somme ne dépasse pas le total : la plus grande valeur cède la place aux autres.
        Assert.Equal(Progression.CompteurMax - 3, progression.ReussitesParForme["Cercle"]);
    }

    [Fact]
    public void NormaliserRelieLesSeriesEtLesFormesAuxExercicesValides()
    {
        var progression = new Progression
        {
            ExercicesValides = 2,
            ReussitesParfaites = 2,
            SerieActuelle = 50,
            MeilleureSerie = 80,
            ReussitesParForme = new() { ["Carré"] = 40, ["Cercle"] = 1 },
        };

        progression.Normaliser();

        Assert.Equal(2, progression.SerieActuelle);
        Assert.Equal(2, progression.MeilleureSerie);

        // 2 réussites parfaites en tout : Carré (40, la valeur suspecte) est réduit, Cercle garde la sienne.
        Assert.Equal(1, progression.ReussitesParForme["Carré"]);
        Assert.Equal(1, progression.ReussitesParForme["Cercle"]);
        Assert.Equal(progression.ReussitesParfaites, progression.ReussitesParForme.Values.Sum());
    }

    [Fact]
    public void NormaliserRepareLAncienEncodageDeTousLesBadges()
    {
        // Les anciennes sauvegardes écrivaient les accents en Latin-1 : « Série de 3 » devenait « SÃ©rie de 3 ».
        string[] accentues = [CatalogueBadges.TroisBonnesReponses, CatalogueBadges.Serie3, CatalogueBadges.Serie5, CatalogueBadges.Expert(TypeForme.Carre)];
        var progression = new Progression
        {
            ExercicesValides = 10,
            ReussitesParfaites = 10,
            MeilleureSerie = 5,
            Badges = [.. accentues.Select(badge => Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(badge)))],
        };

        progression.Normaliser();

        Assert.Equal(accentues, progression.Badges);
    }

    [Fact]
    public void NormaliserRetireLesEtoilesDUnMondeQuiSuitUnMondeInacheve()
    {
        // Fichier modifié à la main : le monde 4 a des étoiles alors que le monde 2 n'est pas terminé.
        var progression = new Progression
        {
            ReussitesAventure = new() { [1] = 3, [2] = 1, [3] = 3, [4] = 2 },
        };

        progression.Normaliser();

        Assert.Equal(3, progression.ReussitesNiveauAventure(1));
        Assert.Equal(1, progression.ReussitesNiveauAventure(2));
        Assert.False(progression.ReussitesAventure.ContainsKey(3));
        Assert.False(progression.ReussitesAventure.ContainsKey(4));
        Assert.True(progression.NiveauAventureDebloque(2));
        Assert.False(progression.NiveauAventureDebloque(3));
        Assert.False(progression.NiveauAventureDebloque(4));
    }

    [Fact]
    public void NormaliserGardeUneAventureJoueeDansLOrdre()
    {
        var progression = new Progression
        {
            ReussitesAventure = new() { [1] = 3, [2] = 3, [3] = 2 },
        };

        progression.Normaliser();

        Assert.Equal(2, progression.ReussitesNiveauAventure(3));
        Assert.True(progression.NiveauAventureDebloque(3));
        Assert.False(progression.NiveauAventureDebloque(4));
    }

    [Fact]
    public void LeCatalogueDesBadgesNAPasDeDoublon()
    {
        Assert.Equal(12, CatalogueBadges.Tous.Count);
        Assert.Equal(CatalogueBadges.Tous.Count, CatalogueBadges.Tous.Select(badge => badge.Nom).Distinct().Count());
        Assert.Contains(CatalogueBadges.Tous, badge => badge.Nom == "Expert ellipse" && badge.Description == "Réussis 3 ellipses.");
    }
}
