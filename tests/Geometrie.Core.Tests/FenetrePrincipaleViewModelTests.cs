using System.Globalization;
using Geometrie.Core;

namespace Geometrie.Core.Tests;

public sealed class FenetrePrincipaleViewModelTests : IDisposable
{
    private readonly string dossier = Path.Combine(Path.GetTempPath(), "geometrie-tests-" + Guid.NewGuid().ToString("N"));
    private readonly ServicesFactices services = new();

    private string Fichier => Path.Combine(dossier, "progression.json");

    public void Dispose()
    {
        if (Directory.Exists(dossier))
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void AuDepartLesTextesSontCeuxDeLAncienneFenetre()
    {
        FenetrePrincipaleViewModel vm = Creer();

        Assert.Equal("Choisis une forme, puis génère un exercice ou entre tes dimensions.", vm.ResultatTexte);
        Assert.Equal(PaletteResultat.Info.Fond, vm.ResultatFond);
        Assert.Equal("Le périmètre, c'est le tour de la figure !", vm.MascotteTexte);
        Assert.Equal("Générer", vm.TexteGenerer);
        Assert.False(vm.EstEnAventure);
        Assert.Equal("⭐ Score : 0", vm.ScoreTexte);
        Assert.Equal("🧠 Niveau : 1", vm.NiveauTexte);
        Assert.Equal("XP : 0 / 100", vm.XpTexte);
        Assert.Equal(100.0, vm.XpMax);
        Assert.Equal(0.0, vm.XpValeur);
        Assert.Equal("🔥 Série : 0", vm.SerieTexte);
        Assert.Equal("🏆 Record : 0", vm.RecordTexte);
        Assert.Equal(string.Empty, vm.DimensionsTexte);
        Assert.Null(vm.FormeDessinee);
        Assert.All(vm.Formes, forme => Assert.False(forme.EstChoisie));
        Assert.False(vm.EstCarre || vm.EstRectangle || vm.EstCercle || vm.EstTriangle || vm.EstEllipse);
    }

    [Fact]
    public void LesBadgesSontTousVerrouillesAuDepartAvecUnNomAccessible()
    {
        FenetrePrincipaleViewModel vm = Creer();

        Assert.Equal(CatalogueBadges.Tous.Count, vm.Badges.Count);
        Assert.All(vm.Badges, badge =>
        {
            Assert.False(badge.EstDebloque);
            Assert.Equal("🔒", badge.Icone);
            Assert.Equal("Badge verrouillé", badge.NomIcone);
        });
        Assert.Equal("Premier exo", vm.Badges[0].Libelle);
        Assert.Equal($"Badge {CatalogueBadges.Tous[0].Nom}, verrouillé", vm.Badges[0].NomAccessible);
    }

    [Fact]
    public void ChoisirUneFormeAfficheSesChampsLaMarqueEtLaMascotte()
    {
        FenetrePrincipaleViewModel vm = Creer();
        ChoixFormeViewModel cercle = vm.Formes.Single(forme => forme.Type == TypeForme.Cercle);

        Assert.Equal("⚪ Cercle", cercle.Contenu);
        Assert.Equal("Cercle", cercle.NomAccessible);

        cercle.ChoisirCommande.Execute(null);

        Assert.True(vm.EstCercle);
        Assert.False(vm.EstCarre);
        Assert.True(cercle.EstChoisie);
        Assert.Equal("Cercle, forme choisie", cercle.NomAccessible);
        Assert.Same(cercle, Assert.Single(vm.Formes, forme => forme.EstChoisie));
        Assert.Equal(CatalogueFormes.Infos(TypeForme.Cercle).Conseil, vm.MascotteTexte);
        Assert.Equal("Entre tes dimensions ou clique sur Générer.", vm.ResultatTexte);
    }

    [Fact]
    public void ChoisirDeNouveauLaMemeFormeNeChangeRien()
    {
        FenetrePrincipaleViewModel vm = Creer();
        vm.Formes[0].ChoisirCommande.Execute(null);
        vm.Cote = "7";
        int annonces = 0;
        vm.ResultatAffiche += (_, _) => annonces++;

        vm.Formes[0].ChoisirCommande.Execute(null);

        Assert.Equal("7", vm.Cote);
        Assert.Equal(0, annonces);
    }

    [Fact]
    public void ChangerDeFormeEffaceLExerciceEtLesSaisies()
    {
        FenetrePrincipaleViewModel vm = Creer();
        vm.Formes[0].ChoisirCommande.Execute(null);
        vm.GenererCommande.Execute(null);
        vm.Perimetre = "12";

        vm.Formes[1].ChoisirCommande.Execute(null);

        Assert.Null(vm.FormeDessinee);
        Assert.Equal(string.Empty, vm.Cote);
        Assert.Equal(string.Empty, vm.Perimetre);
        Assert.Equal(string.Empty, vm.DimensionsTexte);
        Assert.True(vm.EstRectangle);
    }

    [Fact]
    public void GenererSansFormeDemandeDEnChoisirUne()
    {
        FenetrePrincipaleViewModel vm = Creer();

        vm.GenererCommande.Execute(null);

        Assert.Equal("Choisis d'abord une forme.", vm.ResultatTexte);
        Assert.Equal(PaletteResultat.Erreur.Fond, vm.ResultatFond);
        Assert.Equal(PaletteResultat.Erreur.Bordure, vm.ResultatBordure);
        Assert.Null(vm.FormeDessinee);
    }

    [Fact]
    public void GenererRemplitLesChampsLeDessinEtVideLesReponses()
    {
        FenetrePrincipaleViewModel vm = Creer();
        vm.Formes[1].ChoisirCommande.Execute(null);
        vm.Perimetre = "99";
        vm.Surface = "99";

        vm.GenererCommande.Execute(null);

        var rectangle = Assert.IsType<FormeRectangle>(vm.FormeDessinee);
        Assert.Equal(MessagesJeu.Nombre(rectangle.UneValeur), vm.Longueur);
        Assert.Equal(MessagesJeu.Nombre(rectangle.Largeur), vm.Largeur);
        Assert.Equal(string.Empty, vm.Perimetre);
        Assert.Equal(string.Empty, vm.Surface);
        Assert.StartsWith("Rectangle : longueur ", vm.DimensionsTexte, StringComparison.Ordinal);
        Assert.Equal("À toi de jouer ! Calcule le périmètre et la surface.", vm.ResultatTexte);
        Assert.Equal(PaletteResultat.Succes.Fond, vm.ResultatFond);
    }

    [Fact]
    public void ValiderAvecUnChampVideRefuseEtRemetLeCurseurDansLeChamp()
    {
        FenetrePrincipaleViewModel vm = Creer();
        vm.Formes[0].ChoisirCommande.Execute(null);
        var champs = new List<ChampSaisie>();
        vm.FocusDemande += (_, champ) => champs.Add(champ);

        vm.ValiderCommande.Execute(null);

        Assert.Equal(ChampSaisie.Cote, Assert.Single(champs));
        Assert.StartsWith("Entre un nombre positif pour le côté", vm.ResultatTexte, StringComparison.Ordinal);
        Assert.Equal(PaletteResultat.Erreur.Fond, vm.ResultatFond);
    }

    [Fact]
    public void ValiderSansReponseRemetLeCurseurDansLePerimetre()
    {
        FenetrePrincipaleViewModel vm = Creer();
        vm.Formes[0].ChoisirCommande.Execute(null);
        vm.Cote = "3";
        ChampSaisie? champ = null;
        vm.FocusDemande += (_, c) => champ = c;

        vm.ValiderCommande.Execute(null);

        Assert.Equal(ChampSaisie.Perimetre, champ);
        Assert.Equal("Entre uniquement un nombre positif pour le périmètre.", vm.ResultatTexte);
    }

    [Fact]
    public void ValiderSansFormeDemandeDEnChoisirUne()
    {
        FenetrePrincipaleViewModel vm = Creer();

        vm.ValiderCommande.Execute(null);

        Assert.Equal("Choisis d'abord une forme.", vm.ResultatTexte);
    }

    [Fact]
    public void UneBonneReponseDonneDesPointsSauvegardeEtNeSeCompteQuUneFois()
    {
        FenetrePrincipaleViewModel vm = Creer();
        vm.Formes[0].ChoisirCommande.Execute(null);
        vm.GenererCommande.Execute(null);
        RepondreCorrectement(vm);

        vm.ValiderCommande.Execute(null);

        Assert.True(vm.Session.Progression.Score > 0);
        Assert.NotEqual("⭐ Score : 0", vm.ScoreTexte);
        string[] fondsPossibles = [PaletteResultat.Succes.Fond, PaletteResultat.Badge.Fond];
        Assert.Contains(vm.ResultatFond, fondsPossibles);
        Assert.Contains(vm.Badges, badge => badge.EstDebloque);
        Assert.Equal(vm.Session.Progression.Score, new DepotProgression(Fichier).Charger().Progression.Score);

        int score = vm.Session.Progression.Score;
        vm.ValiderCommande.Execute(null);

        Assert.Contains("déjà été compté", vm.ResultatTexte, StringComparison.Ordinal);
        Assert.Equal(score, vm.Session.Progression.Score);
    }

    [Fact]
    public void UneMauvaiseReponseMontreLesValeursAttenduesEtLaFormule()
    {
        FenetrePrincipaleViewModel vm = Creer();
        vm.Formes[0].ChoisirCommande.Execute(null);
        vm.GenererCommande.Execute(null);
        vm.Perimetre = "0.5";
        vm.Surface = "0.5";

        vm.ValiderCommande.Execute(null);

        var carre = Assert.IsType<FormeCarre>(vm.Session.ExerciceEnCours);
        Assert.Contains($"Périmètre attendu : {MessagesJeu.Nombre(carre.Perimetre())}", vm.ResultatTexte, StringComparison.Ordinal);
        Assert.Contains($"Surface attendue : {MessagesJeu.Nombre(carre.Surface())}", vm.ResultatTexte, StringComparison.Ordinal);
        Assert.Contains(CatalogueFormes.Infos(TypeForme.Carre).FormuleCourte, vm.ResultatTexte, StringComparison.Ordinal);
        Assert.Equal(PaletteResultat.Echec.Fond, vm.ResultatFond);
    }

    [Fact]
    public void LeDefiRapideChoisitUneFormeEtAnnonceLeBonus()
    {
        FenetrePrincipaleViewModel vm = Creer();

        vm.DefiRapideCommande.Execute(null);

        Assert.NotNull(vm.FormeDessinee);
        Assert.Single(vm.Formes, forme => forme.EstChoisie);
        Assert.Equal(
            $"Défi rapide lancé ! Si tout est juste, tu gagnes {Progression.BonusDefiRapide} points bonus.",
            vm.ResultatTexte);
        Assert.False(vm.EstEnAventure);
    }

    [Fact]
    public void LeModeAventureLanceLeMondeChoisiEtPasseLeBoutonEnSuivant()
    {
        services.MondeAChoisir = 1;
        FenetrePrincipaleViewModel vm = Creer();

        vm.ModeAventureCommande.Execute(null);

        Assert.True(vm.EstEnAventure);
        Assert.Equal("Suivant", vm.TexteGenerer);
        Assert.NotNull(vm.FormeDessinee);
        Assert.Equal(MessagesJeu.ConsigneExerciceMonde(1, 0), vm.ResultatTexte);
        Assert.Equal(MessagesJeu.ObjectifMonde(1, 0), vm.MascotteTexte);
    }

    [Fact]
    public void FermerLaCarteSansChoisirNeChangeRien()
    {
        services.MondeAChoisir = null;
        FenetrePrincipaleViewModel vm = Creer();

        vm.ModeAventureCommande.Execute(null);

        Assert.False(vm.EstEnAventure);
        Assert.Null(vm.FormeDessinee);
        Assert.Equal(1, services.CartesOuvertes);
    }

    [Fact]
    public void UnMondeVerrouilleExpliqueCommentLOuvrir()
    {
        services.MondeAChoisir = 2;
        FenetrePrincipaleViewModel vm = Creer();

        vm.ModeAventureCommande.Execute(null);

        Assert.Equal(
            $"Ce monde est encore verrouillé. Gagne {Aventure.ReussitesParMonde} étoiles dans le monde précédent.",
            vm.ResultatTexte);
        Assert.False(vm.EstEnAventure);
    }

    [Fact]
    public void LaFormuleSansFormeDemandeDEnChoisirUne()
    {
        FenetrePrincipaleViewModel vm = Creer();

        vm.FormuleCommande.Execute(null);

        Assert.Equal("Choisis d'abord une forme pour voir la formule.", vm.ResultatTexte);
        Assert.Equal(PaletteResultat.Erreur.Fond, vm.ResultatFond);
    }

    [Fact]
    public void LaFormuleDonneUnIndiceEtLeSignaleALaSeance()
    {
        FenetrePrincipaleViewModel vm = Creer();
        vm.Formes[0].ChoisirCommande.Execute(null);

        vm.FormuleCommande.Execute(null);

        string formule = CatalogueFormes.Infos(TypeForme.Carre).FormuleAide;
        Assert.True(vm.Session.FormuleUtilisee);
        Assert.Equal($"💡 Indice utilisé ! Tu gagnes 50 % d'XP en moins pour cet exercice.\n{formule}", vm.ResultatTexte);
        Assert.Equal($"Géo le robot te donne un indice !\n{formule}\nAvec l'indice, tu gagnes moitié moins d'XP.", vm.MascotteTexte);
        Assert.Equal(PaletteResultat.Indice.Fond, vm.ResultatFond);
    }

    [Fact]
    public void ReinitialiserAbandonneLExerciceSansToucherALaProgression()
    {
        FenetrePrincipaleViewModel vm = Creer();
        vm.Formes[0].ChoisirCommande.Execute(null);
        vm.GenererCommande.Execute(null);
        RepondreCorrectement(vm);
        vm.ValiderCommande.Execute(null);
        int score = vm.Session.Progression.Score;

        vm.ReinitialiserCommande.Execute(null);

        Assert.Null(vm.FormeDessinee);
        Assert.All(vm.Formes, forme => Assert.False(forme.EstChoisie));
        Assert.Equal("Choisis une forme, puis génère un exercice ou entre tes dimensions.", vm.ResultatTexte);
        Assert.Equal(score, vm.Session.Progression.Score);
    }

    [Fact]
    public void RemettreLaProgressionAZeroDemandeConfirmation()
    {
        FenetrePrincipaleViewModel vm = Creer();
        vm.Formes[0].ChoisirCommande.Execute(null);
        vm.GenererCommande.Execute(null);
        RepondreCorrectement(vm);
        vm.ValiderCommande.Execute(null);

        services.Reponse = false;
        vm.ReinitialiserProgressionCommande.Execute(null);

        Assert.NotEqual("⭐ Score : 0", vm.ScoreTexte);
        Assert.Equal("Veux-tu vraiment remettre la progression à zéro ?", services.DerniereQuestion);

        services.Reponse = true;
        vm.ReinitialiserProgressionCommande.Execute(null);

        Assert.Equal("⭐ Score : 0", vm.ScoreTexte);
        Assert.Equal(0, new DepotProgression(Fichier).Charger().Progression.Score);
        Assert.StartsWith("La progression est remise à zéro. Nouveau départ !", vm.ResultatTexte, StringComparison.Ordinal);
        Assert.Null(vm.FormeDessinee);
        Assert.All(vm.Badges, badge => Assert.False(badge.EstDebloque));
    }

    [Fact]
    public void QuitterNeFermeQueSiLEnfantConfirme()
    {
        FenetrePrincipaleViewModel vm = Creer();

        services.Reponse = false;
        vm.QuitterCommande.Execute(null);
        Assert.Equal(0, services.Fermetures);

        services.Reponse = true;
        vm.QuitterCommande.Execute(null);
        Assert.Equal(1, services.Fermetures);
        Assert.Equal("Veux-tu vraiment quitter ?", services.DerniereQuestion);
    }

    [Fact]
    public void LeMiniJeuSecretDonnePetitFilouUneSeuleFois()
    {
        FenetrePrincipaleViewModel vm = Creer();

        vm.MiniJeuSecretCommande.Execute(null);

        Assert.Equal(1, services.MiniJeuxOuverts);
        Assert.Equal("Géo le robot a vu ton clin d'œil secret ! Badge Petit filou débloqué.", vm.MascotteTexte);
        Assert.Contains("Badge secret débloqué : Petit filou !", vm.ResultatTexte, StringComparison.Ordinal);
        Assert.Equal(PaletteResultat.Badge.Fond, vm.ResultatFond);
        Assert.Equal("🧠 Niveau : 2", vm.NiveauTexte);
        Assert.Contains(vm.Badges, badge => badge.EstDebloque && badge.Libelle == CatalogueBadges.PetitFilou);

        vm.MiniJeuSecretCommande.Execute(null);

        Assert.Equal(2, services.MiniJeuxOuverts);
        Assert.Equal("Tu as retrouvé le mini-jeu secret ! Le badge Petit filou est déjà débloqué.", vm.ResultatTexte);
        Assert.Equal("🧠 Niveau : 2", vm.NiveauTexte);
    }

    [Fact]
    public void UneSauvegardeAbimeeEstSignaleeAuDemarrage()
    {
        Directory.CreateDirectory(dossier);
        File.WriteAllText(Fichier, "{ ce n'est pas du JSON");

        FenetrePrincipaleViewModel vm = Creer();

        Assert.StartsWith("Ta sauvegarde", vm.ResultatTexte, StringComparison.Ordinal);
        Assert.Equal(PaletteResultat.Partiel.Fond, vm.ResultatFond);
    }

    [Fact]
    public void LesChangementsSontNotifiesALaFenetre()
    {
        FenetrePrincipaleViewModel vm = Creer();
        var noms = new List<string?>();
        vm.PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        int annonces = 0;
        vm.ResultatAffiche += (_, _) => annonces++;

        vm.Formes[0].ChoisirCommande.Execute(null);
        vm.GenererCommande.Execute(null);

        Assert.Contains(nameof(FenetrePrincipaleViewModel.EstCarre), noms);
        Assert.Contains(nameof(FenetrePrincipaleViewModel.Cote), noms);
        Assert.Contains(nameof(FenetrePrincipaleViewModel.FormeDessinee), noms);
        Assert.Contains(nameof(FenetrePrincipaleViewModel.ResultatTexte), noms);
        Assert.Contains(nameof(FenetrePrincipaleViewModel.MascotteTexte), noms);
        Assert.Equal(2, annonces);
    }

    [Fact]
    public void UnMemeMessageEstAnnonceChaqueFois()
    {
        FenetrePrincipaleViewModel vm = Creer();
        int annonces = 0;
        vm.ResultatAffiche += (_, _) => annonces++;

        vm.GenererCommande.Execute(null);
        vm.GenererCommande.Execute(null);

        Assert.Equal(2, annonces);
    }

    [Fact]
    public void LesServicesEtLeDepotSontObligatoires()
    {
        var depot = new DepotProgression(Fichier);

        Assert.Throws<ArgumentNullException>(() => new FenetrePrincipaleViewModel(null!, services));
        Assert.Throws<ArgumentNullException>(() => new FenetrePrincipaleViewModel(depot, null!));
    }

    private FenetrePrincipaleViewModel Creer() =>
        new(new DepotProgression(Fichier), services, new Random(42));

    private static void RepondreCorrectement(FenetrePrincipaleViewModel vm)
    {
        FormeGeometrique exercice = vm.Session.ExerciceEnCours ?? throw new InvalidOperationException("Aucun exercice généré.");
        vm.Perimetre = exercice.Perimetre().ToString(CultureInfo.InvariantCulture);
        vm.Surface = exercice.Surface().ToString(CultureInfo.InvariantCulture);
    }

    private sealed class ServicesFactices : IServicesFenetrePrincipale
    {
        public bool Reponse { get; set; }

        public int? MondeAChoisir { get; set; }

        public string? DerniereQuestion { get; private set; }

        public int CartesOuvertes { get; private set; }

        public int MiniJeuxOuverts { get; private set; }

        public int Fermetures { get; private set; }

        public bool Confirmer(string message, string titre)
        {
            DerniereQuestion = message;
            return Reponse;
        }

        public int? ChoisirMondeAventure(Progression progression)
        {
            CartesOuvertes++;
            return MondeAChoisir;
        }

        public void OuvrirMiniJeu() => MiniJeuxOuverts++;

        public void Fermer() => Fermetures++;
    }
}
