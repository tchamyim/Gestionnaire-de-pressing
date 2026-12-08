using System.Windows.Controls;
using FreshCare.App.ViewModels;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

public partial class IncidentsView : UserControl
{
    private readonly IncidentsViewModel _viewModel;

    public IncidentsView(IncidentService service, Employe employe)
    {
        InitializeComponent();
        _viewModel = new IncidentsViewModel(service, employe);
        DataContext = _viewModel;
        Loaded += async (_, _) =>
        {
            try { await _viewModel.ChargerAsync(); }
            catch (Exception ex) { _viewModel.Message = $"Erreur de chargement Incidents : {ex.Message}"; }
        };
    }
}
