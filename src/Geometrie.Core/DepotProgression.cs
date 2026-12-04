using System.Globalization;
using System.Text.Json;

namespace Geometrie.Core;

public enum EtatChargement
{
    /// <summary>Aucune sauvegarde : première utilisation.</summary>
    Nouvelle,

    /// <summary>La sauvegarde a été relue normalement.</summary>
    Chargee,

    /// <summary>La sauvegarde était abîmée : une copie a été mise de côté et l'enfant repart de zéro.</summary>
    Recuperee,

    /// <summary>La sauvegarde n'a pas pu être lue ni copiée : on ne l'écrasera pas pendant cette session.</summary>
    Illisible
}

public sealed record ResultatChargement(Progression Progression, EtatChargement Etat, string? CopieDeSecours);

/// <summary>
/// Lit et écrit la progression sur le disque, sans jamais perdre une sauvegarde : l'écriture passe par un
/// fichier temporaire (une coupure de courant ne laisse pas un fichier à moitié écrit) et un fichier abîmé
/// est mis de côté au lieu d'être écrasé.
/// </summary>
public sealed class DepotProgression
{
    /// <summary>
    /// Taille maximale d'une sauvegarde. Une vraie progression pèse moins de 2 Ko : au-delà de 1 Mo, le fichier
    /// n'a pas été écrit par l'application et il est traité comme abîmé (mis de côté, jamais lu en mémoire).
    /// </summary>
    public const long TailleMax = 1024 * 1024;

    /// <summary>
    /// Âge à partir duquel un fichier temporaire est considéré comme oublié par une écriture coupée. Une écriture
    /// dure quelques millisecondes : en dessous, il peut appartenir à une autre fenêtre en train d'enregistrer.
    /// </summary>
    public static readonly TimeSpan AgeTemporaireOublie = TimeSpan.FromHours(1);

    private static readonly JsonSerializerOptions OptionsJson = new() { WriteIndented = true };

    private bool ecritureInterdite;

    public DepotProgression(string fichier)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fichier);
        Fichier = fichier;
    }

    public static string FichierParDefaut { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Geometrie",
        "progression.json");

    public string Fichier { get; }

    public ResultatChargement Charger()
    {
        NettoyerTemporairesOublies();

        if (!File.Exists(Fichier))
        {
            return new ResultatChargement(new Progression(), EtatChargement.Nouvelle, null);
        }

        try
        {
            if (new FileInfo(Fichier).Length > TailleMax)
            {
                throw new JsonException("La sauvegarde est trop grande pour avoir été écrite par l'application.");
            }

            string json = File.ReadAllText(Fichier);
            Progression progression = JsonSerializer.Deserialize<Progression>(json)
                ?? throw new JsonException("La sauvegarde est vide.");
            progression.Normaliser();
            return new ResultatChargement(progression, EtatChargement.Chargee, null);
        }
        catch (Exception erreur) when (erreur is JsonException or IOException or UnauthorizedAccessException)
        {
            string? copie = MettreDeCote();

            if (copie is null)
            {
                ecritureInterdite = true;
                return new ResultatChargement(new Progression(), EtatChargement.Illisible, null);
            }

            return new ResultatChargement(new Progression(), EtatChargement.Recuperee, copie);
        }
    }

    /// <summary>Enregistre la progression. Renvoie <c>false</c> si le disque a refusé l'écriture.</summary>
    public bool Sauvegarder(Progression progression)
    {
        ArgumentNullException.ThrowIfNull(progression);

        if (ecritureInterdite)
        {
            return false;
        }

        // Un nom unique par écriture : avec un nom fixe, deux fenêtres de l'application ouvertes en même temps
        // écrivaient le même fichier temporaire, et l'une pouvait renommer celui que l'autre écrivait encore.
        string temporaire = $"{Fichier}.{Guid.NewGuid():N}.tmp";

        // Le fichier est écrit au format actuel, même pour une progression neuve qui n'est jamais passée par Normaliser.
        progression.Version = Progression.VersionActuelle;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(Fichier))!);

            using (var flux = new FileStream(temporaire, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(flux, progression, OptionsJson);
                flux.Flush(flushToDisk: true);
            }

            File.Move(temporaire, Fichier, overwrite: true);
            return true;
        }
        catch (Exception erreur) when (erreur is IOException or UnauthorizedAccessException)
        {
            TryDelete(temporaire);
            return false;
        }
    }

    /// <summary>
    /// Renomme le fichier abîmé au lieu de le copier : une copie laissait l'original en place, et chaque
    /// ouverture suivante en refaisait une nouvelle tant que l'enfant n'avait rien enregistré.
    /// </summary>
    private string? MettreDeCote()
    {
        string horodatage = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        string copie = Path.ChangeExtension(Fichier, $".abimee-{horodatage}.json");

        try
        {
            File.Move(Fichier, copie, overwrite: true);
            return copie;
        }
        catch (Exception erreur) when (erreur is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Supprime les fichiers temporaires qu'une écriture coupée (coupure de courant, arrêt forcé) a laissés à côté
    /// de la sauvegarde : sans ce ménage, ils s'accumulaient à chaque coupure. Seuls les noms écrits par
    /// <see cref="Sauvegarder"/> et plus vieux que <see cref="AgeTemporaireOublie"/> sont retirés.
    /// </summary>
    private void NettoyerTemporairesOublies()
    {
        string dossier = Path.GetDirectoryName(Path.GetFullPath(Fichier))!;
        string prefixe = Path.GetFileName(Fichier) + ".";
        const string Extension = ".tmp";
        DateTime limite = DateTime.UtcNow - AgeTemporaireOublie;

        try
        {
            if (!Directory.Exists(dossier))
            {
                return;
            }

            foreach (string chemin in Directory.EnumerateFiles(dossier, prefixe + "*" + Extension))
            {
                // Sous Windows, le motif « *.tmp » accepte aussi « .tmpx » : on revérifie le nom exact.
                string nom = Path.GetFileName(chemin);
                bool nomDeSauvegarde = nom.StartsWith(prefixe, StringComparison.Ordinal)
                    && nom.EndsWith(Extension, StringComparison.Ordinal)
                    && Guid.TryParseExact(nom[prefixe.Length..^Extension.Length], "N", out _);

                if (nomDeSauvegarde && File.GetLastWriteTimeUtc(chemin) < limite)
                {
                    TryDelete(chemin);
                }
            }
        }
        catch (Exception erreur) when (erreur is IOException or UnauthorizedAccessException)
        {
            // Le ménage est un plus : un dossier illisible ne doit pas empêcher de charger la progression.
        }
    }

    private static void TryDelete(string fichier)
    {
        try
        {
            File.Delete(fichier);
        }
        catch (Exception erreur) when (erreur is IOException or UnauthorizedAccessException)
        {
            // Un fichier temporaire oublié ne gêne pas : il n'est jamais relu.
        }
    }
}
