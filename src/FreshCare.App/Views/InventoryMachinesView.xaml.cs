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
        Loaded += async (_, _) =>
        {
            try { await _viewModel.ChargerAsync(); }
            catch (Exception ex) { _viewModel.Message = $"Erreur de chargement Machines & Stocks : {ex.Message}"; }
        };
    }
}
