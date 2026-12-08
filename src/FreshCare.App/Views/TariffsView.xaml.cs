using System.Windows.Controls;
using FreshCare.App.Services;
using FreshCare.App.ViewModels;

namespace FreshCare.App.Views;

/// <summary>
/// Vue WPF de consultation et gestion de la grille tarifaire (T2.8).
/// </summary>
public partial class TariffsView : UserControl
{
    public TariffsViewModel ViewModel { get; }

    public TariffsView()
    {
        InitializeComponent();
        ViewModel = new TariffsViewModel(DemoAppContext.Instance.TarifService);
        DataContext = ViewModel;
        Loaded += async (_, _) =>
        {
            ViewModel.NotifierChangementRole();
            await ViewModel.ChargerTarifsAsync();
        };
    }
}
