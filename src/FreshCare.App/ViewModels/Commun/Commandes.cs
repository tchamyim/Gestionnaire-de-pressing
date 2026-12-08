// [T4.7] Junior — Module 4 : commandes WPF (boutons) pour le MVVM
using System.Windows.Input;

namespace FreshCare.App.ViewModels.Commun;

/// <summary>Commande simple : exécute une action quand on clique sur le bouton.</summary>
public sealed class CommandeRelais(Action<object?> executer, Func<object?, bool>? peutExecuter = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parametre) => peutExecuter?.Invoke(parametre) ?? true;

    public void Execute(object? parametre)
    {
        if (CanExecute(parametre))
        {
            executer(parametre);
        }
    }

    public void SignalerChangement() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

/// <summary>
/// Commande asynchrone : le bouton est désactivé pendant l'exécution (impossible d'encaisser deux fois
/// en double-cliquant) et aucune exception ne fait planter l'application (règle n°4 : zéro crash).
/// </summary>
public sealed class CommandeAsync(
    Func<object?, Task> executer,
    Func<object?, bool>? peutExecuter = null,
    Action<Exception>? surErreur = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool EnCours { get; private set; }

    public bool CanExecute(object? parametre) => !EnCours && (peutExecuter?.Invoke(parametre) ?? true);

    // « async void » est réservé aux gestionnaires d'événements : c'est le cas ici (clic sur un bouton).
    public async void Execute(object? parametre)
    {
        if (!CanExecute(parametre))
        {
            return;
        }

        EnCours = true;
        SignalerChangement();
        try
        {
            await executer(parametre);
        }
        catch (Exception ex)
        {
            surErreur?.Invoke(ex);
        }
        finally
        {
            EnCours = false;
            SignalerChangement();
        }
    }

    public void SignalerChangement() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
