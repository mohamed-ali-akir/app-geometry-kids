using System.Windows.Input;

namespace Geometrie.Core;

/// <summary>
/// Commande minimale pour les liaisons de données : une action, et une condition fixe qui dit si le bouton
/// lié est actif. La condition ne change jamais pendant la vie de la commande, donc <see cref="CanExecuteChanged"/>
/// n'est jamais déclenché.
/// </summary>
public sealed class CommandeSimple(Action action, bool estActive = true) : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => estActive;

    public void Execute(object? parameter)
    {
        if (estActive)
        {
            action();
        }
    }
}
