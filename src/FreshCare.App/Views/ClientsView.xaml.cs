using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FreshCare.App.Services;
using FreshCare.App.ViewModels;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

/// <summary>
/// Vue WPF de gestion du répertoire clients (T2.6).
/// </summary>
public partial class ClientsView : UserControl
{
    private readonly ClientService _clientService;
    public ClientsViewModel ViewModel { get; }

    public event Action<Client>? OuvrirFicheClientDemandee;

    public ClientsView() : this(DemoAppContext.Instance.ClientService)
    {
    }

    public ClientsView(ClientService clientService)
    {
        InitializeComponent();
        _clientService = clientService;
        ViewModel = new ClientsViewModel(_clientService);
        DataContext = ViewModel;
        Loaded += async (_, _) =>
        {
            try { await ViewModel.ChargerClientsAsync(); }
            catch (Exception ex) { ViewModel.DefinirMessage($"Impossible de charger les clients : {ex.Message}", erreur: true); }
        };
    }

    private async void BtnNouveauClient_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ClientDialog(_clientService)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await ViewModel.ChargerClientsAsync();
            ViewModel.DefinirMessage("Nouveau client enregistré dans la base MySQL avec succès.", erreur: false);
        }
    }

    private async void BtnModifier_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.ClientSelectionne is null)
        {
            ViewModel.DefinirMessage("Sélectionnez d'abord un client dans le tableau avant de cliquer sur Modifier.", erreur: true);
            return;
        }

        var dialog = new ClientDialog(_clientService, ViewModel.ClientSelectionne.Client)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await ViewModel.ChargerClientsAsync();
            ViewModel.DefinirMessage("Fiche client mise à jour avec succès.", erreur: false);
        }
    }

    private void BtnVoirFiche_Click(object sender, RoutedEventArgs e) => OuvrirFicheSelectionnee();

    private void ClientsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel.ClientSelectionne is not null)
            OuvrirFicheSelectionnee();
    }

    private void OuvrirFicheSelectionnee()
    {
        if (ViewModel.ClientSelectionne is null)
        {
            ViewModel.DefinirMessage("Sélectionnez un client dans la liste pour ouvrir sa fiche détaillée.", erreur: true);
            return;
        }

        if (OuvrirFicheClientDemandee is not null)
        {
            OuvrirFicheClientDemandee.Invoke(ViewModel.ClientSelectionne.Client);
            return;
        }

        var fenetre = new Window
        {
            Title = $"Fiche client — {ViewModel.ClientSelectionne.NomComplet}",
            Width = 920,
            Height = 620,
            MinWidth = 680,
            MinHeight = 480,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Window.GetWindow(this),
            Content = new ClientDetailsView(ViewModel.ClientSelectionne.Client, _clientService)
        };
        fenetre.ShowDialog();
    }

    private async void BtnSupprimer_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.ClientSelectionne is null)
        {
            ViewModel.DefinirMessage("Sélectionnez d'abord un client dans la liste avant de supprimer.", erreur: true);
            return;
        }

        var confirmation = MessageBox.Show(
            $"Voulez-vous vraiment supprimer le client '{ViewModel.ClientSelectionne.NomComplet}' ?",
            "Confirmation de suppression",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirmation == MessageBoxResult.Yes)
            await ViewModel.SupprimerSelectionAsync();
    }
}
