using Geometrie.Core;

namespace Geometrie.Core.Tests;

public sealed class FiltreErreursTests
{
    [Fact]
    public void UneErreurRepeteePendantQuUnMessageEstOuvertNOuvreRienDeNouveau()
    {
        var filtre = new FiltreErreurs(3);

        Assert.Equal(ReactionErreur.Prevenir, filtre.Signaler());

        // Le message est encore ouvert : le minuteur du Snake continue de tomber en erreur.
        for (int i = 0; i < 50; i++)
        {
            Assert.Equal(ReactionErreur.Silence, filtre.Signaler());
        }
    }

    [Fact]
    public void LesErreursSilencieusesNeComptentPasPourLaFermeture()
    {
        var filtre = new FiltreErreurs(3);

        Assert.Equal(ReactionErreur.Prevenir, filtre.Signaler());
        filtre.Signaler();
        filtre.Signaler();
        filtre.MessageFerme();

        // Seules la 1re et la 2e erreurs affichées ont compté : la suivante prévient encore.
        Assert.Equal(ReactionErreur.Prevenir, filtre.Signaler());
    }

    [Fact]
    public void ApresLeSeuilLApplicationSeFermeUneSeuleFois()
    {
        var filtre = new FiltreErreurs(3);

        foreach (ReactionErreur attendue in new[] { ReactionErreur.Prevenir, ReactionErreur.Prevenir, ReactionErreur.Fermer })
        {
            Assert.Equal(attendue, filtre.Signaler());
            filtre.MessageFerme();
        }

        Assert.Equal(ReactionErreur.Silence, filtre.Signaler());
    }
}
