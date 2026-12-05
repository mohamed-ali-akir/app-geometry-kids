namespace Geometrie.Core;

/// <summary>Ce que l'application doit faire d'une erreur imprévue de l'interface.</summary>
public enum ReactionErreur
{
    /// <summary>Rien à montrer : un message est déjà ouvert, ou l'application se ferme déjà.</summary>
    Silence,

    /// <summary>Dire à l'enfant qu'il peut continuer à jouer.</summary>
    Prevenir,

    /// <summary>Trop d'erreurs : prévenir, puis fermer l'application.</summary>
    Fermer
}

/// <summary>
/// Décide de la réaction aux erreurs imprévues de l'interface. Une boîte de message garde la boucle d'événements
/// en marche : une erreur qui revient à chaque tick d'un minuteur (le Snake) en ouvrirait une nouvelle par-dessus
/// la précédente. Tant qu'un message est ouvert, les erreurs suivantes ne sont donc ni comptées ni affichées
/// (elles restent notées dans le journal par l'appelant).
/// </summary>
public sealed class FiltreErreurs(int erreursToleres)
{
    private int erreurs;
    private bool messageOuvert;
    private bool fermetureDemandee;

    /// <summary>À appeler à chaque erreur. Si la réponse n'est pas <see cref="ReactionErreur.Silence"/>, appeler <see cref="MessageFerme"/> après le message.</summary>
    public ReactionErreur Signaler()
    {
        if (messageOuvert || fermetureDemandee)
        {
            return ReactionErreur.Silence;
        }

        erreurs++;
        messageOuvert = true;

        if (erreurs < erreursToleres)
        {
            return ReactionErreur.Prevenir;
        }

        fermetureDemandee = true;
        return ReactionErreur.Fermer;
    }

    /// <summary>À appeler quand l'enfant a fermé le message.</summary>
    public void MessageFerme() => messageOuvert = false;
}
