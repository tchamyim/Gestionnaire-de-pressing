using System.Windows;
using System.Windows.Controls;
using FreshCare.App.ViewModels;

namespace FreshCare.App.Controls;

public partial class NayaPanel : UserControl
{
    public NayaPanel() => InitializeComponent();

    private void Raccourci_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string phrase } && DataContext is NayaViewModel vm)
        {
            vm.TexteSaisi = phrase;
            if (vm.InterpreterTexteCommand.CanExecute(null))
                vm.InterpreterTexteCommand.Execute(null);
        }
    }
}
