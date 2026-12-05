using Geometrie.Core;

namespace Geometrie.Core.Tests;

public sealed class ModeAventureViewModelTests
{
    [Fact]
    public void AuDepartSeulLePremierMondeEstOuvert()
    {
        var carte = new ModeAventureViewModel(new Progression());

        Assert.Equal(Aventure.NombreMondes, carte.Mondes.Count);
        Assert.True(carte.Mondes[0].EstDebloque);
        Assert.All(carte.Mondes.Skip(1), monde => Assert.False(monde.EstDebloque));
    }

    [Fact]
    public void UnMondeOuvertAffichePretAJouerSesEtoilesEtSaProgression()
    {
        var progression = new Progression();
        progression.EnregistrerReussiteAventure(1);
        progression.EnregistrerReussiteAventure(1);

        MondeCarteViewModel monde = new ModeAventureViewModel(progression).Mondes[0];

        Assert.Equal("Jouer", monde.TexteBouton);
        Assert.Equal("★★☆", monde.Etoiles);
        Assert.Equal("Progression : 2 / 3 réussites", monde.Progression);
        Assert.Equal("Jouer : Village du Carré, 2 étoiles sur 3", monde.NomAccessible);
        Assert.Equal(Aventure.Monde(1).Icone, monde.Icone);
    }

    [Fact]
    public void UnMondeVerrouilleAfficheUnCadenasSansEtoilesEtAnnonceVerrouilleUneFois()
    {
        MondeCarteViewModel monde = new ModeAventureViewModel(new Progression()).Mondes[1];

        Assert.Equal("🔒", monde.Icone);
        Assert.Equal("☆☆☆", monde.Etoiles);
        Assert.Equal("Verrouillé", monde.TexteBouton);
        Assert.Equal("Débloque le monde précédent.", monde.Progression);
        Assert.Equal("Verrouillé : Forêt du Rectangle", monde.NomAccessible);
    }

    [Fact]
    public void ChoisirUnMondeOuvertMemoriseLeNiveauEtPrevientLaFenetre()
    {
        var carte = new ModeAventureViewModel(new Progression());
        int prevenus = 0;
        carte.MondeChoisi += (_, _) => prevenus++;

        Assert.Null(carte.NiveauChoisi);
        Assert.True(carte.Mondes[0].ChoisirCommande.CanExecute(null));

        carte.Mondes[0].ChoisirCommande.Execute(null);

        Assert.Equal(1, carte.NiveauChoisi);
        Assert.Equal(1, prevenus);
    }

    [Fact]
    public void UnMondeVerrouilleNePeutPasEtreChoisi()
    {
        var carte = new ModeAventureViewModel(new Progression());
        int prevenus = 0;
        carte.MondeChoisi += (_, _) => prevenus++;

        Assert.False(carte.Mondes[2].ChoisirCommande.CanExecute(null));
        carte.Mondes[2].ChoisirCommande.Execute(null);

        Assert.Null(carte.NiveauChoisi);
        Assert.Equal(0, prevenus);
    }

    [Fact]
    public void LeMondeSuivantSOuvreApresTroisReussites()
    {
        var progression = new Progression();
        for (int i = 0; i < Aventure.ReussitesParMonde; i++)
        {
            progression.EnregistrerReussiteAventure(1);
        }

        var carte = new ModeAventureViewModel(progression);

        Assert.True(carte.Mondes[1].EstDebloque);
        Assert.Equal("★★★", carte.Mondes[0].Etoiles);
    }
}
