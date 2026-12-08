using System.ComponentModel;
using System.Runtime.CompilerServices;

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
