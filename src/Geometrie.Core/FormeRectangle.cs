namespace Geometrie.Core;

public class FormeRectangle : FormeQuadrilatere
{
    public double Largeur { get; set; }

    public override TypeForme Type => TypeForme.Rectangle;

    public override IReadOnlyList<double> Dimensions => [UneValeur, Largeur];

    /// <summary>
    /// La largeur est tirée plus petite que la longueur : tirées chacune de 1 à 10, elles donnaient des exercices
    /// « longueur 2, largeur 9 » (ce qu'on apprend à l'école est l'inverse) ou des carrés.
    /// </summary>
    public override void Init(Random hasard)
    {
        UneValeur = hasard.Next(2, 11);
        Largeur = hasard.Next(1, (int)UneValeur);
    }

    public override double Perimetre() => 2 * (UneValeur + Largeur);

    public override double Surface() => UneValeur * Largeur;
}
