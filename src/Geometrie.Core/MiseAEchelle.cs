namespace Geometrie.Core;

/// <summary>Choix de l'échelle du dessin : la forme garde ses proportions et tient dans la zone de dessin.</summary>
public static class MiseAEchelle
{
    /// <summary>Plus grand côté du dessin, en pixels : il laisse de la place pour l'étiquette sous la forme.</summary>
    public const double TailleDessinMax = 250;

    /// <summary>Pixels par unité au plus : une forme de 1 × 1 reste petite au lieu de remplir toute la zone.</summary>
    public const double EchelleMax = 46;

    /// <summary>
    /// Pixels par unité pour une forme de <paramref name="largeur"/> × <paramref name="hauteur"/>.
    /// <paramref name="place"/> : plus grand côté possible dans la zone de dessin réelle, si elle est plus
    /// petite que <see cref="TailleDessinMax"/> (fenêtre étroite) ; la forme n'est alors pas coupée.
    /// </summary>
    public static double Echelle(double largeur, double hauteur, double place = TailleDessinMax)
    {
        double plusGrand = Math.Max(largeur, hauteur);

        if (!double.IsFinite(plusGrand) || plusGrand <= 0)
        {
            return 1;
        }

        double taille = double.IsFinite(place) && place > 0 ? Math.Min(place, TailleDessinMax) : TailleDessinMax;
        return Math.Min(taille / plusGrand, EchelleMax);
    }
}
