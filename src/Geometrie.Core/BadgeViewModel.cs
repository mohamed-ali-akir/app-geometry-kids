namespace Geometrie.Core;

/// <summary>Un badge tel que la fenêtre l'affiche : tous les textes sont déjà prêts.</summary>
public sealed class BadgeViewModel
{
    internal BadgeViewModel(InfosBadge badge, bool estDebloque)
    {
        EstDebloque = estDebloque;
        Libelle = badge.Nom == CatalogueBadges.PremierExercice ? "Premier exo" : badge.Nom;
        Icone = estDebloque ? badge.Icone : "🔒";
        Description = badge.Description;

        // Un lecteur d'écran lirait le nom de l'emoji : on lui donne plutôt l'état du badge.
        NomIcone = estDebloque ? "Badge débloqué" : "Badge verrouillé";
        NomAccessible = $"Badge {badge.Nom}, {(estDebloque ? "débloqué" : "verrouillé")}";
    }

    public bool EstDebloque { get; }

    public string Libelle { get; }

    public string Icone { get; }

    public string Description { get; }

    public string NomIcone { get; }

    public string NomAccessible { get; }
}
