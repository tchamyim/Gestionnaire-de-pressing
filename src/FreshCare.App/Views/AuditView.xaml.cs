using System.Windows;
using System.Windows.Controls;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

public partial class AuditView : UserControl
{
    private readonly AuditService _auditService;

    public AuditView(AuditService auditService)
    {
        InitializeComponent();
        _auditService = auditService;
        Loaded += async (_, _) => await ChargerAsync();
    }

    private async Task ChargerAsync(string? filtre = null)
    {
        GridAudit.ItemsSource = await _auditService.RechercherLogsAsync(typeAction: filtre);
    }

    private async void BtnFiltrer_Click(object sender, RoutedEventArgs e)
        => await ChargerAsync(TxtFiltreAction.Text);

    private async void BtnTout_Click(object sender, RoutedEventArgs e)
    {
        TxtFiltreAction.Clear();
        await ChargerAsync();
    }
}