using System.Runtime.Versioning;
using Geometrie.Core;

namespace Geometrie.Core.Tests;

public sealed class DepotProgressionTests : IDisposable
{
    private readonly string dossier = Path.Combine(Path.GetTempPath(), "geometrie-tests-" + Guid.NewGuid().ToString("N"));

    private string Fichier => Path.Combine(dossier, "progression.json");

    public void Dispose()
    {
        if (Directory.Exists(dossier))
        {
            Directory.Delete(dossier, recursive: true);
        }
    }

    [Fact]
    public void SansSauvegardeOnCommenceUneNouvelleProgression()
    {
        ResultatChargement resultat = new DepotProgression(Fichier).Charger();

        Assert.Equal(EtatChargement.Nouvelle, resultat.Etat);
        Assert.Equal(0, resultat.Progression.Score);
    }

    [Fact]
    public void UneProgressionSauvegardeeEstRelueALIdentique()
    {
        var depot = new DepotProgression(Fichier);
        var progression = new Progression();
        progression.EnregistrerResultat(TypeForme.Triangle, true, true, defiRapide: false);
        progression.EnregistrerReussiteAventure(1);

        Assert.True(depot.Sauvegarder(progression));
        ResultatChargement resultat = new DepotProgression(Fichier).Charger();

        Assert.Equal(EtatChargement.Chargee, resultat.Etat);
        Assert.Equal(progression.Score, resultat.Progression.Score);
        Assert.Equal(progression.Badges, resultat.Progression.Badges);
        Assert.Equal(1, resultat.Progression.ReussitesParForme["Triangle"]);
        Assert.Equal(1, resultat.Progression.ReussitesNiveauAventure(1));
        Assert.Empty(Directory.GetFiles(dossier, "*.tmp"));
    }

    [Fact]
    public void UnFichierTemporaireOublieParUneCoupureEstNettoyeAuChargement()
    {
        // Une coupure de courant en pleine écriture laisse un « progression.json.<guid>.tmp ».
        var depot = new DepotProgression(Fichier);
        Assert.True(depot.Sauvegarder(new Progression { Score = 3 }));
        string oublie = $"{Fichier}.{Guid.NewGuid():N}.tmp";
        string recent = $"{Fichier}.{Guid.NewGuid():N}.tmp";
        string autre = Path.Combine(dossier, "notes.tmp");
        File.WriteAllText(oublie, "{");
        File.WriteAllText(recent, "{");
        File.WriteAllText(autre, "à garder");
        File.SetLastWriteTimeUtc(oublie, DateTime.UtcNow - DepotProgression.AgeTemporaireOublie - TimeSpan.FromMinutes(1));
        File.SetLastWriteTimeUtc(autre, DateTime.UtcNow.AddDays(-2));

        ResultatChargement resultat = new DepotProgression(Fichier).Charger();

        Assert.Equal(3, resultat.Progression.Score);
        Assert.False(File.Exists(oublie));
        // Un fichier récent peut être celui qu'une autre fenêtre écrit encore ; un fichier d'un autre nom n'est pas à nous.
        Assert.True(File.Exists(recent));
        Assert.True(File.Exists(autre));
    }

    [Fact]
    public void UnFichierTemporaireOublieSansSauvegardeEstAussiNettoye()
    {
        // La toute première écriture a été coupée : il n'y a pas encore de progression.json.
        Directory.CreateDirectory(dossier);
        string oublie = $"{Fichier}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(oublie, "{");
        File.SetLastWriteTimeUtc(oublie, DateTime.UtcNow.AddDays(-1));

        Assert.Equal(EtatChargement.Nouvelle, new DepotProgression(Fichier).Charger().Etat);
        Assert.False(File.Exists(oublie));
    }

    [Fact]
    public void UneSauvegardeEnCoursDansUneAutreFenetreNeBloquePasLaSienne()
    {
        // Deux fenêtres de l'application ouvertes en même temps : l'autre est en train d'écrire son fichier
        // temporaire. Avec un nom fixe, celle-ci ne pouvait pas écrire le sien (ou écrasait celui de l'autre).
        Directory.CreateDirectory(dossier);

        using (new FileStream(Fichier + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
        {
            Assert.True(new DepotProgression(Fichier).Sauvegarder(new Progression { Score = 7 }));
        }

        Assert.Equal(7, new DepotProgression(Fichier).Charger().Progression.Score);
    }

    [Fact]
    public void UneAncienneSauvegardeSansVersionSeChargeEncore()
    {
        Directory.CreateDirectory(dossier);
        File.WriteAllText(Fichier, """
            {
              "Score": 40,
              "Niveau": 2,
              "XP": 20,
              "ExercicesValides": 5,
              "ReussitesParfaites": 3,
              "Badges": ["Premier exercice", "3 bonnes rÃ©ponses"],
              "ReussitesParForme": { "CarrÃ©": 3 }
            }
            """);

        ResultatChargement resultat = new DepotProgression(Fichier).Charger();

        Assert.Equal(EtatChargement.Chargee, resultat.Etat);
        Assert.Equal(40, resultat.Progression.Score);
        Assert.Equal([CatalogueBadges.PremierExercice, CatalogueBadges.TroisBonnesReponses], resultat.Progression.Badges);
        Assert.Equal(3, resultat.Progression.ReussitesParForme["Carré"]);
        Assert.Empty(resultat.Progression.ReussitesAventure);
    }

    [Fact]
    public void UnFichierSansChampVersionSeLitEnVersion1()
    {
        // Avant Normaliser : une future migration doit pouvoir reconnaître une sauvegarde d'avant le champ Version.
        Progression? lue = System.Text.Json.JsonSerializer.Deserialize<Progression>("""{ "Score": 40 }""");

        Assert.NotNull(lue);
        Assert.Equal(1, lue.Version);
    }

    [Fact]
    public void UneProgressionNeuveEstEcriteAuFormatActuel()
    {
        Assert.True(new DepotProgression(Fichier).Sauvegarder(new Progression()));

        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Fichier));
        Assert.Equal(Progression.VersionActuelle, json.RootElement.GetProperty("Version").GetInt32());
    }

    [Theory]
    [InlineData("{ ceci n'est pas du JSON")]
    [InlineData("null")]
    [InlineData("{ \"Score\": \"beaucoup\" }")]
    [InlineData("")]
    public void UneSauvegardeAbimeeEstMiseDeCoteAuLieuDEtreEcrasee(string contenu)
    {
        Directory.CreateDirectory(dossier);
        File.WriteAllText(Fichier, contenu);

        ResultatChargement resultat = new DepotProgression(Fichier).Charger();

        Assert.Equal(EtatChargement.Recuperee, resultat.Etat);
        Assert.NotNull(resultat.CopieDeSecours);
        Assert.Equal(contenu, File.ReadAllText(resultat.CopieDeSecours));
        Assert.Equal(0, resultat.Progression.Score);
    }

    [Fact]
    public void UneSauvegardeAbimeeNEstMiseDeCoteQuUneFois()
    {
        Directory.CreateDirectory(dossier);
        File.WriteAllText(Fichier, "{ abîmée");

        ResultatChargement premiere = new DepotProgression(Fichier).Charger();
        ResultatChargement deuxieme = new DepotProgression(Fichier).Charger();

        // Le fichier abîmé a été renommé : l'ouverture suivante repart de zéro sans refaire de copie.
        Assert.Equal(EtatChargement.Recuperee, premiere.Etat);
        Assert.Equal(EtatChargement.Nouvelle, deuxieme.Etat);
        Assert.False(File.Exists(Fichier));
        Assert.Single(Directory.GetFiles(dossier, "*.abimee-*.json"));
    }

    [Fact]
    public void UneSauvegardeTropGrandeEstMiseDeCoteSansEtreLue()
    {
        Directory.CreateDirectory(dossier);
        string contenu = "{ \"Score\": 1, \"Badges\": [" + string.Join(',', Enumerable.Repeat("\"Premier exercice\"", 100_000)) + "] }";
        File.WriteAllText(Fichier, contenu);
        Assert.True(new FileInfo(Fichier).Length > DepotProgression.TailleMax);

        ResultatChargement resultat = new DepotProgression(Fichier).Charger();

        Assert.Equal(EtatChargement.Recuperee, resultat.Etat);
        Assert.NotNull(resultat.CopieDeSecours);
        Assert.Equal(0, resultat.Progression.Score);
    }

    [Fact]
    public void DesListesNullesDansLaSauvegardeNeFontPasPlanter()
    {
        Directory.CreateDirectory(dossier);
        File.WriteAllText(Fichier, """{ "Badges": null, "ReussitesParForme": null, "ReussitesAventure": null }""");

        Progression progression = new DepotProgression(Fichier).Charger().Progression;

        Assert.Empty(progression.Badges);
        progression.EnregistrerResultat(TypeForme.Carre, true, true, defiRapide: false);
        Assert.False(progression.NiveauAventureDebloque(2));
    }

    [Fact]
    public void UneSauvegardeIllisibleNEstJamaisEcrasee()
    {
        Directory.CreateDirectory(dossier);
        File.WriteAllText(Fichier, "{}");

        using (InterdireLaLecture(Fichier))
        {
            var depot = new DepotProgression(Fichier);
            ResultatChargement resultat = depot.Charger();

            Assert.Equal(EtatChargement.Illisible, resultat.Etat);
            Assert.False(depot.Sauvegarder(new Progression { Score = 1 }));
        }

        Assert.Equal("{}", File.ReadAllText(Fichier));
    }

    /// <summary>
    /// Rend le fichier impossible à lire, à copier et à renommer. Sous Windows, un autre programme le garde
    /// ouvert en exclusivité ; sous Linux, un tel verrou n'empêche rien : on retire les droits du fichier et
    /// le droit d'écrire dans son dossier.
    /// </summary>
    private static IDisposable InterdireLaLecture(string fichier)
    {
        if (OperatingSystem.IsWindows())
        {
            return new FileStream(fichier, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }

        string dossierDuFichier = Path.GetDirectoryName(Path.GetFullPath(fichier))!;
        var droits = new RendreLesDroits(fichier, File.GetUnixFileMode(fichier), dossierDuFichier, File.GetUnixFileMode(dossierDuFichier));
        File.SetUnixFileMode(fichier, UnixFileMode.None);
        File.SetUnixFileMode(dossierDuFichier, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        return droits;
    }

    [UnsupportedOSPlatform("windows")]
    private sealed class RendreLesDroits(string fichier, UnixFileMode droitsFichier, string dossierParent, UnixFileMode droitsDossier) : IDisposable
    {
        public void Dispose()
        {
            File.SetUnixFileMode(dossierParent, droitsDossier);
            File.SetUnixFileMode(fichier, droitsFichier);
        }
    }

    [Fact]
    public void UnDisqueQuiRefuseLEcritureNeFaitPasPlanter()
    {
        // Le chemin de la sauvegarde est occupé par un dossier : l'écriture échoue.
        Directory.CreateDirectory(Fichier);

        Assert.False(new DepotProgression(Fichier).Sauvegarder(new Progression()));
    }
}
