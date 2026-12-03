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

            AppDomain.CurrentDomain.UnhandledException += (_, args) => journal.Ecrire(args.ExceptionObject as Exception);
            Demarrer(() => new MainWindow(new DepotProgression(DepotProgression.FichierParDefaut)));
        }

        /// <summary>
        /// Ouvre la fenêtre principale, puis seulement branche le filet de sécurité. Branché avant, il rattrapait
        /// aussi une erreur au démarrage : l'enfant lisait « Tu peux continuer à jouer » et le programme restait
        /// lancé sans aucune fenêtre. Une erreur au démarrage est notée, expliquée, et l'application se ferme.
        /// </summary>
        private void Demarrer(Func<Window> creerFenetre)
        {
            try
            {
                Window fenetre = creerFenetre();
                MainWindow = fenetre;
                fenetre.Show();
            }
            catch (Exception erreur)
            {
                journal.Ecrire(erreur);
                MessageBox.Show(
                    "Géo le robot n'a pas réussi à ouvrir le jeu.\nDemande de l'aide à un adulte.",
                    "Petit souci",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                Shutdown(1);
                return;
            }

            DispatcherUnhandledException += SurErreurInterface;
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
