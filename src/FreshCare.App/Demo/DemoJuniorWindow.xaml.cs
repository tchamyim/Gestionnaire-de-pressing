// DÉMO LOCALE (Junior) — ne pas committer sur main.
// Montre comment brancher les écrans du module 4 : à reproduire dans MainViewModel/MainWindow (T1.9 / T6.1).
using System.Windows;
using System.Windows.Controls;
using FreshCare.App.ViewModels;
using FreshCare.App.Views;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;

namespace FreshCare.App.Demo;

public partial class DemoJuniorWindow : Window
{
    private readonly ServicesDemo _services;
    private DashboardView? _tableauDeBord;
    private FinanceZView? _rapportZ;
    private QrVerifyView? _verificationQr;

    public DemoJuniorWindow()
    {
        InitializeComponent();
        _services = new ServicesDemo();
        TexteConfiguration.Text = _services.ResumeConfiguration;
        Afficher(NavTableauDeBord);
    }

    private void Navigation_Checked(object sender, RoutedEventArgs e)
    {
        // Pendant InitializeComponent, IsChecked="True" déclenche cet événement avant la création des services.
        if (_services is not null && sender is RadioButton bouton)
        {
            Afficher(bouton);
        }
    }

    private void Afficher(RadioButton bouton)
    {
        Contenu.Content = bouton.Name switch
        {
            nameof(NavRapportZ) => _rapportZ ??= new FinanceZView
            {
                DataContext = new FinanceZViewModel(_services.Caisse, _services.Pdf)
            },
            nameof(NavVerificationQr) => _verificationQr ??= new QrVerifyView
            {
                DataContext = new QrVerifyViewModel(_services.Verification, ServicesDemo.EmployeConnecte)
            },
            _ => _tableauDeBord ??= new DashboardView
            {
                DataContext = new DashboardViewModel(_services.Dashboard, _services.Caisse, ServicesDemo.EmployeConnecte,
                    OuvrirEncaissementAsync)
            }
        };
    }

    /// <summary>Appelé par le bouton « Encaisser » des tickets récents du tableau de bord.</summary>
    private async Task<bool> OuvrirEncaissementAsync(int commandeId)
    {
        Commande? commande = await _services.Commandes.ObtenirParIdAsync(commandeId);
        Client? client = commande is null ? null : await _services.Clients.ObtenirParIdAsync(commande.ClientId);
        if (commande is null || client is null)
        {
            return false;
        }

        var vm = new PaiementViewModel(_services.Caisse, _services.Pdf, commande, client,
            ServicesDemo.EmployeConnecte, _services.Notificateur);
        return PaymentDialog.Afficher(this, vm);
    }
}
