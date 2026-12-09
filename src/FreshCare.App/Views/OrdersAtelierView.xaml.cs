using System.Windows;
using System.Windows.Controls;
using FreshCare.App.ViewModels;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

public partial class OrdersAtelierView : UserControl
{
    private readonly OrdersAtelierViewModel _viewModel;
    private readonly Func<int, Task<bool>>? _ouvrirEncaissement;

    public OrdersAtelierView(AtelierService service, Employe employe, Func<int, Task<bool>>? ouvrirEncaissement = null)
    {
        InitializeComponent();
        _ouvrirEncaissement = ouvrirEncaissement;
        _viewModel = new OrdersAtelierViewModel(service, employe);
        DataContext = _viewModel;
        _viewModel.DemanderControleQualite += OuvrirDialogueQualite;
        Loaded += async (_, _) =>
        {
            try { await _viewModel.ChargerAsync(); }
            catch (Exception ex) { _viewModel.Message = $"Erreur de chargement Atelier : {ex.Message}"; }
        };
    }

    private async void BtnEncaisser_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Commande cmd } || _ouvrirEncaissement is null) return;
        try
        {
            if (await _ouvrirEncaissement(cmd.Id))
                await _viewModel.ChargerAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur lors de l'encaissement : {ex.Message}", "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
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
