using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Geometrie.Core;

namespace Geometrie
{
    public partial class ModeAventureWindow : Window
    {
        /// <summary>Contraste de 5,3 sur le blanc des cartes (4,5 exigés pour un texte de cette taille).</summary>
        private const string CouleurEtoiles = "#8A6500";

        private readonly Progression progression;

        public int? NiveauChoisi { get; private set; }

        public ModeAventureWindow(Progression progression)
        {
            InitializeComponent();
            Ecran.AjusterTailleDeDepart(this);
            this.progression = progression;
            ConstruireCarte();
        }

        private void ConstruireCarte()
        {
            MondesWrapPanel.Children.Clear();

            foreach (MondeAventure monde in Aventure.Mondes)
            {
                bool debloque = progression.NiveauAventureDebloque(monde.Niveau);
                int reussites = progression.ReussitesNiveauAventure(monde.Niveau);

                var carte = new Border
                {
                    // Hauteur minimale et non fixe : un nom de monde sur deux lignes poussait le bouton
                    // Jouer hors de la carte. Les cartes d'une même ligne gardent la même hauteur (WrapPanel).
                    Width = 206,
                    MinHeight = 214,
                    Margin = new Thickness(7),
                    CornerRadius = new CornerRadius(18),
                    BorderThickness = new Thickness(2),
                    BorderBrush = Couleurs.Pinceau(debloque ? "#8BCB9A" : "#C6CED6"),
                    Background = Couleurs.Pinceau(debloque ? "#FFFFFF" : "#EEF1F4"),
                    Opacity = debloque ? 1 : 0.68,
                    Padding = new Thickness(14),
                    Effect = (System.Windows.Media.Effects.Effect)FindResource("OmbreDouce")
                };

                var pile = new StackPanel();
                pile.HorizontalAlignment = HorizontalAlignment.Stretch;

                pile.Children.Add(new TextBlock
                {
                    Text = debloque ? monde.Icone : "🔒",
                    FontSize = 34,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center
                });

                pile.Children.Add(new TextBlock
                {
                    Text = monde.Nom,
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 5, 0, 2)
                });

                pile.Children.Add(new TextBlock
                {
                    Text = Aventure.Etoiles(debloque ? reussites : 0),
                    FontSize = 20,
                    // Or foncé : le doré clair (Goldenrod) n'avait qu'un contraste de 2,2 sur le fond blanc de la carte.
                    Foreground = Couleurs.Pinceau(CouleurEtoiles),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center
                });

                pile.Children.Add(new TextBlock
                {
                    Text = debloque
                        ? $"Progression : {reussites} / {Aventure.ReussitesParMonde} réussites"
                        : "Débloque le monde précédent.",
                    FontSize = 13,
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 0)
                });

                var jouer = new Button
                {
                    Content = debloque ? "Jouer" : "Verrouillé",
                    IsEnabled = debloque,
                    Tag = monde.Niveau,
                    Width = 118,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 12, 0, 0),
                    Background = Couleurs.Pinceau(debloque ? "#BFE8C7" : "#DDE2E7"),
                    BorderBrush = Couleurs.Pinceau(debloque ? "#79C98A" : "#B7C0C9")
                };
                jouer.Click += JouerButton_Click;

                // Sans nom propre à chaque monde, un lecteur d'écran annoncerait cinq boutons « Jouer » identiques.
                // « Verrouillé » une seule fois : le nom disait « Verrouillé : <monde>, verrouillé ».
                string nomAccessible = debloque
                    ? $"Jouer : {monde.Nom}, {reussites} étoile{(reussites > 1 ? "s" : string.Empty)} sur {Aventure.ReussitesParMonde}"
                    : $"Verrouillé : {monde.Nom}";
                AutomationProperties.SetName(jouer, nomAccessible);

                pile.Children.Add(jouer);
                carte.Child = pile;
                MondesWrapPanel.Children.Add(carte);
            }
        }

        private void JouerButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not int niveau)
            {
                return;
            }

            NiveauChoisi = niveau;

            // La fenêtre est ouverte par ShowDialog : donner un DialogResult la ferme déjà.
            DialogResult = true;
        }

        private void FermerButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
