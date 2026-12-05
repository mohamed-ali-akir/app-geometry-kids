using System.Windows.Media;

namespace Geometrie
{
    /// <summary>Couleurs de l'interface. Les pinceaux sont créés une seule fois puis réutilisés.</summary>
    internal static class Couleurs
    {
        private static readonly Dictionary<string, SolidColorBrush> Pinceaux = [];

        public static SolidColorBrush Pinceau(string couleur)
        {
            if (!Pinceaux.TryGetValue(couleur, out SolidColorBrush? pinceau))
            {
                pinceau = new SolidColorBrush((Color)ColorConverter.ConvertFromString(couleur));
                pinceau.Freeze();
                Pinceaux[couleur] = pinceau;
            }

            return pinceau;
        }
    }
}
