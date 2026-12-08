using System.Windows;
using System.Windows.Controls;
using FreshCare.App.ViewModels;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

public partial class OrdersAtelierView : UserControl
{
    private readonly OrdersAtelierViewModel _viewModel;

    public OrdersAtelierView(AtelierService service, Employe employe)
    {
        InitializeComponent();
        _viewModel = new OrdersAtelierViewModel(service, employe);
        DataContext = _viewModel;
        _viewModel.DemanderControleQualite += OuvrirDialogueQualite;
        Loaded += async (_, _) =>
        {
            try { await _viewModel.ChargerAsync(); }
            catch (Exception ex) { _viewModel.Message = $"Erreur de chargement Atelier : {ex.Message}"; }
        };
    }

    private async void OuvrirDialogueQualite(Commande commande)
    {
        var dialogue = new QualityCheckDialog(commande, _viewModel.Service, _viewModel.Employe)
        {
            Owner = Window.GetWindow(this)
        };
        if (dialogue.ShowDialog() == true)
            await _viewModel.ChargerAsync();
    }
}
