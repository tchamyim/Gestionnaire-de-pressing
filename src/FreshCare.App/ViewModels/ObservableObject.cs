using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace FreshCare.App.ViewModels;

/// <summary>
/// Classe de base MVVM notifiant la vue des changements de propriétés.
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
            return false;

        storage = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

/// <summary>
/// Commande synchrone légère pour le pattern MVVM WPF.
/// </summary>
public sealed class RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => execute(parameter);
    public void RaiseCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
    public void NotifyCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
}

/// <summary>
/// Commande asynchrone évitant de figer l'interface WPF lors des opérations repository.
/// </summary>
public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<object?, Task> _executeAsync;
    private readonly Func<object?, bool>? _canExecute;
    private readonly Action<Exception>? _onError;
    private bool _enCours;

    public AsyncRelayCommand(Func<object?, Task> executeAsync, Func<object?, bool>? canExecute = null, Action<Exception>? onError = null)
    {
        _executeAsync = executeAsync;
        _canExecute = canExecute;
        _onError = onError;
    }

    public AsyncRelayCommand(Func<Task> executeAsync, Func<bool>? canExecute = null, Action<Exception>? onError = null)
        : this(_ => executeAsync(), canExecute is null ? null : _ => canExecute(), onError)
    {
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => !_enCours && (_canExecute?.Invoke(parameter) ?? true);

    public void RaiseCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
    public void NotifyCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();

    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
            return;

        _enCours = true;
        CommandManager.InvalidateRequerySuggested();
        try
        {
            await _executeAsync(parameter);
        }
        catch (Exception ex) when (_onError is not null)
        {
            _onError(ex);
        }
        finally
        {
            _enCours = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
