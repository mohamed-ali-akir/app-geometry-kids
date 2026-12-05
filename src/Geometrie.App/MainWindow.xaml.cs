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
    /// Fenêtre principale. Elle ne fait qu'afficher et lire les saisies : les règles du jeu sont dans
    /// <see cref="SessionExercice"/> et <see cref="Progression"/>, les messages dans <see cref="MessagesJeu"/>,
    /// l'échelle du dessin dans <see cref="MiseAEchelle"/> et la sauvegarde dans <see cref="DepotProgression"/>.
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

        private const string MessageDepart = "Choisis une forme, puis génère un exercice ou entre tes dimensions.";

        private readonly DepotProgression depot;
        private readonly SessionExercice session;
        private FormeGeometrique? formeDessinee;

        /// <summary>Plus grand côté possible du dessin dans la largeur actuelle du Canvas (voir <see cref="DessinerForme"/>).</summary>
        private double placeDessin = MiseAEchelle.TailleDessinMax;

        public MainWindow(DepotProgression depot)
        {
            InitializeComponent();
            Ecran.AjusterTailleDeDepart(this);
            this.depot = depot;

            ResultatChargement chargement = depot.Charger();
            session = new SessionExercice(chargement.Progression);

            // Les textes de départ sont écrits ici seulement, pas aussi dans le XAML : un seul endroit à modifier.
            AfficherChampsSelonForme(null);
            MettreAJourBoutonsFormes(null);
            MettreAJourProgression();
            MettreAJourBoutonGenerer();
            MettreAJourMascotte(null);
            ResultatTextBlock.Text = MessageDepart;
            SignalerChargement(chargement);
        }

        private Progression Progression => session.Progression;

        private void FormeButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: string tag } && Enum.TryParse(tag, out TypeForme forme))
            {
                ChoisirForme(forme);
            }
        }

        private void ChoisirForme(TypeForme? forme)
        {
            if (!session.ChoisirForme(forme))
            {
                return;
            }

            EffacerExercice();
            AfficherFormeChoisie();
            MettreAJourMascotte(forme);
            AfficherResultat("Entre tes dimensions ou clique sur Générer.", Couleurs.Info);
        }

        private void GenererButton_Click(object sender, RoutedEventArgs e)
        {
            // La séance choisit seule l'exercice suivant (monde en cours ou forme choisie) ;
            // la fenêtre ne fait qu'adapter le message.
            FormeGeometrique? suivant = session.Generer();

            if (session.NiveauAventure is int niveau)
            {
                AfficherExerciceAventure(niveau, suivant);
                return;
            }

            if (suivant is not FormeGeometrique exercice)
            {
                AfficherResultat("Choisis d'abord une forme.", Couleurs.Erreur);
                return;
            }

            // Le nouvel exercice remet la pénalité de l'indice à zéro : la mascotte retire aussi la formule
            // et l'annonce « moitié moins d'XP », comme le font déjà le défi rapide et l'aventure.
            MettreAJourMascotte(exercice.Type);
            AfficherExercice(exercice, "À toi de jouer ! Calcule le périmètre et la surface.");
        }

        private void DefiRapideButton_Click(object sender, RoutedEventArgs e)
        {
            FormeGeometrique exercice = session.LancerDefiRapide();
            AfficherFormeChoisie();
            MettreAJourMascotte(exercice.Type);
            AfficherExercice(exercice, $"Défi rapide lancé ! Si tout est juste, tu gagnes {Progression.BonusDefiRapide} points bonus.");
        }

        private void ValiderButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ConstruireFormeDepuisSaisie(out FormeGeometrique? forme)
                || !LireReponse(PerimetreTextBox, "le périmètre", out double perimetre)
                || !LireReponse(SurfaceTextBox, "la surface", out double surface))
            {
                return;
            }

            DessinerForme(forme);
            AfficherDimensions(forme);

            ResultatValidation resultat = session.Valider(forme, perimetre, surface);
            string message = MessagesJeu.Encouragement(resultat, Random.Shared);
            string progressionMessage;

            if (resultat.Progression is ProgressionResult progression)
            {
                progressionMessage = MessagesJeu.Progression(progression);

                if (resultat.Aventure is AventureResult aventure)
                {
                    progressionMessage += MessagesJeu.Aventure(aventure);
                }

                progressionMessage += Sauvegarder();
                MettreAJourProgression();
            }
            else
            {
                progressionMessage = "\nCet exercice a déjà été compté dans ta progression.";
            }

            if (resultat.DimensionsModifiees)
            {
                progressionMessage += session.Mode == ModeExercice.Aventure
                    ? "\nPour gagner une étoile, garde les dimensions données par l'exercice."
                    : "\nLe bonus du défi ne compte que si tu gardes les dimensions données.";
            }

            MettreAJourBoutonGenerer();

            if (resultat.ToutCorrect)
            {
                // Un exercice déjà compté ne change pas la série : pas de « Super série ! » une seconde fois.
                string serieMessage = resultat.DejaCompte ? string.Empty : MessagesJeu.Serie(Progression.SerieActuelle);
                bool nouveauBadge = resultat.Progression?.NouveauxBadges.Count > 0 || resultat.Aventure?.BadgeDebloque == true;
                AfficherResultat($"{message}{progressionMessage}{serieMessage}", nouveauBadge ? Couleurs.Badge : Couleurs.Succes);
                return;
            }

            AfficherResultat(
                $"{message}{progressionMessage}\n" +
                $"Périmètre attendu : {FormatNombre(resultat.PerimetreAttendu)}\n" +
                $"Surface attendue : {FormatNombre(resultat.SurfaceAttendue)}\n" +
                $"Formule : {CatalogueFormes.Infos(forme.Type).FormuleCourte}",
                resultat.UneReponseCorrecte ? Couleurs.Partiel : Couleurs.Echec);
        }

        private void ReinitialiserButton_Click(object sender, RoutedEventArgs e)
        {
            session.Reinitialiser();
            EffacerExercice();
            AfficherFormeChoisie();
            MettreAJourMascotte(null);
            AfficherResultat(MessageDepart, Couleurs.Info);
        }

        private void ModeAventureButton_Click(object sender, RoutedEventArgs e)
        {
            var aventure = new ModeAventureWindow(Progression)
            {
                Owner = this
            };

            if (aventure.ShowDialog() == true && aventure.NiveauChoisi is int niveau)
            {
                AfficherExerciceAventure(niveau, session.LancerAventure(niveau));
            }
        }

        private void FormuleButton_Click(object sender, RoutedEventArgs e)
        {
            if (session.FormeChoisie is not TypeForme forme)
            {
                AfficherResultat("Choisis d'abord une forme pour voir la formule.", Couleurs.Erreur);
                return;
            }

            session.UtiliserFormule();
            string formule = CatalogueFormes.Infos(forme).FormuleAide;

            MascotteTextBlock.Text =
                $"Géo le robot te donne un indice !\n{formule}\nAvec l'indice, tu gagnes moitié moins d'XP.";

            AfficherResultat($"💡 Indice utilisé ! Tu gagnes 50 % d'XP en moins pour cet exercice.\n{formule}", Couleurs.Indice);
        }

        private void MiniJeuSecretButton_Click(object sender, RoutedEventArgs e)
        {
            var miniJeu = new MiniJeuSnakeWindow
            {
                Owner = this
            };

            // Le badge récompense la découverte du mini-jeu : il est donné dès que sa fenêtre se ferme.
            miniJeu.ShowDialog();

            if (Progression.DebloquerPetitFilou() is not IReadOnlyList<string> badges)
            {
                MascotteTextBlock.Text = "Le mini-jeu secret est toujours là si tu veux faire une pause.";
                AfficherResultat("Tu as retrouvé le mini-jeu secret ! Le badge Petit filou est déjà débloqué.", Couleurs.Info);
                return;
            }

            string sauvegarde = Sauvegarder();
            MettreAJourProgression();
            MascotteTextBlock.Text = "Géo le robot a vu ton clin d'œil secret ! Badge Petit filou débloqué.";

            // Le niveau gagné peut débloquer « Niveau 5 » : il est annoncé aussi.
            string autresBadges = MessagesJeu.NouveauxBadges([.. badges.Where(badge => badge != CatalogueBadges.PetitFilou)]);
            AfficherResultat(
                $"{CatalogueBadges.Icone(CatalogueBadges.PetitFilou)} Badge secret débloqué : Petit filou ! Tu gagnes aussi +1 niveau, une seule fois.{autresBadges}{sauvegarde}",
                Couleurs.Badge);
        }

        private void ResetProgressionButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult reponse = MessageBox.Show(
                "Veux-tu vraiment remettre la progression à zéro ?",
                "Réinitialiser la progression",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (reponse != MessageBoxResult.Yes)
            {
                return;
            }

            session.RemettreProgressionAZero();
            EffacerExercice();
            AfficherFormeChoisie();
            MettreAJourMascotte(null);
            string sauvegarde = Sauvegarder();
            MettreAJourProgression();
            AfficherResultat($"La progression est remise à zéro. Nouveau départ !{sauvegarde}", Couleurs.Info);
        }

        private void QuitterButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult reponse = MessageBox.Show(
                "Veux-tu vraiment quitter ?",
                "Quitter",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (reponse == MessageBoxResult.Yes)
            {
                Close();
            }
        }

        private void FormeCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (formeDessinee is not null)
            {
                DessinerForme(formeDessinee);
            }
        }

        /// <summary>Affiche l'exercice d'un monde de l'aventure, ou explique que ce monde est encore verrouillé (exercice null).</summary>
        private void AfficherExerciceAventure(int niveau, FormeGeometrique? exercice)
        {
            if (exercice is null)
            {
                AfficherResultat(
                    $"Ce monde est encore verrouillé. Gagne {Aventure.ReussitesParMonde} étoiles dans le monde précédent.",
                    Couleurs.Erreur);
                return;
            }

            int reussites = Progression.ReussitesNiveauAventure(niveau);
            AfficherFormeChoisie();
            AfficherExercice(exercice, MessagesJeu.ConsigneExerciceMonde(niveau, reussites));
            MascotteTextBlock.Text = MessagesJeu.ObjectifMonde(niveau, reussites);
        }

        /// <summary>
        /// Affiche un exercice proposé. Le bouton Générer / Suivant n'est pas mis à jour ici : les appels qui
        /// changent de mode (défi rapide, aventure) passent juste avant par <see cref="AfficherFormeChoisie"/>.
        /// </summary>
        private void AfficherExercice(FormeGeometrique exercice, string message)
        {
            RemplirDimensions(exercice);
            DessinerForme(exercice);
            AfficherDimensions(exercice);
            PerimetreTextBox.Clear();
            SurfaceTextBox.Clear();
            AfficherResultat(message, Couleurs.Succes);
        }

        /// <summary>Synchronise les boutons et les champs avec la forme choisie dans la séance.</summary>
        private void AfficherFormeChoisie()
        {
            AfficherChampsSelonForme(session.FormeChoisie);
            MettreAJourBoutonsFormes(session.FormeChoisie);
            MettreAJourBoutonGenerer();
        }

        private void EffacerExercice()
        {
            formeDessinee = null;
            FormeCanvas.Children.Clear();
            DimensionsTextBlock.Text = string.Empty;

            foreach (TextBox zone in ToutesLesZonesDeSaisie())
            {
                zone.Clear();
            }
        }

        private TextBox[] ToutesLesZonesDeSaisie() =>
        [
            CoteTextBox, LongueurTextBox, LargeurTextBox, RayonTextBox, BaseTextBox, C1TextBox, C2TextBox,
            HauteurTextBox, GrandRayonTextBox, PetitRayonTextBox, PerimetreTextBox, SurfaceTextBox
        ];

        private void MettreAJourBoutonsFormes(TypeForme? forme)
        {
            Button[] boutons = [CarreButton, RectangleButton, CercleButton, TriangleButton, EllipseButton];

            foreach (Button bouton in boutons)
            {
                bool selectionne = forme is not null && bouton.Tag as string == forme.ToString();
                bouton.Background = Couleurs.Pinceau(selectionne ? "#FFD76B" : "#F7FBFF");
                bouton.BorderBrush = Couleurs.Pinceau(selectionne ? "#EEA83B" : "#B9DCEB");
                bouton.FontWeight = selectionne ? FontWeights.Bold : FontWeights.SemiBold;

                // La forme choisie ne se voyait qu'à la couleur : un lecteur d'écran l'annonce aussi.
                string nom = CatalogueFormes.Infos(Enum.Parse<TypeForme>((string)bouton.Tag)).Nom;
                AutomationProperties.SetName(bouton, selectionne ? $"{nom}, forme choisie" : nom);
            }
        }

        private void MettreAJourBoutonGenerer()
        {
            bool aventure = session.NiveauAventure is not null;
            GenererButton.Content = aventure ? "Suivant" : "Générer";
            GenererButton.Background = Couleurs.Pinceau(aventure ? "#CFF0D8" : "#BDE7F6");
            GenererButton.BorderBrush = Couleurs.Pinceau(aventure ? "#79C98A" : "#75BBD4");
        }

        private void AfficherChampsSelonForme(TypeForme? forme)
        {
            CarrePanel.Visibility = Visible(forme == TypeForme.Carre);
            RectanglePanel.Visibility = Visible(forme == TypeForme.Rectangle);
            CerclePanel.Visibility = Visible(forme == TypeForme.Cercle);
            TrianglePanel.Visibility = Visible(forme == TypeForme.Triangle);
            EllipsePanel.Visibility = Visible(forme == TypeForme.Ellipse);

            static Visibility Visible(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
        }

        private void RemplirDimensions(FormeGeometrique forme)
        {
            switch (forme)
            {
                case FormeCarre carre:
                    CoteTextBox.Text = FormatNombre(carre.UneValeur);
                    break;
                case FormeRectangle rectangle:
                    LongueurTextBox.Text = FormatNombre(rectangle.UneValeur);
                    LargeurTextBox.Text = FormatNombre(rectangle.Largeur);
                    break;
                case FormeCercle cercle:
                    RayonTextBox.Text = FormatNombre(cercle.UneValeur);
                    break;
                case FormeTriangle triangle:
                    BaseTextBox.Text = FormatNombre(triangle.UneValeur);
                    C1TextBox.Text = FormatNombre(triangle.C1);
                    C2TextBox.Text = FormatNombre(triangle.C2);
                    HauteurTextBox.Text = FormatNombre(triangle.Haut);
                    break;
                case FormeEllipse ellipse:
                    GrandRayonTextBox.Text = FormatNombre(ellipse.UneValeur);
                    PetitRayonTextBox.Text = FormatNombre(ellipse.PR);
                    break;
            }
        }

        private bool ConstruireFormeDepuisSaisie([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out FormeGeometrique? forme)
        {
            forme = null;

            switch (session.FormeChoisie)
            {
                case TypeForme.Carre:
                    if (LireDimension(CoteTextBox, "le côté", out double cote))
                    {
                        forme = new FormeCarre { UneValeur = cote };
                    }

                    break;

                case TypeForme.Rectangle:
                    if (LireDimension(LongueurTextBox, "la longueur", out double longueur)
                        && LireDimension(LargeurTextBox, "la largeur", out double largeur))
                    {
                        forme = new FormeRectangle { UneValeur = longueur, Largeur = largeur };
                    }

                    break;

                case TypeForme.Cercle:
                    if (LireDimension(RayonTextBox, "le rayon", out double rayon))
                    {
                        forme = new FormeCercle { UneValeur = rayon };
                    }

                    break;

                case TypeForme.Triangle:
                    if (LireDimension(BaseTextBox, "la base", out double baseTriangle)
                        && LireDimension(C1TextBox, "le côté 1", out double c1)
                        && LireDimension(C2TextBox, "le côté 2", out double c2)
                        && LireDimension(HauteurTextBox, "la hauteur", out double hauteur))
                    {
                        forme = new FormeTriangle { UneValeur = baseTriangle, C1 = c1, C2 = c2, Haut = hauteur };
                    }

                    break;

                case TypeForme.Ellipse:
                    if (LireDimension(GrandRayonTextBox, "le grand rayon", out double grandRayon)
                        && LireDimension(PetitRayonTextBox, "le petit rayon", out double petitRayon))
                    {
                        forme = new FormeEllipse { UneValeur = grandRayon, PR = petitRayon };
                    }

                    break;

                default:
                    AfficherResultat("Choisis d'abord une forme.", Couleurs.Erreur);
                    return false;
            }

            if (forme is null)
            {
                return false;
            }

            if (forme.Valider() is string erreur)
            {
                AfficherResultat(erreur, Couleurs.Erreur);
                forme = null;
                return false;
            }

            return true;
        }

        private bool LireDimension(TextBox zone, string nom, out double valeur)
        {
            string maximum = FormatNombre(FormeGeometrique.DimensionMax);
            return LireNombre(zone, FormeGeometrique.DimensionMax, $"Entre un nombre positif pour {nom} (au plus {maximum}).", out valeur);
        }

        private bool LireReponse(TextBox zone, string nom, out double valeur)
        {
            return LireNombre(zone, double.MaxValue, $"Entre uniquement un nombre positif pour {nom}.", out valeur);
        }

        private bool LireNombre(TextBox zone, double maximum, string messageErreur, out double valeur)
        {
            if (LecteurNombre.EssayerLirePositif(zone.Text, maximum, out valeur))
            {
                return true;
            }

            AfficherResultat(messageErreur, Couleurs.Erreur);
            zone.Focus();
            return false;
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

        private void AfficherDimensions(FormeGeometrique forme)
        {
            DimensionsTextBlock.Text = forme switch
            {
                FormeCarre carre => $"Carré : côté {FormatNombre(carre.UneValeur)}",
                FormeRectangle rectangle => $"Rectangle : longueur {FormatNombre(rectangle.UneValeur)}, largeur {FormatNombre(rectangle.Largeur)}",
                FormeCercle cercle => $"Cercle : rayon {FormatNombre(cercle.UneValeur)}",
                FormeTriangle triangle => $"Triangle : base {FormatNombre(triangle.UneValeur)}, côté 1 {FormatNombre(triangle.C1)}, côté 2 {FormatNombre(triangle.C2)}, hauteur {FormatNombre(triangle.Haut)}",
                FormeEllipse ellipse => $"Ellipse : grand rayon {FormatNombre(ellipse.UneValeur)}, petit rayon {FormatNombre(ellipse.PR)}. Son périmètre est une approximation.",
                _ => string.Empty
            };
        }

        private void MettreAJourProgression()
        {
            ScoreTextBlock.Text = $"⭐ Score : {Progression.Score}";
            NiveauTextBlock.Text = $"🧠 Niveau : {Progression.Niveau}";
            XpTextBlock.Text = $"XP : {Progression.XP} / {Progression.XpParNiveau}";
            XpProgressBar.Maximum = Progression.XpParNiveau;
            XpProgressBar.Value = Progression.XP;
            SerieTextBlock.Text = $"🔥 Série : {Progression.SerieActuelle}";
            RecordTextBlock.Text = $"🏆 Record : {Progression.MeilleureSerie}";
            MettreAJourBadgesVisuels();
        }

        private void MettreAJourBadgesVisuels()
        {
            BadgesWrapPanel.Children.Clear();

            foreach (InfosBadge badge in CatalogueBadges.Tous)
            {
                bool estDebloque = Progression.Badges.Contains(badge.Nom);

                var carte = new Border
                {
                    Width = 86,
                    Height = 88,
                    CornerRadius = new CornerRadius(14),
                    BorderThickness = new Thickness(2),
                    BorderBrush = Couleurs.Pinceau(estDebloque ? "#E4A72A" : "#C6CED6"),
                    Background = Couleurs.Pinceau(estDebloque ? "#FFF2B8" : "#EEF1F4"),
                    Opacity = estDebloque ? 1 : 0.68
                };

                // La description n'était qu'une infobulle de souris. Le badge devient un élément qu'on atteint
                // au clavier (l'infobulle s'ouvre aussi au focus) et qu'un lecteur d'écran lit en entier.
                var badgeAccessible = new Label
                {
                    Content = carte,
                    Padding = new Thickness(0),
                    Margin = new Thickness(0, 0, 8, 8),
                    Focusable = true,
                    IsTabStop = true,
                    ToolTip = badge.Description
                };
                AutomationProperties.SetName(badgeAccessible, $"Badge {badge.Nom}, {(estDebloque ? "débloqué" : "verrouillé")}");
                AutomationProperties.SetHelpText(badgeAccessible, badge.Description);

                var pile = new StackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                var icone = new TextBlock
                {
                    Text = estDebloque ? badge.Icone : "🔒",
                    FontSize = 26,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center
                };

                // Un lecteur d'écran lirait le nom de l'emoji : on lui donne plutôt l'état du badge.
                AutomationProperties.SetName(icone, estDebloque ? "Badge débloqué" : "Badge verrouillé");
                pile.Children.Add(icone);

                pile.Children.Add(new TextBlock
                {
                    Text = badge.Nom == CatalogueBadges.PremierExercice ? "Premier exo" : badge.Nom,
                    FontSize = 11,
                    FontWeight = estDebloque ? FontWeights.Bold : FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(4, 4, 4, 0)
                });

                carte.Child = pile;
                BadgesWrapPanel.Children.Add(badgeAccessible);
            }
        }

        private void MettreAJourMascotte(TypeForme? forme)
        {
            MascotteTextBlock.Text = forme is TypeForme type
                ? CatalogueFormes.Infos(type).Conseil
                : "Le périmètre, c'est le tour de la figure !";
        }

        /// <summary>Enregistre la progression ; renvoie un avertissement à afficher si le disque a refusé.</summary>
        private string Sauvegarder()
        {
            return depot.Sauvegarder(Progression)
                ? string.Empty
                : "\n⚠️ Ta progression n'a pas pu être enregistrée sur cet ordinateur.";
        }

        private void SignalerChargement(ResultatChargement chargement)
        {
            switch (chargement.Etat)
            {
                case EtatChargement.Recuperee:
                    AfficherResultat(
                        "Ta sauvegarde était abîmée : une copie a été gardée et tu repars de zéro.",
                        Couleurs.Partiel);
                    break;

                case EtatChargement.Illisible:
                    AfficherResultat(
                        "Ta sauvegarde n'a pas pu être lue. Elle ne sera pas modifiée : ta progression d'aujourd'hui ne sera pas enregistrée.",
                        Couleurs.Partiel);
                    break;
            }
        }

        private void AfficherResultat(string message, (string Fond, string Bordure) couleurs)
        {
            ResultatTextBlock.Text = message;
            ResultatBorder.Background = Couleurs.Pinceau(couleurs.Fond);
            ResultatBorder.BorderBrush = Couleurs.Pinceau(couleurs.Bordure);

            var animation = new DoubleAnimation(0.72, 1, TimeSpan.FromMilliseconds(240))
            {
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 }
            };
            ResultatBorder.BeginAnimation(OpacityProperty, animation);

            // La zone est déclarée « live » dans le XAML : on prévient le lecteur d'écran qu'elle a changé.
            UIElementAutomationPeer.FromElement(ResultatTextBlock)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }

        private static string FormatNombre(double valeur) => MessagesJeu.Nombre(valeur);
    }
}
