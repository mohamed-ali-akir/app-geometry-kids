using Geometrie.Core;

namespace Geometrie.Core.Tests;

public class FormesTests
{
    private const int Precision = 6;

    [Fact]
    public void Carre()
    {
        var carre = new ClasseCarre { UneValeur = 5 };

        Assert.Equal(20, carre.Perimetre(), Precision);
        Assert.Equal(25, carre.Surface(), Precision);
    }

    [Fact]
    public void Rectangle()
    {
        var rectangle = new ClasseRectangle { UneValeur = 5, Largeur = 4 };

        Assert.Equal(18, rectangle.Perimetre(), Precision);
        Assert.Equal(20, rectangle.Surface(), Precision);
    }

    [Fact]
    public void Cercle()
    {
        var cercle = new ClasseCercle { UneValeur = 3 };

        Assert.Equal(2 * Math.PI * 3, cercle.Perimetre(), Precision);
        Assert.Equal(Math.PI * 9, cercle.Surface(), Precision);
    }

    [Fact]
    public void Triangle()
    {
        var triangle = new ClasseTriangle { UneValeur = 5, C1 = 3, C2 = 4, Haut = 2.4 };

        Assert.Equal(12, triangle.Perimetre(), Precision);
        Assert.Equal(6, triangle.Surface(), Precision);
    }

    [Fact]
    public void Ellipse()
    {
        var ellipse = new ClasseEllipse { UneValeur = 5, PR = 3 };

        Assert.Equal(Math.PI * 15, ellipse.Surface(), Precision);
    }

    [Fact]
    public void LePerimetreDUneEllipseAplatieSuitLaFormuleDeRamanujan()
    {
        var ellipse = new ClasseEllipse { UneValeur = 5, PR = 3 };

        // π × (3 × (5 + 3) − √((3 × 5 + 3) × (5 + 3 × 3))) = π × (24 − √252) ≈ 25,527
        Assert.Equal(Math.PI * (24 - Math.Sqrt(252)), ellipse.Perimetre(), Precision);
        // Le vrai périmètre (série de Gauss-Kummer) vaut 25,526999 : pour cette ellipse, l'approximation est juste au cent-millième.
        Assert.Equal(25.526999, ellipse.Perimetre(), 0.00005);
    }

    [Fact]
    public void LIndiceDeLEllipseDonneLaFormuleDuPerimetre()
    {
        // L'indice coûte la moitié de l'XP : il doit permettre de calculer le périmètre corrigé,
        // pas seulement nommer la formule.
        string indice = CatalogueFormes.Infos(TypeForme.Ellipse).FormuleAide;

        Assert.Contains("π × (3 × (a + b) − √((3a + b) × (a + 3b)))", indice, StringComparison.Ordinal);
        Assert.Contains("a = grand rayon et b = petit rayon", indice, StringComparison.Ordinal);
    }

    [Fact]
    public void LePerimetreDUneEllipseAuxRayonsEgauxEstCeluiDuCercle()
    {
        var ellipse = new ClasseEllipse { UneValeur = 4, PR = 4 };

        Assert.Equal(new ClasseCercle { UneValeur = 4 }.Perimetre(), ellipse.Perimetre(), Precision);
    }

    [Fact]
    public void LesFormesSontPolymorphes()
    {
        ClasseCalcul[] formes =
        [
            new ClasseCarre { UneValeur = 2 },
            new ClasseRectangle { UneValeur = 2, Largeur = 3 },
            new ClasseCercle { UneValeur = 1 },
            new ClasseTriangle { UneValeur = 6, C1 = 5, C2 = 5, Haut = 4 },
            new ClasseEllipse { UneValeur = 2, PR = 1 },
        ];

        Assert.Equal([8, 10, 2 * Math.PI, 16], formes.Take(4).Select(forme => forme.Perimetre()));

        // Valeur calculée à part (Ramanujan, a = 2, b = 1) : comparer à Perimetre() lui-même ne prouverait rien.
        Assert.Equal(9.68842, formes[4].Perimetre(), precision: 5);
        Assert.Equal(["Carre", "Rectangle", "Cercle", "Triangle", "Ellipse"], formes.Select(forme => forme.Dessin()));
    }

    [Fact]
    public void LaSignatureDependDeLaFormeEtDesDimensions()
    {
        Assert.Equal(new ClasseCarre { UneValeur = 3 }.Signature(), new ClasseCarre { UneValeur = 3 }.Signature());
        Assert.NotEqual(new ClasseCarre { UneValeur = 3 }.Signature(), new ClasseCarre { UneValeur = 4 }.Signature());
        Assert.NotEqual(new ClasseCarre { UneValeur = 3 }.Signature(), new ClasseCercle { UneValeur = 3 }.Signature());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(ClasseCalcul.DimensionMax + 1)]
    public void UneDimensionImpossibleEstRefusee(double valeur)
    {
        Assert.NotNull(new ClasseCarre { UneValeur = valeur }.Valider());
    }

    [Fact]
    public void LePetitRayonNePeutPasDepasserLeGrandRayon()
    {
        Assert.NotNull(new ClasseEllipse { UneValeur = 2, PR = 5 }.Valider());
        Assert.Null(new ClasseEllipse { UneValeur = 5, PR = 2 }.Valider());
    }

    [Fact]
    public void UnRectangleGenereALaLargeurPlusPetiteQueLaLongueur()
    {
        var hasard = new Random(1234);

        for (int essai = 0; essai < 500; essai++)
        {
            var rectangle = (ClasseRectangle)CatalogueFormes.CreerAleatoire(TypeForme.Rectangle, hasard);

            Assert.InRange(rectangle.Largeur, 1, rectangle.UneValeur - 1);
            Assert.InRange(rectangle.UneValeur, 2, 10);
        }
    }

    [Theory]
    [InlineData(TypeForme.Carre)]
    [InlineData(TypeForme.Rectangle)]
    [InlineData(TypeForme.Cercle)]
    [InlineData(TypeForme.Triangle)]
    [InlineData(TypeForme.Ellipse)]
    public void LesExercicesGeneresSontToujoursValides(TypeForme type)
    {
        var hasard = new Random(1234);

        for (int essai = 0; essai < 500; essai++)
        {
            ClasseCalcul forme = CatalogueFormes.CreerAleatoire(type, hasard);

            Assert.Equal(type, forme.Type);
            Assert.Null(forme.Valider());
        }
    }
}
