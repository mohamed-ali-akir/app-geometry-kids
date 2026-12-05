using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Geometrie.Core;
using RectangleShape = System.Windows.Shapes.Rectangle;

namespace Geometrie
{
    /// <summary>
    /// Fenêtre principale. Les contrôles sont liés à <see cref="FenetrePrincipaleViewModel"/> (saisies, textes,
    /// commandes) : il ne reste ici que ce qui touche directement à WPF, c'est-à-dire dessiner la forme sur le
    /// <c>Canvas</c>, animer et annoncer le résultat, et remettre le curseur dans une zone de saisie refusée.
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>Taille du Canvas avant son premier affichage (il n'a pas encore de taille réelle).</summary>
        private const double LargeurCanvasParDefaut = 560;
        private const double HauteurCanvasParDefaut = 390;

        /// <summary>Espace entre le bas de la forme dessinée et son étiquette, en pixels.</summary>
        private const double MargeEtiquette = 14;

        /// <summary>Distance minimale entre une étiquette et le bord du Canvas, en pixels.</summary>
        private const double MargeBord = 8;

        private const double EpaisseurTrait = 4;

        private readonly FenetrePrincipaleViewModel modele;
        private FormeGeometrique? formeDessinee;

        /// <summary>Plus grand côté possible du dessin dans la largeur actuelle du Canvas (voir <see cref="DessinerForme"/>).</summary>
        private double placeDessin = MiseAEchelle.TailleDessinMax;

        public MainWindow(DepotProgression depot)
        {
            InitializeComponent();
            Ecran.AjusterTailleDeDepart(this);

            modele = new FenetrePrincipaleViewModel(depot, new ServicesFenetrePrincipale(this));
            modele.PropertyChanged += ModeleChange;
            modele.ResultatAffiche += (_, _) => AnnoncerResultat();
            modele.FocusDemande += (_, champ) => ZoneDeSaisie(champ).Focus();
            DataContext = modele;
        }

        private void ModeleChange(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(FenetrePrincipaleViewModel.FormeDessinee))
            {
                return;
            }

            if (modele.FormeDessinee is FormeGeometrique forme)
            {
                DessinerForme(forme);
                return;
            }

            formeDessinee = null;
            FormeCanvas.Children.Clear();
        }

        private void FormeCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (formeDessinee is not null)
            {
                DessinerForme(formeDessinee);
            }
        }

        private TextBox ZoneDeSaisie(ChampSaisie champ) => champ switch
        {
            ChampSaisie.Cote => CoteTextBox,
            ChampSaisie.Longueur => LongueurTextBox,
            ChampSaisie.Largeur => LargeurTextBox,
            ChampSaisie.Rayon => RayonTextBox,
            ChampSaisie.Base => BaseTextBox,
            ChampSaisie.Cote1 => C1TextBox,
            ChampSaisie.Cote2 => C2TextBox,
            ChampSaisie.Hauteur => HauteurTextBox,
            ChampSaisie.GrandRayon => GrandRayonTextBox,
            ChampSaisie.PetitRayon => PetitRayonTextBox,
            ChampSaisie.Perimetre => PerimetreTextBox,
            ChampSaisie.Surface => SurfaceTextBox,
            _ => throw new ArgumentOutOfRangeException(nameof(champ), champ, "Zone de saisie inconnue.")
        };

        private void AnnoncerResultat()
        {
            var animation = new DoubleAnimation(0.72, 1, TimeSpan.FromMilliseconds(240))
            {
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 }
            };
            ResultatBorder.BeginAnimation(OpacityProperty, animation);

            // La zone est déclarée « live » dans le XAML : on prévient le lecteur d'écran qu'elle a changé.
            UIElementAutomationPeer.FromElement(ResultatTextBlock)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }

        private void DessinerForme(FormeGeometrique forme)
        {
            formeDessinee = forme;
            FormeCanvas.Children.Clear();

            double largeurCanvas = FormeCanvas.ActualWidth > 0 ? FormeCanvas.ActualWidth : LargeurCanvasParDefaut;
            double hauteurCanvas = FormeCanvas.ActualHeight > 0 ? FormeCanvas.ActualHeight : HauteurCanvasParDefaut;
            double centreX = largeurCanvas / 2;
            double centreY = hauteurCanvas / 2;

            // Fenêtre étroite : le Canvas peut faire moins de 250 pixels de large, la forme se réduit au lieu
            // d'être coupée sur les côtés (le Canvas coupe ce qui dépasse).
            placeDessin = largeurCanvas - 2 * (MargeBord + EpaisseurTrait);

            (double hauteurDessin, string etiquette) = forme switch
            {
                FormeCarre carre => (
                    DessinerRectangleVisuel(carre.UneValeur, carre.UneValeur, centreX, centreY, "#72C6E8"),
                    $"côté = {FormatNombre(carre.UneValeur)}"),
                FormeRectangle rectangle => (
                    DessinerRectangleVisuel(rectangle.UneValeur, rectangle.Largeur, centreX, centreY, "#9DD8A8"),
                    $"L = {FormatNombre(rectangle.UneValeur)}   l = {FormatNombre(rectangle.Largeur)}"),
                FormeCercle cercle => (
                    DessinerEllipseVisuel(cercle.UneValeur, cercle.UneValeur, centreX, centreY, "#F5C05F"),
                    $"rayon = {FormatNombre(cercle.UneValeur)}"),
                FormeTriangle triangle => (
                    DessinerTriangleVisuel(triangle, centreX, centreY),
                    $"base = {FormatNombre(triangle.UneValeur)}   h = {FormatNombre(triangle.Haut)}"),
                FormeEllipse ellipse => (
                    DessinerEllipseVisuel(ellipse.UneValeur, ellipse.PR, centreX, centreY, "#D6B4F0"),
                    $"R = {FormatNombre(ellipse.UneValeur)}   r = {FormatNombre(ellipse.PR)}"),
                _ => (0, string.Empty)
            };

            if (etiquette.Length > 0)
            {
                AjouterEtiquette(etiquette, centreX, centreY + hauteurDessin / 2 + MargeEtiquette, largeurCanvas, hauteurCanvas);
            }
        }

        /// <summary>Dessine un rectangle centré et renvoie sa hauteur à l'écran.</summary>
        private double DessinerRectangleVisuel(double longueur, double largeur, double centreX, double centreY, string couleur)
        {
            double echelle = MiseAEchelle.Echelle(longueur, largeur, placeDessin);
            double dessinLargeur = longueur * echelle;
            double dessinHauteur = largeur * echelle;

            var rectangle = new RectangleShape
            {
                Width = dessinLargeur,
                Height = dessinHauteur,
                Fill = Couleurs.Pinceau(couleur),
                Stroke = Brushes.DarkSlateGray,
                StrokeThickness = EpaisseurTrait,
                RadiusX = 10,
                RadiusY = 10
            };

            FormeCanvas.Children.Add(rectangle);
            Canvas.SetLeft(rectangle, centreX - dessinLargeur / 2);
            Canvas.SetTop(rectangle, centreY - dessinHauteur / 2);
            return dessinHauteur;
        }

        /// <summary>Dessine une ellipse centrée et renvoie sa hauteur à l'écran.</summary>
        private double DessinerEllipseVisuel(double rayonHorizontal, double rayonVertical, double centreX, double centreY, string couleur)
        {
            double echelle = MiseAEchelle.Echelle(rayonHorizontal * 2, rayonVertical * 2, placeDessin);
            double dessinLargeur = rayonHorizontal * 2 * echelle;
            double dessinHauteur = rayonVertical * 2 * echelle;

            var ellipse = new Ellipse
            {
                Width = dessinLargeur,
                Height = dessinHauteur,
                Fill = Couleurs.Pinceau(couleur),
                Stroke = Brushes.DarkSlateGray,
                StrokeThickness = EpaisseurTrait
            };

            FormeCanvas.Children.Add(ellipse);
            Canvas.SetLeft(ellipse, centreX - dessinLargeur / 2);
            Canvas.SetTop(ellipse, centreY - dessinHauteur / 2);
            return dessinHauteur;
        }

        /// <summary>
        /// Dessine le vrai triangle : le sommet est placé d'après les longueurs des côtés.
        /// Renvoie sa hauteur à l'écran.
        /// </summary>
        private double DessinerTriangleVisuel(FormeTriangle triangle, double centreX, double centreY)
        {
            double decalage = triangle.DecalageSommet();
            double gauche = Math.Min(0, decalage);
            double droite = Math.Max(triangle.UneValeur, decalage);
            double echelle = MiseAEchelle.Echelle(droite - gauche, triangle.Haut, placeDessin);

            double origineX = centreX - (gauche + droite) / 2 * echelle;
            double baseY = centreY + triangle.Haut * echelle / 2;

            var polygon = new Polygon
            {
                Fill = Couleurs.Pinceau("#F8A78F"),
                Stroke = Brushes.DarkSlateGray,
                StrokeThickness = EpaisseurTrait,
                Points =
                {
                    new Point(origineX + decalage * echelle, baseY - triangle.Haut * echelle),
                    new Point(origineX, baseY),
                    new Point(origineX + triangle.UneValeur * echelle, baseY)
                }
            };

            FormeCanvas.Children.Add(polygon);
            return triangle.Haut * echelle;
        }

        /// <summary>Étiquette centrée sous la forme, gardée à l'intérieur du Canvas.</summary>
        private void AjouterEtiquette(string texte, double centreX, double haut, double largeurCanvas, double hauteurCanvas)
        {
            var textBlock = new TextBlock
            {
                Text = texte,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Background = Brushes.White,
                Padding = new Thickness(8, 4, 8, 4)
            };

            textBlock.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double largeur = textBlock.DesiredSize.Width;
            double hauteur = textBlock.DesiredSize.Height;

            FormeCanvas.Children.Add(textBlock);
            Canvas.SetLeft(textBlock, Math.Clamp(centreX - largeur / 2, MargeBord, Math.Max(MargeBord, largeurCanvas - largeur - MargeBord)));
            Canvas.SetTop(textBlock, Math.Clamp(haut, MargeBord, Math.Max(MargeBord, hauteurCanvas - hauteur - MargeBord)));
        }

        private static string FormatNombre(double valeur) => MessagesJeu.Nombre(valeur);
    }
}
