using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace FreshCare.App.ViewModels;

public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    protected void SignalerErreur(Exception exception) => Message = exception.Message;

    private string? _message;
    public string? Message { get => _message; set { _message = value; OnPropertyChanged(); } }
}

public sealed class AsyncRelayCommand(Func<object?, Task> execute, Predicate<object?>? canExecute = null,
    Action<Exception>? onError = null) : ICommand
{
    private bool _enCours;
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => !_enCours && (canExecute?.Invoke(parameter) ?? true);
    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter)) return;
        _enCours = true; CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        try { await execute(parameter); }
        catch (Exception ex) { onError?.Invoke(ex); }
        finally { _enCours = false; CanExecuteChanged?.Invoke(this, EventArgs.Empty); }
    }
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
