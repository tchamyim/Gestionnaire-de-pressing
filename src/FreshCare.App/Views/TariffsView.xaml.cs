using System.Windows.Controls;
using FreshCare.App.Services;
using FreshCare.App.ViewModels;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

/// <summary>
/// Vue WPF de consultation et gestion de la grille tarifaire (T2.8).
/// </summary>
public partial class TariffsView : UserControl
{
    public TariffsViewModel ViewModel { get; }

    public TariffsView() : this(DemoAppContext.Instance.TarifService, estAdmin: true)
    {
    }

    public TariffsView(TarifService tarifService, bool estAdmin)
    {
        InitializeComponent();
        ViewModel = new TariffsViewModel(tarifService) { EstAdmin = estAdmin };
        DataContext = ViewModel;
        Loaded += async (_, _) =>
        {
            try
            {
                ViewModel.NotifierChangementRole();
                await ViewModel.ChargerTarifsAsync();
            }
            catch (Exception ex)
            {
                ViewModel.MessageInfo = $"Erreur lors du chargement des tarifs : {ex.Message}";
            }
        };
    }
}
