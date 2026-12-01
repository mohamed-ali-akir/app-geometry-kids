using Geometrie.Core;

namespace Geometrie.Core.Tests;

public sealed class JournalErreursTests : IDisposable
{
    private readonly string dossier = Path.Combine(Path.GetTempPath(), "geometrie-journal-" + Guid.NewGuid().ToString("N"));

    private string Fichier => Path.Combine(dossier, "erreurs.log");

    public void Dispose()
    {
        if (Directory.Exists(dossier))
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void UneErreurEstNoteeAvecSonHeure()
    {
        var journal = new JournalErreurs(Fichier);

        Assert.True(journal.Ecrire(new InvalidOperationException("boum"), new DateTime(2026, 11, 29, 10, 30, 0)));

        string contenu = File.ReadAllText(Fichier);
        Assert.Contains("[2026-11-29 10:30:00]", contenu, StringComparison.Ordinal);
        Assert.Contains("boum", contenu, StringComparison.Ordinal);
    }

    [Fact]
    public void LeJournalNeGrossitPasSansFin()
    {
        var journal = new JournalErreurs(Fichier);
        var erreur = new InvalidOperationException(new string('x', 10_000));

        for (int i = 0; i < 100; i++)
        {
            journal.Ecrire(erreur);
        }

        // 100 erreurs de 10 Ko font 1 Mo : le journal et sa copie restent chacun sous la limite (plus une erreur).
        Assert.True(new FileInfo(Fichier).Length < JournalErreurs.TailleMax + 20_000);
        Assert.True(File.Exists(journal.FichierAncien));
        Assert.True(new FileInfo(journal.FichierAncien).Length < JournalErreurs.TailleMax + 20_000);
    }

    [Fact]
    public void DesErreursDePlusieursFilsSontToutesNotees()
    {
        var journal = new JournalErreurs(Fichier);
        const int nombre = 200;
        int ecrites = 0;

        Parallel.For(0, nombre, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
        {
            if (journal.Ecrire(new InvalidOperationException($"erreur-{i}-fin")))
            {
                Interlocked.Increment(ref ecrites);
            }
        });

        Assert.Equal(nombre, ecrites);
        string contenu = File.ReadAllText(Fichier);
        Assert.All(Enumerable.Range(0, nombre), i => Assert.Contains($"erreur-{i}-fin", contenu, StringComparison.Ordinal));
    }

    [Fact]
    public void UnDisqueQuiRefuseNeFaitPasPlanter()
    {
        // Le chemin du journal est occupé par un dossier : l'écriture échoue.
        Directory.CreateDirectory(Fichier);

        Assert.False(new JournalErreurs(Fichier).Ecrire(new InvalidOperationException()));
    }

    [Fact]
    public void SansErreurRienNEstEcrit()
    {
        Assert.False(new JournalErreurs(Fichier).Ecrire(null));
        Assert.False(File.Exists(Fichier));
    }
}
