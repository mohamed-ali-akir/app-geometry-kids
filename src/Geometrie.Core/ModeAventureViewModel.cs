using System.Windows.Input;

namespace Geometrie.Core;

/// <summary>Un monde du Mode Aventure tel que la carte l'affiche : tous les textes sont déjà prêts.</summary>
public sealed class MondeCarteViewModel
{
    internal MondeCarteViewModel(MondeAventure monde, int reussites, bool estDebloque, Action<int> choisir)
    {
        Niveau = monde.Niveau;
        Nom = monde.Nom;
        EstDebloque = estDebloque;
        Icone = estDebloque ? monde.Icone : "🔒";
        Etoiles = Aventure.Etoiles(estDebloque ? reussites : 0);
        Progression = estDebloque
            ? $"Progression : {reussites} / {Aventure.ReussitesParMonde} réussites"
            : "Débloque le monde précédent.";
        TexteBouton = estDebloque ? "Jouer" : "Verrouillé";

        // Sans nom propre à chaque monde, un lecteur d'écran annoncerait cinq boutons « Jouer » identiques.
        // « Verrouillé » une seule fois : le nom disait « Verrouillé : <monde>, verrouillé ».
        NomAccessible = estDebloque
            ? $"Jouer : {monde.Nom}, {reussites} étoile{(reussites > 1 ? "s" : string.Empty)} sur {Aventure.ReussitesParMonde}"
            : $"Verrouillé : {monde.Nom}";

        ChoisirCommande = new CommandeSimple(() => choisir(Niveau), estDebloque);
    }

    public int Niveau { get; }

    public string Nom { get; }

    public bool EstDebloque { get; }

    public string Icone { get; }

    public string Etoiles { get; }

    public string Progression { get; }

    public string TexteBouton { get; }

    public string NomAccessible { get; }

    /// <summary>Choisit ce monde. Inactive tant que le monde est verrouillé : le bouton lié est alors grisé.</summary>
    public ICommand ChoisirCommande { get; }
}

/// <summary>
/// Logique de la carte du Mode Aventure, sans rien de WPF : quels mondes, ouverts ou verrouillés, avec
/// quels textes, et lequel l'enfant a choisi. La fenêtre ne fait que l'afficher.
/// La carte est figée à l'ouverture (la fenêtre est modale, la progression ne bouge pas pendant qu'elle est
/// ouverte), donc aucune notification de changement n'est nécessaire.
/// </summary>
public sealed class ModeAventureViewModel
{
    public ModeAventureViewModel(Progression progression)
    {
        ArgumentNullException.ThrowIfNull(progression);

        Mondes = [.. Aventure.Mondes.Select(monde => new MondeCarteViewModel(
            monde,
            progression.ReussitesNiveauAventure(monde.Niveau),
            progression.NiveauAventureDebloque(monde.Niveau),
            Choisir))];
    }

    /// <summary>Levé quand l'enfant choisit un monde ouvert : la fenêtre se ferme alors.</summary>
    public event EventHandler? MondeChoisi;

    public IReadOnlyList<MondeCarteViewModel> Mondes { get; }

    /// <summary>Niveau du monde choisi, ou <c>null</c> si la carte a été fermée sans choisir.</summary>
    public int? NiveauChoisi { get; private set; }

    private void Choisir(int niveau)
    {
        NiveauChoisi = niveau;
        MondeChoisi?.Invoke(this, EventArgs.Empty);
    }
}
