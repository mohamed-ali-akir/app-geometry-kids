using Geometrie.Core;

namespace Geometrie.Core.Tests;

public class JeuSnakeTests
{
    [Fact]
    public void LaPartieCommenceAuMilieuVersLaDroite()
    {
        var jeu = new JeuSnake(new Random(1));

        Assert.Equal([new CaseGrille(8, 9), new CaseGrille(7, 9), new CaseGrille(6, 9)], jeu.Serpent);
        Assert.Equal(new CaseGrille(1, 0), jeu.Direction);
        Assert.Equal(0, jeu.Score);
        Assert.False(jeu.PartieTerminee);
        Assert.Equal(JeuSnake.NombrePommesParDefaut, jeu.Pommes.Count);
    }

    [Fact]
    public void LeSerpentAvanceDUneCaseSansGrandir()
    {
        var jeu = new JeuSnake(new Random(1), nombrePommes: 0);

        Assert.Equal(ResultatDeplacement.Avance, jeu.Avancer());

        Assert.Equal([new CaseGrille(9, 9), new CaseGrille(8, 9), new CaseGrille(7, 9)], jeu.Serpent);
    }

    [Fact]
    public void ToucherUnMurTermineLaPartie()
    {
        var jeu = new JeuSnake(new Random(1), nombrePommes: 0);

        // La tête part de x = 8 : elle atteint la dernière colonne (x = 17) en 9 pas, le 10e sort de la grille.
        for (int pas = 0; pas < 9; pas++)
        {
            Assert.Equal(ResultatDeplacement.Avance, jeu.Avancer());
        }

        Assert.Equal(ResultatDeplacement.Perdu, jeu.Avancer());
        Assert.True(jeu.PartieTerminee);
        Assert.Equal(new CaseGrille(17, 9), jeu.Tete);
        Assert.Equal(ResultatDeplacement.Perdu, jeu.Avancer());
    }

    [Fact]
    public void LeDemiTourEstRefuse()
    {
        var jeu = new JeuSnake(new Random(1), nombrePommes: 0);

        Assert.False(jeu.ChangerDirection(-1, 0));
        Assert.False(jeu.ChangerDirection(1, 1));
        Assert.False(jeu.ChangerDirection(0, 0));
        Assert.True(jeu.ChangerDirection(0, 1));

        jeu.Avancer();

        Assert.Equal(new CaseGrille(8, 10), jeu.Tete);
    }

    [Fact]
    public void MangerUnePommeFaitGrandirEtMarquerUnPoint()
    {
        var jeu = new JeuSnake(new Random(1));
        jeu.PlacerPommes(new CaseGrille(9, 9));

        Assert.Equal(ResultatDeplacement.PommeMangee, jeu.Avancer());

        Assert.Equal(1, jeu.Score);
        Assert.Equal(4, jeu.Serpent.Count);
        Assert.Equal(JeuSnake.NombrePommesParDefaut, jeu.Pommes.Count);
        Assert.DoesNotContain(jeu.Pommes, jeu.Serpent.Contains);
    }

    [Fact]
    public void SeMordreLaQueueTermineLaPartie()
    {
        var jeu = new JeuSnake(new Random(1), nombrePommes: 0);
        GrandirJusquA(jeu, 5);

        jeu.ChangerDirection(0, 1);
        Assert.Equal(ResultatDeplacement.Avance, jeu.Avancer());
        jeu.ChangerDirection(-1, 0);
        Assert.Equal(ResultatDeplacement.Avance, jeu.Avancer());
        jeu.ChangerDirection(0, -1);

        Assert.Equal(ResultatDeplacement.Perdu, jeu.Avancer());
    }

    [Fact]
    public void LaCaseQueLaQueueQuitteNEstPasUnObstacle()
    {
        var jeu = new JeuSnake(new Random(1), nombrePommes: 0);
        GrandirJusquA(jeu, 4);

        // Un serpent de 4 cases qui tourne en carré : la tête arrive sur la case que la queue libère au même moment.
        jeu.ChangerDirection(0, 1);
        jeu.Avancer();
        jeu.ChangerDirection(-1, 0);
        jeu.Avancer();
        jeu.ChangerDirection(0, -1);

        Assert.Equal(ResultatDeplacement.Avance, jeu.Avancer());
        Assert.False(jeu.PartieTerminee);
    }

    [Fact]
    public void LesPommesNeSontJamaisSurLeSerpentNiEnDouble()
    {
        for (int graine = 0; graine < 2000; graine++)
        {
            var jeu = new JeuSnake(new Random(graine));

            while (jeu.Avancer() != ResultatDeplacement.Perdu)
            {
                Assert.DoesNotContain(jeu.Pommes, jeu.Serpent.Contains);
                Assert.Equal(jeu.Pommes.Count, jeu.Pommes.Distinct().Count());
            }
        }
    }

    [Fact]
    public void UneGrillePresquePleineNeBloquePasLeJeu()
    {
        // 16 cases dont 3 pour le serpent : seules 13 pommes peuvent être posées, au lieu des 20 demandées.
        var jeu = new JeuSnake(new Random(1), tailleGrille: 4, nombrePommes: 20);

        Assert.Equal(13, jeu.Pommes.Count);
        Assert.All(jeu.Serpent, partie => Assert.InRange(partie.X, 0, 3));
        Assert.Equal(16, jeu.Serpent.Concat(jeu.Pommes).Distinct().Count());
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void SurUnePetiteGrilleLeSerpentEstEntierementDedans(int taille)
    {
        var jeu = new JeuSnake(new Random(1), tailleGrille: taille, nombrePommes: 0);

        Assert.Equal(3, jeu.Serpent.Distinct().Count());
        Assert.All(jeu.Serpent, partie =>
        {
            Assert.InRange(partie.X, 0, taille - 1);
            Assert.InRange(partie.Y, 0, taille - 1);
        });

        // La tête a encore au moins une case devant elle.
        Assert.Equal(ResultatDeplacement.Avance, jeu.Avancer());
    }

    [Fact]
    public void RecommencerRemetLeScoreAZero()
    {
        var jeu = new JeuSnake(new Random(1));
        jeu.PlacerPommes(new CaseGrille(9, 9));
        jeu.Avancer();

        jeu.Demarrer();

        Assert.Equal(0, jeu.Score);
        Assert.Equal(3, jeu.Serpent.Count);
        Assert.False(jeu.PartieTerminee);
    }

    /// <summary>Pose des pommes juste devant la tête jusqu'à ce que le serpent ait la longueur voulue.</summary>
    private static void GrandirJusquA(JeuSnake jeu, int longueur)
    {
        while (jeu.Serpent.Count < longueur)
        {
            jeu.PlacerPommes(new CaseGrille(jeu.Tete.X + 1, jeu.Tete.Y));
            Assert.Equal(ResultatDeplacement.PommeMangee, jeu.Avancer());
        }
    }
}
