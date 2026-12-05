using System.Windows;
using Geometrie.Core;

namespace Geometrie
{
    /// <summary>Carte du Mode Aventure : affichage seulement, les règles sont dans <see cref="ModeAventureViewModel"/>.</summary>
    public partial class ModeAventureWindow : Window
    {
        private readonly ModeAventureViewModel carte;

        public ModeAventureWindow(Progression progression)
        {
            InitializeComponent();
            Ecran.AjusterTailleDeDepart(this);
            carte = new ModeAventureViewModel(progression);
            carte.MondeChoisi += (_, _) =>
            {
                // La fenêtre est ouverte par ShowDialog : donner un DialogResult la ferme déjà.
                DialogResult = true;
            };
            DataContext = carte;
        }

        public int? NiveauChoisi => carte.NiveauChoisi;

        private void FermerButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
