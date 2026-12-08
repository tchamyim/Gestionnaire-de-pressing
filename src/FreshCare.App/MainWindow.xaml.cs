using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FreshCare.App.Services;
using FreshCare.App.Views;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;

namespace FreshCare.App;

/// <summary>
/// Fenêtre hôte de prévisualisation du module Nadia (Clients, Grille tarifaire, Nouveau dépôt).
/// </summary>
public partial class MainWindow : Window
{
    private TariffsView? _tariffsViewActuel;

    public MainWindow()
    {
        InitializeComponent();
        AfficherClients();
    }

    private void BtnNavClients_Click(object sender, RoutedEventArgs e) => AfficherClients();

    private void BtnNavTarifs_Click(object sender, RoutedEventArgs e) => AfficherTarifs();

    private void BtnNavDepot_Click(object sender, RoutedEventArgs e) => AfficherNouveauDepot();

    private void AfficherClients()
    {
        var vue = new ClientsView();
        vue.OuvrirFicheClientDemandee += AfficherFicheClient;
        MainContentHost.Content = vue;
        TxtTopbarTitre.Text = "Répertoire Clients";
        MettreEnSurbrillanceBouton(BtnNavClients);
    }

    private void AfficherFicheClient(Client client)
    {
        var fiche = new ClientDetailsView(client);
        fiche.RetourDemande += AfficherClients;
        MainContentHost.Content = fiche;
        TxtTopbarTitre.Text = $"Fiche client — {client.ObtenirNomComplet()}";
    }

    private void AfficherTarifs()
    {
        _tariffsViewActuel = new TariffsView();
        MainContentHost.Content = _tariffsViewActuel;
        TxtTopbarTitre.Text = "Grille Tarifaire FCFA";
        MettreEnSurbrillanceBouton(BtnNavTarifs);
    }

    private void AfficherNouveauDepot()
    {
        MainContentHost.Content = new NewOrderView();
        TxtTopbarTitre.Text = "Nouveau Dépôt Client";
        MettreEnSurbrillanceBouton(BtnNavDepot);
    }

    private void CmbRoleDemo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CmbRoleDemo.SelectedItem is ComboBoxItem item && item.Tag is string roleTag)
        {
            DemoAppContext.Instance.RoleActif = roleTag == "Admin" ? RoleEmploye.Admin : RoleEmploye.Reception;
            _tariffsViewActuel?.ViewModel.NotifierChangementRole();
        }
    }

    private void MettreEnSurbrillanceBouton(Button actif)
    {
        var hoverBrush = (Brush)FindResource("NavyHoverBrush");
        var inactiveFg = new SolidColorBrush(Color.FromRgb(212, 226, 236));

        foreach (var btn in new[] { BtnNavClients, BtnNavTarifs, BtnNavDepot })
        {
            var estActif = ReferenceEquals(btn, actif);
            btn.Background = estActif ? hoverBrush : Brushes.Transparent;
            btn.Foreground = estActif ? Brushes.White : inactiveFg;
        }
    }
}
