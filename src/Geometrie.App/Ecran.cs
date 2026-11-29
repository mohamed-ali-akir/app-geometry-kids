using System.Windows;

namespace Geometrie
{
    /// <summary>Adaptation des fenêtres à la taille de l'écran.</summary>
    internal static class Ecran
    {
        /// <summary>
        /// Réduit la taille de départ d'une fenêtre si elle dépasse la zone de travail de l'écran (sans la barre
        /// des tâches) : sur un portable zoomé à 125 %, une fenêtre de 790 pixels de haut sortirait de l'écran.
        /// </summary>
        public static void AjusterTailleDeDepart(Window fenetre)
        {
            Rect zone = SystemParameters.WorkArea;
            fenetre.Width = Math.Min(fenetre.Width, zone.Width);
            fenetre.Height = Math.Min(fenetre.Height, zone.Height);
        }
    }
}
