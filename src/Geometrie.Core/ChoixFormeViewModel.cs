using System.ComponentModel;
using System.Windows.Input;

namespace Geometrie.Core;

/// <summary>Un bouton de choix de forme : son texte, son nom pour un lecteur d'écran et s'il est la forme choisie.</summary>
public sealed class ChoixFormeViewModel : INotifyPropertyChanged
{
    private readonly string nom;
    private bool estChoisie;

    internal ChoixFormeViewModel(InfosForme forme, Action<TypeForme> choisir)
    {
        Type = forme.Type;
        nom = forme.Nom;
        Contenu = $"{forme.Icone} {forme.Nom}";
        ChoisirCommande = new CommandeSimple(() => choisir(forme.Type));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public TypeForme Type { get; }

    public string Contenu { get; }

    /// <summary>La forme choisie ne se voyait qu'à la couleur : un lecteur d'écran l'annonce aussi.</summary>
    public string NomAccessible => estChoisie ? $"{nom}, forme choisie" : nom;

    public bool EstChoisie
    {
        get => estChoisie;
        internal set
        {
            if (estChoisie == value)
            {
                return;
            }

            estChoisie = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EstChoisie)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(NomAccessible)));
        }
    }

    public ICommand ChoisirCommande { get; }
}
