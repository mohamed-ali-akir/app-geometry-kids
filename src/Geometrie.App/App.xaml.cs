using System.Windows;
using System.Windows.Threading;
using Geometrie.Core;

namespace Geometrie
{
    public partial class App : Application
    {
        /// <summary>
        /// Au-delà de ce nombre d'erreurs imprévues dans une même séance, l'application se ferme proprement :
        /// une erreur qui revient à chaque affichage ouvrirait sinon des messages sans fin.
        /// </summary>
        private const int ErreursToleres = 3;

        private readonly JournalErreurs journal = new(JournalErreurs.FichierParDefaut);
        private int erreursInterface;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += SurErreurInterface;
            AppDomain.CurrentDomain.UnhandledException += (_, args) => journal.Ecrire(args.ExceptionObject as Exception);

            var fenetre = new MainWindow(new DepotProgression(DepotProgression.FichierParDefaut));
            MainWindow = fenetre;
            fenetre.Show();
        }

        /// <summary>
        /// Dernier filet de sécurité : une erreur imprévue est notée dans un journal et l'enfant
        /// voit un message simple au lieu d'une fermeture brutale de l'application.
        /// </summary>
        private void SurErreurInterface(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            journal.Ecrire(e.Exception);
            e.Handled = true;
            erreursInterface++;

            if (erreursInterface < ErreursToleres)
            {
                MessageBox.Show(
                    "Oups, Géo le robot a trébuché ! Tu peux continuer à jouer.\nSi ça recommence, demande de l'aide à un adulte.",
                    "Petit souci",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // La progression est enregistrée après chaque réponse : fermer ne fait rien perdre.
            MessageBox.Show(
                "Géo le robot a trébuché plusieurs fois et doit se reposer. L'application va se fermer.\nTa progression est déjà enregistrée.",
                "Petit souci",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            Shutdown(1);
        }
    }
}
