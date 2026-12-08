using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FreshCare.App.Services;
using FreshCare.App.ViewModels;
using FreshCare.Core.Modele.Clients;

namespace FreshCare.App.Views;

/// <summary>
/// Vue WPF de gestion du répertoire clients (T2.6).
/// </summary>
public partial class ClientsView : UserControl
{
    public ClientsViewModel ViewModel { get; }

    /// <summary>
    /// Événement déclenché lorsque l'utilisateur souhaite ouvrir la fiche détaillée d'un client.
    /// </summary>
    public event Action<Client>? OuvrirFicheClientDemandee;

    public ClientsView()
    {
        InitializeComponent();
        ViewModel = new ClientsViewModel(DemoAppContext.Instance.ClientService);
        DataContext = ViewModel;
        Loaded += async (_, _) => await ViewModel.ChargerClientsAsync();
    }

    private async void BtnNouveauClient_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ClientDialog(DemoAppContext.Instance.ClientService)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await ViewModel.ChargerClientsAsync();
            ViewModel.DefinirMessage("Nouveau client enregistré avec succès.", erreur: false);
        }
    }

    private async void BtnModifier_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.ClientSelectionne is null)
        {
            ViewModel.DefinirMessage("Sélectionnez d'abord un client à modifier.", erreur: true);
            return;
        }

        var dialog = new ClientDialog(DemoAppContext.Instance.ClientService, ViewModel.ClientSelectionne.Client)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            await ViewModel.ChargerClientsAsync();
            ViewModel.DefinirMessage("Fiche client mise à jour.", erreur: false);
        }
    }

    private void BtnVoirFiche_Click(object sender, RoutedEventArgs e)
    {
        OuvrirFicheSelectionnee();
    }

    private void ClientsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel.ClientSelectionne is not null)
            OuvrirFicheSelectionnee();
    }

    private void OuvrirFicheSelectionnee()
    {
        if (ViewModel.ClientSelectionne is null)
        {
            ViewModel.DefinirMessage("Sélectionnez un client pour afficher sa fiche complète.", erreur: true);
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
            Width = 960,
            Height = 640,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Window.GetWindow(this),
            Content = new ClientDetailsView(ViewModel.ClientSelectionne.Client)
        };
        fenetre.ShowDialog();
    }

    private async void BtnSupprimer_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.ClientSelectionne is null)
        {
            ViewModel.DefinirMessage("Sélectionnez un client à supprimer.", erreur: true);
            return;
        }

        var confirmation = MessageBox.Show(
            $"Voulez-vous vraiment supprimer le client '{ViewModel.ClientSelectionne.NomComplet}' ?",
            "Confirmation de suppression",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirmation == MessageBoxResult.Yes)
        {
            await ViewModel.SupprimerSelectionAsync();
        }
    }
}
