using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Geometrie.Core;

/// <summary>
/// Tout ce que fait la fenêtre principale, sans rien de WPF : les saisies, les textes affichés, les commandes
/// des boutons et le déroulement d'une séance. La fenêtre ne fait que lier ses contrôles à ces propriétés
/// et dessiner la forme. Les règles du jeu restent dans <see cref="SessionExercice"/> et <see cref="Progression"/>,
/// les messages dans <see cref="MessagesJeu"/> et la sauvegarde dans <see cref="DepotProgression"/>.
/// </summary>
public sealed class FenetrePrincipaleViewModel : INotifyPropertyChanged
{
    private const string MessageDepart = "Choisis une forme, puis génère un exercice ou entre tes dimensions.";

    private readonly DepotProgression depot;
    private readonly IServicesFenetrePrincipale services;
    private readonly SessionExercice session;
    private readonly Random hasard;

    private string cote = string.Empty;
    private string longueur = string.Empty;
    private string largeur = string.Empty;
    private string rayon = string.Empty;
    private string baseTriangle = string.Empty;
    private string cote1 = string.Empty;
    private string cote2 = string.Empty;
    private string hauteur = string.Empty;
    private string grandRayon = string.Empty;
    private string petitRayon = string.Empty;
    private string perimetre = string.Empty;
    private string surface = string.Empty;

    private string dimensionsTexte = string.Empty;
    private string mascotte = string.Empty;
    private string resultatTexte = string.Empty;
    private string resultatFond = PaletteResultat.Info.Fond;
    private string resultatBordure = PaletteResultat.Info.Bordure;
    private FormeGeometrique? formeDessinee;
    private IReadOnlyList<BadgeViewModel> badges = [];

    public FenetrePrincipaleViewModel(DepotProgression depot, IServicesFenetrePrincipale services, Random? hasard = null)
    {
        ArgumentNullException.ThrowIfNull(depot);
        ArgumentNullException.ThrowIfNull(services);

        this.depot = depot;
        this.services = services;
        this.hasard = hasard ?? Random.Shared;

        ResultatChargement chargement = depot.Charger();
        session = new SessionExercice(chargement.Progression, this.hasard);

        Formes = [.. CatalogueFormes.Toutes.Select(forme => new ChoixFormeViewModel(forme, ChoisirForme))];

        GenererCommande = new CommandeSimple(Generer);
        DefiRapideCommande = new CommandeSimple(LancerDefiRapide);
        ModeAventureCommande = new CommandeSimple(OuvrirModeAventure);
        ReinitialiserCommande = new CommandeSimple(Reinitialiser);
        ValiderCommande = new CommandeSimple(Valider);
        FormuleCommande = new CommandeSimple(UtiliserFormule);
        QuitterCommande = new CommandeSimple(Quitter);
        ReinitialiserProgressionCommande = new CommandeSimple(ReinitialiserProgression);
        MiniJeuSecretCommande = new CommandeSimple(OuvrirMiniJeu);

        // Les textes de départ sont écrits ici seulement, pas aussi dans le XAML : un seul endroit à modifier.
        ActualiserProgression();
        ActualiserFormeChoisie();
        MettreAJourMascotte(null);
        resultatTexte = MessageDepart;
        SignalerChargement(chargement);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Levé à chaque nouveau message de résultat, même identique au précédent : la fenêtre l'anime et l'annonce.</summary>
    public event EventHandler? ResultatAffiche;

    /// <summary>Levé quand une saisie est refusée : la fenêtre remet le curseur dans la zone concernée.</summary>
    public event EventHandler<ChampSaisie>? FocusDemande;

    // Commandes des boutons.
    public ICommand GenererCommande { get; }

    public ICommand DefiRapideCommande { get; }

    public ICommand ModeAventureCommande { get; }

    public ICommand ReinitialiserCommande { get; }

    public ICommand ValiderCommande { get; }

    public ICommand FormuleCommande { get; }

    public ICommand QuitterCommande { get; }

    public ICommand ReinitialiserProgressionCommande { get; }

    public ICommand MiniJeuSecretCommande { get; }

    /// <summary>Les cinq boutons de choix de forme.</summary>
    public IReadOnlyList<ChoixFormeViewModel> Formes { get; }

    // Zones de dimensions, visibles selon la forme choisie.
    public bool EstCarre => session.FormeChoisie == TypeForme.Carre;

    public bool EstRectangle => session.FormeChoisie == TypeForme.Rectangle;

    public bool EstCercle => session.FormeChoisie == TypeForme.Cercle;

    public bool EstTriangle => session.FormeChoisie == TypeForme.Triangle;

    public bool EstEllipse => session.FormeChoisie == TypeForme.Ellipse;

    // Saisies : une propriété par zone de texte.
    public string Cote
    {
        get => cote;
        set => Definir(ref cote, value);
    }

    public string Longueur
    {
        get => longueur;
        set => Definir(ref longueur, value);
    }

    public string Largeur
    {
        get => largeur;
        set => Definir(ref largeur, value);
    }

    public string Rayon
    {
        get => rayon;
        set => Definir(ref rayon, value);
    }

    public string BaseTriangle
    {
        get => baseTriangle;
        set => Definir(ref baseTriangle, value);
    }

    public string Cote1
    {
        get => cote1;
        set => Definir(ref cote1, value);
    }

    public string Cote2
    {
        get => cote2;
        set => Definir(ref cote2, value);
    }

    public string Hauteur
    {
        get => hauteur;
        set => Definir(ref hauteur, value);
    }

    public string GrandRayon
    {
        get => grandRayon;
        set => Definir(ref grandRayon, value);
    }

    public string PetitRayon
    {
        get => petitRayon;
        set => Definir(ref petitRayon, value);
    }

    public string Perimetre
    {
        get => perimetre;
        set => Definir(ref perimetre, value);
    }

    public string Surface
    {
        get => surface;
        set => Definir(ref surface, value);
    }

    /// <summary>Forme à dessiner, ou <c>null</c> s'il n'y a rien à montrer. La fenêtre la dessine à l'échelle du Canvas.</summary>
    public FormeGeometrique? FormeDessinee
    {
        get => formeDessinee;
        private set
        {
            // Toujours notifié : deux formes de mêmes dimensions restent deux dessins à refaire.
            formeDessinee = value;
            Notifier();
        }
    }

    public string DimensionsTexte
    {
        get => dimensionsTexte;
        private set => Definir(ref dimensionsTexte, value);
    }

    public string MascotteTexte
    {
        get => mascotte;
        private set => Definir(ref mascotte, value);
    }

    public string ResultatTexte
    {
        get => resultatTexte;
        private set => Definir(ref resultatTexte, value);
    }

    public string ResultatFond
    {
        get => resultatFond;
        private set => Definir(ref resultatFond, value);
    }

    public string ResultatBordure
    {
        get => resultatBordure;
        private set => Definir(ref resultatBordure, value);
    }

    /// <summary>« Suivant » dans un monde de l'aventure, « Générer » sinon.</summary>
    public string TexteGenerer => EstEnAventure ? "Suivant" : "Générer";

    public bool EstEnAventure => session.NiveauAventure is not null;

    // Progression.
    public string ScoreTexte => $"⭐ Score : {Progression.Score}";

    public string NiveauTexte => $"🧠 Niveau : {Progression.Niveau}";

    public string XpTexte => $"XP : {Progression.XP} / {Progression.XpParNiveau}";

    // XpParNiveau est une constante, mais la barre d'XP lie cette propriété depuis le XAML : elle doit rester d'instance.
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822", Justification = "Lié depuis le XAML")]
    public double XpMax => Progression.XpParNiveau;

    public double XpValeur => Progression.XP;

    public string SerieTexte => $"🔥 Série : {Progression.SerieActuelle}";

    public string RecordTexte => $"🏆 Record : {Progression.MeilleureSerie}";

    public IReadOnlyList<BadgeViewModel> Badges
    {
        get => badges;
        private set => Definir(ref badges, value);
    }

    internal SessionExercice Session => session;

    private Progression Progression => session.Progression;

    private void ChoisirForme(TypeForme forme)
    {
        if (!session.ChoisirForme(forme))
        {
            return;
        }

        EffacerExercice();
        ActualiserFormeChoisie();
        MettreAJourMascotte(forme);
        AfficherResultat("Entre tes dimensions ou clique sur Générer.", PaletteResultat.Info);
    }

    private void Generer()
    {
        // La séance choisit seule l'exercice suivant (monde en cours ou forme choisie) ;
        // le ViewModel ne fait qu'adapter le message.
        FormeGeometrique? suivant = session.Generer();

        if (session.NiveauAventure is int niveau)
        {
            AfficherExerciceAventure(niveau, suivant);
            return;
        }

        if (suivant is not FormeGeometrique exercice)
        {
            AfficherResultat("Choisis d'abord une forme.", PaletteResultat.Erreur);
            return;
        }

        // Le nouvel exercice remet la pénalité de l'indice à zéro : la mascotte retire aussi la formule
        // et l'annonce « moitié moins d'XP », comme le font déjà le défi rapide et l'aventure.
        MettreAJourMascotte(exercice.Type);
        AfficherExercice(exercice, "À toi de jouer ! Calcule le périmètre et la surface.");
    }

    private void LancerDefiRapide()
    {
        FormeGeometrique exercice = session.LancerDefiRapide();
        ActualiserFormeChoisie();
        MettreAJourMascotte(exercice.Type);
        AfficherExercice(exercice, $"Défi rapide lancé ! Si tout est juste, tu gagnes {Progression.BonusDefiRapide} points bonus.");
    }

    private void Valider()
    {
        if (!ConstruireFormeDepuisSaisie(out FormeGeometrique? forme)
            || !LireReponse(ChampSaisie.Perimetre, Perimetre, "le périmètre", out double perimetreSaisi)
            || !LireReponse(ChampSaisie.Surface, Surface, "la surface", out double surfaceSaisie))
        {
            return;
        }

        FormeDessinee = forme;
        AfficherDimensions(forme);

        ResultatValidation resultat = session.Valider(forme, perimetreSaisi, surfaceSaisie);
        string message = MessagesJeu.Encouragement(resultat, hasard);
        string progressionMessage;

        if (resultat.Progression is ProgressionResult progression)
        {
            progressionMessage = MessagesJeu.Progression(progression);

            if (resultat.Aventure is AventureResult aventure)
            {
                progressionMessage += MessagesJeu.Aventure(aventure);
            }

            progressionMessage += Sauvegarder();
            ActualiserProgression();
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

        ActualiserBoutonGenerer();

        if (resultat.ToutCorrect)
        {
            // Un exercice déjà compté ne change pas la série : pas de « Super série ! » une seconde fois.
            string serieMessage = resultat.DejaCompte ? string.Empty : MessagesJeu.Serie(Progression.SerieActuelle);
            bool nouveauBadge = resultat.Progression?.NouveauxBadges.Count > 0 || resultat.Aventure?.BadgeDebloque == true;
            AfficherResultat($"{message}{progressionMessage}{serieMessage}", nouveauBadge ? PaletteResultat.Badge : PaletteResultat.Succes);
            return;
        }

        AfficherResultat(
            $"{message}{progressionMessage}\n" +
            $"Périmètre attendu : {MessagesJeu.Nombre(resultat.PerimetreAttendu)}\n" +
            $"Surface attendue : {MessagesJeu.Nombre(resultat.SurfaceAttendue)}\n" +
            $"Formule : {CatalogueFormes.Infos(forme.Type).FormuleCourte}",
            resultat.UneReponseCorrecte ? PaletteResultat.Partiel : PaletteResultat.Echec);
    }

    private void Reinitialiser()
    {
        session.Reinitialiser();
        EffacerExercice();
        ActualiserFormeChoisie();
        MettreAJourMascotte(null);
        AfficherResultat(MessageDepart, PaletteResultat.Info);
    }

    private void OuvrirModeAventure()
    {
        if (services.ChoisirMondeAventure(Progression) is int niveau)
        {
            AfficherExerciceAventure(niveau, session.LancerAventure(niveau));
        }
    }

    private void UtiliserFormule()
    {
        if (session.FormeChoisie is not TypeForme forme)
        {
            AfficherResultat("Choisis d'abord une forme pour voir la formule.", PaletteResultat.Erreur);
            return;
        }

        session.UtiliserFormule();
        string formule = CatalogueFormes.Infos(forme).FormuleAide;

        MascotteTexte = $"Géo le robot te donne un indice !\n{formule}\nAvec l'indice, tu gagnes moitié moins d'XP.";

        AfficherResultat($"💡 Indice utilisé ! Tu gagnes 50 % d'XP en moins pour cet exercice.\n{formule}", PaletteResultat.Indice);
    }

    private void OuvrirMiniJeu()
    {
        // Le badge récompense la découverte du mini-jeu : il est donné dès que sa fenêtre se ferme.
        services.OuvrirMiniJeu();

        if (Progression.DebloquerPetitFilou() is not IReadOnlyList<string> nouveaux)
        {
            MascotteTexte = "Le mini-jeu secret est toujours là si tu veux faire une pause.";
            AfficherResultat("Tu as retrouvé le mini-jeu secret ! Le badge Petit filou est déjà débloqué.", PaletteResultat.Info);
            return;
        }

        string sauvegarde = Sauvegarder();
        ActualiserProgression();
        MascotteTexte = "Géo le robot a vu ton clin d'œil secret ! Badge Petit filou débloqué.";

        // Le niveau gagné peut débloquer « Niveau 5 » : il est annoncé aussi.
        string autresBadges = MessagesJeu.NouveauxBadges([.. nouveaux.Where(badge => badge != CatalogueBadges.PetitFilou)]);
        AfficherResultat(
            $"{CatalogueBadges.Icone(CatalogueBadges.PetitFilou)} Badge secret débloqué : Petit filou ! Tu gagnes aussi +1 niveau, une seule fois.{autresBadges}{sauvegarde}",
            PaletteResultat.Badge);
    }

    private void ReinitialiserProgression()
    {
        if (!services.Confirmer("Veux-tu vraiment remettre la progression à zéro ?", "Réinitialiser la progression"))
        {
            return;
        }

        session.RemettreProgressionAZero();
        EffacerExercice();
        ActualiserFormeChoisie();
        MettreAJourMascotte(null);
        string sauvegarde = Sauvegarder();
        ActualiserProgression();
        AfficherResultat($"La progression est remise à zéro. Nouveau départ !{sauvegarde}", PaletteResultat.Info);
    }

    private void Quitter()
    {
        if (services.Confirmer("Veux-tu vraiment quitter ?", "Quitter"))
        {
            services.Fermer();
        }
    }

    /// <summary>Affiche l'exercice d'un monde de l'aventure, ou explique que ce monde est encore verrouillé (exercice null).</summary>
    private void AfficherExerciceAventure(int niveau, FormeGeometrique? exercice)
    {
        if (exercice is null)
        {
            AfficherResultat(
                $"Ce monde est encore verrouillé. Gagne {Aventure.ReussitesParMonde} étoiles dans le monde précédent.",
                PaletteResultat.Erreur);
            return;
        }

        int reussites = Progression.ReussitesNiveauAventure(niveau);
        ActualiserFormeChoisie();
        AfficherExercice(exercice, MessagesJeu.ConsigneExerciceMonde(niveau, reussites));
        MascotteTexte = MessagesJeu.ObjectifMonde(niveau, reussites);
    }

    /// <summary>
    /// Affiche un exercice proposé. Le bouton Générer / Suivant n'est pas mis à jour ici : les appels qui
    /// changent de mode (défi rapide, aventure) passent juste avant par <see cref="ActualiserFormeChoisie"/>.
    /// </summary>
    private void AfficherExercice(FormeGeometrique exercice, string message)
    {
        RemplirDimensions(exercice);
        FormeDessinee = exercice;
        AfficherDimensions(exercice);
        Perimetre = string.Empty;
        Surface = string.Empty;
        AfficherResultat(message, PaletteResultat.Succes);
    }

    /// <summary>Synchronise les boutons et les champs avec la forme choisie dans la séance.</summary>
    private void ActualiserFormeChoisie()
    {
        foreach (ChoixFormeViewModel choix in Formes)
        {
            choix.EstChoisie = session.FormeChoisie == choix.Type;
        }

        Notifier(nameof(EstCarre));
        Notifier(nameof(EstRectangle));
        Notifier(nameof(EstCercle));
        Notifier(nameof(EstTriangle));
        Notifier(nameof(EstEllipse));
        ActualiserBoutonGenerer();
    }

    private void ActualiserBoutonGenerer()
    {
        Notifier(nameof(EstEnAventure));
        Notifier(nameof(TexteGenerer));
    }

    private void ActualiserProgression()
    {
        Badges = [.. CatalogueBadges.Tous.Select(badge => new BadgeViewModel(badge, Progression.Badges.Contains(badge.Nom)))];
        Notifier(nameof(ScoreTexte));
        Notifier(nameof(NiveauTexte));
        Notifier(nameof(XpTexte));
        Notifier(nameof(XpMax));
        Notifier(nameof(XpValeur));
        Notifier(nameof(SerieTexte));
        Notifier(nameof(RecordTexte));
    }

    private void EffacerExercice()
    {
        FormeDessinee = null;
        DimensionsTexte = string.Empty;
        Cote = string.Empty;
        Longueur = string.Empty;
        Largeur = string.Empty;
        Rayon = string.Empty;
        BaseTriangle = string.Empty;
        Cote1 = string.Empty;
        Cote2 = string.Empty;
        Hauteur = string.Empty;
        GrandRayon = string.Empty;
        PetitRayon = string.Empty;
        Perimetre = string.Empty;
        Surface = string.Empty;
    }

    private void RemplirDimensions(FormeGeometrique forme)
    {
        switch (forme)
        {
            case FormeCarre carre:
                Cote = MessagesJeu.Nombre(carre.UneValeur);
                break;
            case FormeRectangle rectangle:
                Longueur = MessagesJeu.Nombre(rectangle.UneValeur);
                Largeur = MessagesJeu.Nombre(rectangle.Largeur);
                break;
            case FormeCercle cercle:
                Rayon = MessagesJeu.Nombre(cercle.UneValeur);
                break;
            case FormeTriangle triangle:
                BaseTriangle = MessagesJeu.Nombre(triangle.UneValeur);
                Cote1 = MessagesJeu.Nombre(triangle.C1);
                Cote2 = MessagesJeu.Nombre(triangle.C2);
                Hauteur = MessagesJeu.Nombre(triangle.Haut);
                break;
            case FormeEllipse ellipse:
                GrandRayon = MessagesJeu.Nombre(ellipse.UneValeur);
                PetitRayon = MessagesJeu.Nombre(ellipse.PR);
                break;
        }
    }

    private bool ConstruireFormeDepuisSaisie([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out FormeGeometrique? forme)
    {
        forme = null;

        switch (session.FormeChoisie)
        {
            case TypeForme.Carre:
                if (LireDimension(ChampSaisie.Cote, Cote, "le côté", out double valeurCote))
                {
                    forme = new FormeCarre { UneValeur = valeurCote };
                }

                break;

            case TypeForme.Rectangle:
                if (LireDimension(ChampSaisie.Longueur, Longueur, "la longueur", out double valeurLongueur)
                    && LireDimension(ChampSaisie.Largeur, Largeur, "la largeur", out double valeurLargeur))
                {
                    forme = new FormeRectangle { UneValeur = valeurLongueur, Largeur = valeurLargeur };
                }

                break;

            case TypeForme.Cercle:
                if (LireDimension(ChampSaisie.Rayon, Rayon, "le rayon", out double valeurRayon))
                {
                    forme = new FormeCercle { UneValeur = valeurRayon };
                }

                break;

            case TypeForme.Triangle:
                if (LireDimension(ChampSaisie.Base, BaseTriangle, "la base", out double valeurBase)
                    && LireDimension(ChampSaisie.Cote1, Cote1, "le côté 1", out double valeurC1)
                    && LireDimension(ChampSaisie.Cote2, Cote2, "le côté 2", out double valeurC2)
                    && LireDimension(ChampSaisie.Hauteur, Hauteur, "la hauteur", out double valeurHauteur))
                {
                    forme = new FormeTriangle { UneValeur = valeurBase, C1 = valeurC1, C2 = valeurC2, Haut = valeurHauteur };
                }

                break;

            case TypeForme.Ellipse:
                if (LireDimension(ChampSaisie.GrandRayon, GrandRayon, "le grand rayon", out double valeurGrandRayon)
                    && LireDimension(ChampSaisie.PetitRayon, PetitRayon, "le petit rayon", out double valeurPetitRayon))
                {
                    forme = new FormeEllipse { UneValeur = valeurGrandRayon, PR = valeurPetitRayon };
                }

                break;

            default:
                AfficherResultat("Choisis d'abord une forme.", PaletteResultat.Erreur);
                return false;
        }

        if (forme is null)
        {
            return false;
        }

        if (forme.Valider() is string erreur)
        {
            AfficherResultat(erreur, PaletteResultat.Erreur);
            forme = null;
            return false;
        }

        return true;
    }

    private bool LireDimension(ChampSaisie champ, string texte, string nom, out double valeur)
    {
        string maximum = MessagesJeu.Nombre(FormeGeometrique.DimensionMax);
        return LireNombre(champ, texte, FormeGeometrique.DimensionMax, $"Entre un nombre positif pour {nom} (au plus {maximum}).", out valeur);
    }

    private bool LireReponse(ChampSaisie champ, string texte, string nom, out double valeur)
    {
        return LireNombre(champ, texte, double.MaxValue, $"Entre uniquement un nombre positif pour {nom}.", out valeur);
    }

    private bool LireNombre(ChampSaisie champ, string texte, double maximum, string messageErreur, out double valeur)
    {
        if (LecteurNombre.EssayerLirePositif(texte, maximum, out valeur))
        {
            return true;
        }

        AfficherResultat(messageErreur, PaletteResultat.Erreur);
        FocusDemande?.Invoke(this, champ);
        return false;
    }

    private void AfficherDimensions(FormeGeometrique forme)
    {
        DimensionsTexte = forme switch
        {
            FormeCarre carre => $"Carré : côté {MessagesJeu.Nombre(carre.UneValeur)}",
            FormeRectangle rectangle => $"Rectangle : longueur {MessagesJeu.Nombre(rectangle.UneValeur)}, largeur {MessagesJeu.Nombre(rectangle.Largeur)}",
            FormeCercle cercle => $"Cercle : rayon {MessagesJeu.Nombre(cercle.UneValeur)}",
            FormeTriangle triangle => $"Triangle : base {MessagesJeu.Nombre(triangle.UneValeur)}, côté 1 {MessagesJeu.Nombre(triangle.C1)}, côté 2 {MessagesJeu.Nombre(triangle.C2)}, hauteur {MessagesJeu.Nombre(triangle.Haut)}",
            FormeEllipse ellipse => $"Ellipse : grand rayon {MessagesJeu.Nombre(ellipse.UneValeur)}, petit rayon {MessagesJeu.Nombre(ellipse.PR)}. Son périmètre est une approximation.",
            _ => string.Empty
        };
    }

    private void MettreAJourMascotte(TypeForme? forme)
    {
        MascotteTexte = forme is TypeForme type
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
                    PaletteResultat.Partiel);
                break;

            case EtatChargement.Illisible:
                AfficherResultat(
                    "Ta sauvegarde n'a pas pu être lue. Elle ne sera pas modifiée : ta progression d'aujourd'hui ne sera pas enregistrée.",
                    PaletteResultat.Partiel);
                break;
        }
    }

    private void AfficherResultat(string message, (string Fond, string Bordure) couleurs)
    {
        ResultatTexte = message;
        ResultatFond = couleurs.Fond;
        ResultatBordure = couleurs.Bordure;
        ResultatAffiche?.Invoke(this, EventArgs.Empty);
    }

    private void Definir<T>(ref T champ, T valeur, [CallerMemberName] string? nom = null)
    {
        if (EqualityComparer<T>.Default.Equals(champ, valeur))
        {
            return;
        }

        champ = valeur;
        Notifier(nom);
    }

    private void Notifier([CallerMemberName] string? nom = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
    }
}
