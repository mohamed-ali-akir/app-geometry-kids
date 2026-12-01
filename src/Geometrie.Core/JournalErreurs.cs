using System.Globalization;

namespace Geometrie.Core;

/// <summary>
/// Journal des erreurs imprévues, pour comprendre un problème après coup. Sa taille est bornée : quand il
/// dépasse <see cref="TailleMax"/>, il devient <c>erreurs.ancien.log</c> (l'ancien est remplacé) et un nouveau
/// journal commence. Une erreur qui se répète ne peut donc pas remplir le disque.
/// </summary>
public sealed class JournalErreurs
{
    /// <summary>Taille à partir de laquelle le journal est mis de côté : 256 Ko, des centaines d'erreurs.</summary>
    public const long TailleMax = 256 * 1024;

    /// <summary>
    /// Une erreur d'un autre fil (AppDomain.UnhandledException) peut arriver pendant que l'interface écrit la
    /// sienne : sans verrou, le second fil trouvait le fichier déjà ouvert et son erreur était perdue.
    /// </summary>
    private readonly Lock verrou = new();

    public JournalErreurs(string fichier)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fichier);
        Fichier = fichier;
    }

    public static string FichierParDefaut { get; } = Path.Combine(
        Path.GetDirectoryName(DepotProgression.FichierParDefaut)!,
        "erreurs.log");

    public string Fichier { get; }

    public string FichierAncien => Path.ChangeExtension(Fichier, ".ancien.log");

    /// <summary>Ajoute l'erreur au journal. Renvoie <c>false</c> si le disque a refusé, sans lever d'exception.</summary>
    public bool Ecrire(Exception? erreur, DateTime? quand = null)
    {
        if (erreur is null)
        {
            return false;
        }

        lock (verrou)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(Fichier))!);

                if (File.Exists(Fichier) && new FileInfo(Fichier).Length >= TailleMax)
                {
                    File.Move(Fichier, FichierAncien, overwrite: true);
                }

                string horodatage = (quand ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                File.AppendAllText(Fichier, $"[{horodatage}] {erreur}{Environment.NewLine}{Environment.NewLine}");
                return true;
            }
            catch (Exception erreurJournal) when (erreurJournal is IOException or UnauthorizedAccessException)
            {
                // Impossible d'écrire le journal : on n'empêche pas l'application de continuer pour autant.
                return false;
            }
        }
    }
}
