// [T4.7] Junior — Module 4 : base des ViewModels (MVVM)
// Si Josiane a déjà un ViewModelBase dans App/ViewModels, on peut garder le sien :
// il suffit qu'il fournisse les mêmes méthodes Notifier(...) et Definir(...).
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FreshCare.App.ViewModels.Commun;

/// <summary>Prévient l'écran WPF quand une propriété change (INotifyPropertyChanged).</summary>
public abstract class ObservableBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Notifier([CallerMemberName] string? propriete = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propriete));

    /// <summary>
    /// Affecte la valeur et prévient l'écran seulement si elle a changé.
    /// Avec le mot-clé <c>field</c> de C# 14, plus besoin de déclarer un champ privé :
    /// <code>public string Montant { get; set => Definir(ref field, value); } = "";</code>
    /// </summary>
    protected bool Definir<T>(ref T champ, T valeur, [CallerMemberName] string? propriete = null)
    {
        if (EqualityComparer<T>.Default.Equals(champ, valeur))
        {
            return false;
        }

        champ = valeur;
        Notifier(propriete);
        return true;
    }

    /// <summary>Remplace tout le contenu d'une collection affichée (liste, graphique…).</summary>
    protected static void Remplacer<T>(System.Collections.ObjectModel.ObservableCollection<T> collection, IEnumerable<T> elements)
    {
        collection.Clear();
        foreach (T element in elements)
        {
            collection.Add(element);
        }
    }
}
