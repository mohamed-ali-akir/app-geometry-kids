using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Threading;
using Geometrie.Core;
using RectangleShape = System.Windows.Shapes.Rectangle;

namespace Geometrie
{
    /// <summary>
    /// Fenêtre du mini-jeu secret. Elle ne fait que dessiner et transmettre les flèches du clavier :
    /// les règles (déplacement, collisions, pommes, score) sont dans <see cref="JeuSnake"/>.
    /// </summary>
    public partial class MiniJeuSnakeWindow : Window
    {
        /// <summary>Côté d'une case en pixels : 18 cases de 20 pixels remplissent le Canvas de 360 pixels.</summary>
        private const int TailleCase = 20;

        private static readonly TimeSpan DureeTic = TimeSpan.FromMilliseconds(120);

        private readonly DispatcherTimer timer;
        private readonly JeuSnake jeu = new();

        public bool MiniJeuQuitte { get; private set; }

        public MiniJeuSnakeWindow()
        {
            InitializeComponent();
            Ecran.AjusterTailleDeDepart(this);

            timer = new DispatcherTimer
            {
                Interval = DureeTic
            };
            timer.Tick += Timer_Tick;

            Loaded += (_, _) =>
            {
                DemarrerPartie();
                Focus();
                Keyboard.Focus(JeuCanvas);
            };
        }

        private void DemarrerPartie()
        {
            jeu.Demarrer();
            ScoreTextBlock.Text = "Score : 0";
            MessageTextBlock.Text = "Utilise les flèches pour attraper les pommes.";
            Dessiner();
            timer.Start();
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            switch (jeu.Avancer())
            {
                case ResultatDeplacement.Perdu:
                    timer.Stop();
                    Annoncer("Bien joué ! Clique sur Rejouer ou Quitter.");
                    return;

                case ResultatDeplacement.PommeMangee:
                    ScoreTextBlock.Text = $"Score : {jeu.Score}";
                    Annoncer($"Bravo ! Tu as attrapé une pomme. Score : {jeu.Score}.");
                    break;
            }

            Dessiner();
        }

        /// <summary>Affiche le message et le fait lire par un lecteur d'écran (zone « live » dans le XAML).</summary>
        private void Annoncer(string message)
        {
            MessageTextBlock.Text = message;
            UIElementAutomationPeer.FromElement(MessageTextBlock)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }

        private void Dessiner()
        {
            JeuCanvas.Children.Clear();

            for (int index = jeu.Serpent.Count - 1; index >= 0; index--)
            {
                DessinerMorceauSerpent(jeu.Serpent[index], tete: index == 0);
            }

            foreach (CaseGrille pomme in jeu.Pommes)
            {
                DessinerPomme(pomme);
            }
        }

        private void DessinerMorceauSerpent(CaseGrille position, bool tete)
        {
            double gauche = position.X * TailleCase;
            double haut = position.Y * TailleCase;

            var forme = new RectangleShape
            {
                Width = TailleCase - 2,
                Height = TailleCase - 2,
                RadiusX = tete ? 8 : 6,
                RadiusY = tete ? 8 : 6,
                Fill = Couleurs.Pinceau(tete ? "#1F8F4D" : "#61C86D"),
                Stroke = Couleurs.Pinceau(tete ? "#0F5F32" : "#2E8B46"),
                StrokeThickness = 1.5
            };

            Placer(forme, gauche + 1, haut + 1);

            if (tete)
            {
                AjouterOeil(gauche + 6, haut + 6);
                AjouterOeil(gauche + 13, haut + 6);
            }
        }

        private void AjouterOeil(double gauche, double haut)
        {
            Placer(new Ellipse { Width = 3, Height = 3, Fill = Couleurs.Pinceau("#FFFFFF") }, gauche, haut);
        }

        private void DessinerPomme(CaseGrille position)
        {
            double gauche = position.X * TailleCase;
            double haut = position.Y * TailleCase;

            var pomme = new Ellipse
            {
                Width = TailleCase - 5,
                Height = TailleCase - 5,
                Fill = Couleurs.Pinceau("#E14040"),
                Stroke = Couleurs.Pinceau("#A02626"),
                StrokeThickness = 1.4
            };
            Placer(pomme, gauche + 3, haut + 4);

            var tige = new RectangleShape
            {
                Width = 3,
                Height = 6,
                RadiusX = 1,
                RadiusY = 1,
                Fill = Couleurs.Pinceau("#744A26")
            };
            Placer(tige, gauche + 10, haut + 1);

            Placer(new Ellipse { Width = 7, Height = 4, Fill = Couleurs.Pinceau("#4A9C45") }, gauche + 12, haut + 3);
        }

        private void Placer(UIElement element, double gauche, double haut)
        {
            JeuCanvas.Children.Add(element);
            Canvas.SetLeft(element, gauche);
            Canvas.SetTop(element, haut);
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            (int X, int Y)? direction = e.Key switch
            {
                Key.Left => (-1, 0),
                Key.Right => (1, 0),
                Key.Up => (0, -1),
                Key.Down => (0, 1),
                _ => null
            };

            if (direction is not (int dx, int dy))
            {
                return;
            }

            e.Handled = true;
            jeu.ChangerDirection(dx, dy);
        }

        private void RejouerButton_Click(object sender, RoutedEventArgs e)
        {
            DemarrerPartie();
            Keyboard.Focus(JeuCanvas);
        }

        private void QuitterMiniJeuButton_Click(object sender, RoutedEventArgs e)
        {
            MiniJeuQuitte = true;
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            timer.Stop();
            MiniJeuQuitte = true;
            base.OnClosed(e);
        }
    }
}
