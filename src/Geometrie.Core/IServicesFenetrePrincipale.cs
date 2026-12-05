namespace Geometrie.Core;

/// <summary>
/// Ce que la fenêtre principale sait faire et que son ViewModel ne peut pas faire seul : ouvrir d'autres
/// fenêtres, poser une question à l'enfant, se fermer. Les tests en fournissent une version factice.
/// </summary>
public interface IServicesFenetrePrincipale
{
    /// <summary>Pose une question oui / non à l'enfant. Renvoie <c>true</c> s'il répond oui.</summary>
    bool Confirmer(string message, string titre);

    /// <summary>Ouvre la carte du Mode Aventure. Renvoie le monde choisi, ou <c>null</c> si elle est fermée sans choix.</summary>
    int? ChoisirMondeAventure(Progression progression);

    /// <summary>Ouvre le mini-jeu secret et rend la main quand il est fermé.</summary>
    void OuvrirMiniJeu();

    /// <summary>Ferme la fenêtre principale, donc l'application.</summary>
    void Fermer();
}
