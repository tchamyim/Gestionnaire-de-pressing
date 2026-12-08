using System.Windows.Controls;
using FreshCare.App.ViewModels;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

public partial class InventoryMachinesView : UserControl
{
    private readonly InventoryMachinesViewModel _viewModel;

    public InventoryMachinesView(RessourcesService service, Employe employe)
    {
        InitializeComponent();
        _viewModel = new InventoryMachinesViewModel(service, employe);
        DataContext = _viewModel;
        Loaded += async (_, _) => await _viewModel.ChargerAsync();
    }
}
