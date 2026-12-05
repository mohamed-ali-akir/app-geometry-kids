using System.Windows;
using Geometrie.Core;

namespace Geometrie
{
    /// <summary>Ce que la fenêtre principale demande à WPF pour son ViewModel : boîtes de dialogue, autres fenêtres, fermeture.</summary>
    internal sealed class ServicesFenetrePrincipale(Window fenetre) : IServicesFenetrePrincipale
    {
        public bool Confirmer(string message, string titre)
        {
            MessageBoxResult reponse = MessageBox.Show(message, titre, MessageBoxButton.YesNo, MessageBoxImage.Question);
            return reponse == MessageBoxResult.Yes;
        }

        public int? ChoisirMondeAventure(Progression progression)
        {
            var aventure = new ModeAventureWindow(progression)
            {
                Owner = fenetre
            };

            return aventure.ShowDialog() == true ? aventure.NiveauChoisi : null;
        }

        public void OuvrirMiniJeu()
        {
            var miniJeu = new MiniJeuSnakeWindow
            {
                Owner = fenetre
            };

            miniJeu.ShowDialog();
        }

        public void Fermer() => fenetre.Close();
    }
}
