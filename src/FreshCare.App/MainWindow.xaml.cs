using System.Windows;
using System.Windows.Controls;
using FreshCare.App.Controls;
using FreshCare.App.ViewModels;
using FreshCare.App.Views;
using FreshCare.Core.Modele;

namespace FreshCare.App;

public partial class MainWindow : Window
{
    private Employe? _employeConnecte;
    private FreshCareAppServices? _services;
    private Core.Services.ForfaitLicence _forfaitActif = Core.Services.ForfaitLicence.Essai;
    private object? _vueAccueilParDefaut;
    private Window? _fenetreNaya;

    public MainWindow()
    {
        InitializeComponent();
        AppliquerPermissionsRole(RoleEmploye.Admin);
    }

    /// <summary>
    /// Configure la fenêtre avec l'employé connecté, branche tous les 5 modules
    /// et filtre la Sidebar selon son rôle (RBAC) et son forfait de licence (Starter / Pro / Entreprise).
    /// </summary>
    public void InitialiserSession(
        Employe employe,
        string texteLicence,
        FreshCareAppServices services,
        Core.Services.ForfaitLicence forfaitActif = Core.Services.ForfaitLicence.Essai)
    {
        _employeConnecte = employe;
        _services = services;
        _forfaitActif = forfaitActif;
        _vueAccueilParDefaut ??= ZoneContenuPrincipal.Content;

        TxtNomUtilisateur.Text = employe.ObtenirNomComplet();
        TxtRoleUtilisateur.Text = employe.Role.ToString();
        TxtAvatar.Text = employe.Prenom[..1].ToUpperInvariant();
        TxtStatutLicence.Text = $"[{forfaitActif}] {texteLicence}";
        AppliquerPermissionsRole(employe.Role);

        // Ouvrir le vrai Dashboard LINQ (Module 4 — Junior) si autorisé, sinon l'Atelier ou les Livraisons
        if (employe.Role is RoleEmploye.Admin or RoleEmploye.Reception)
            AfficherModule("Dashboard", "Dashboard");
        else if (employe.Role == RoleEmploye.Atelier)
            AfficherModule("Atelier", "Tickets & Atelier");
        else if (employe.Role == RoleEmploye.Livreur)
            AfficherModule("Livraisons", "Missions & Livraisons");
    }

    private void AppliquerPermissionsRole(RoleEmploye role)
    {
        bool estAdmin = role == RoleEmploye.Admin;
        bool estReception = role == RoleEmploye.Reception;
        bool estAtelier = role == RoleEmploye.Atelier;
        bool estLivreur = role == RoleEmploye.Livreur;

        NavDashboard.Visibility = (estAdmin || estReception) ? Visibility.Visible : Visibility.Collapsed;
        NavClients.Visibility = (estAdmin || estReception) ? Visibility.Visible : Visibility.Collapsed;
        NavAtelier.Visibility = (estAdmin || estReception || estAtelier) ? Visibility.Visible : Visibility.Collapsed;
        NavPhotoSearch.Visibility = (estAdmin || estReception || estAtelier) ? Visibility.Visible : Visibility.Collapsed;
        NavLivraisons.Visibility = (estAdmin || estReception || estLivreur) ? Visibility.Visible : Visibility.Collapsed;
        NavIncidents.Visibility = Visibility.Visible;
        NavStocks.Visibility = (estAdmin || estAtelier) ? Visibility.Visible : Visibility.Collapsed;
        NavTarifs.Visibility = (estAdmin || estReception) ? Visibility.Visible : Visibility.Collapsed;
        NavFinances.Visibility = (estAdmin || estReception) ? Visibility.Visible : Visibility.Collapsed;
        NavQrVerify.Visibility = (estAdmin || estReception || estLivreur) ? Visibility.Visible : Visibility.Collapsed;
        NavEmployes.Visibility = estAdmin ? Visibility.Visible : Visibility.Collapsed;
        NavAudit.Visibility = estAdmin ? Visibility.Visible : Visibility.Collapsed;
        NavParametres.Visibility = Visibility.Visible;
        BtnNouveauDepot.Visibility = (estAdmin || estReception) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string page) return;
        AfficherModule(page, btn.Content.ToString()?.Trim() ?? page);
    }

    private bool VerifierAccesForfait(string codeModule, string nomModule)
    {
        if (Core.Services.LicenceB2BHelper.AutoriseModule(_forfaitActif, codeModule))
            return true;

        var rep = MessageBox.Show(
            $"Le module « {nomModule} » n'est pas inclus dans votre forfait actuel ({_forfaitActif}).\n\n" +
            "Passez au forfait Pro ou Entreprise pour débloquer Recherche Photo IA, Missions & Livraisons, Machines & Stocks et l'Assistante Vocale Naya.\n\n" +
            "Voulez-vous ouvrir le Portail Commercial Fresh & Care pour mettre à niveau votre licence ?",
            "Forfait supérieur requis — Fresh & Care",
            MessageBoxButton.YesNo,
            MessageBoxImage.Information);

        if (rep == MessageBoxResult.Yes)
            PortailCommercialHelper.OuvrirPortail("tarifs");

        return false;
    }

    private void AfficherModule(string page, string titre)
    {
        if (_services is null || _employeConnecte is null) return;
        if (!VerifierAccesForfait(page, titre)) return;
        TxtTitrePage.Text = $"{titre} — Fresh & Care";

        try
        {
            switch (page)
            {
                case "Dashboard":
                {
                    var vm = new DashboardViewModel(
                        _services.DashboardService,
                        _services.CaisseService,
                        _employeConnecte.Id,
                        OuvrirEncaissementAsync);
                    ZoneContenuPrincipal.Content = new DashboardView { DataContext = vm };
                    _ = vm.ChargerAsync();
                    break;
                }
                case "Clients":
                    ZoneContenuPrincipal.Content = new ClientsView(_services.ClientService);
                    break;
                case "Atelier":
                    ZoneContenuPrincipal.Content = new OrdersAtelierView(_services.AtelierService, _employeConnecte, OuvrirEncaissementAsync);
                    break;
                case "PhotoSearch":
                {
                    var vm = new PhotoSearchViewModel(_services.ServiceVision, _services.PhotoSearchCandidates);
                    ZoneContenuPrincipal.Content = new PhotoSearchView { DataContext = vm };
                    break;
                }
                case "Livraisons":
                {
                    var vm = new DeliveriesViewModel(
                        _services.LivraisonService,
                        _services.LivraisonViewData,
                        _employeConnecte.Id,
                        _employeConnecte.Role);
                    ZoneContenuPrincipal.Content = new DeliveriesView { DataContext = vm };
                    _ = vm.ChargerAsync();
                    break;
                }
                case "Incidents":
                    ZoneContenuPrincipal.Content = new IncidentsView(_services.IncidentService, _employeConnecte, _services.RepoCommandes);
                    break;
                case "Stocks":
                    ZoneContenuPrincipal.Content = new InventoryMachinesView(_services.RessourcesService, _employeConnecte);
                    break;
                case "Tarifs":
                    ZoneContenuPrincipal.Content = new TariffsView(_services.TarifService, _employeConnecte.Role == RoleEmploye.Admin);
                    break;
                case "Finances":
                {
                    var vm = new FinanceZViewModel(_services.CaisseService, _services.ServicePdfQr);
                    ZoneContenuPrincipal.Content = new FinanceZView { DataContext = vm };
                    _ = vm.ChargerAsync();
                    break;
                }
                case "QrVerify":
                {
                    var vm = new QrVerifyViewModel(_services.VerificationQrService, _employeConnecte.Id);
                    ZoneContenuPrincipal.Content = new QrVerifyView { DataContext = vm };
                    break;
                }
                case "Employes":
                    ZoneContenuPrincipal.Content = new EmployeesView(_services.RepoEmployes, _services.AuthService);
                    break;
                case "Audit":
                    ZoneContenuPrincipal.Content = new AuditView(_services.AuditService);
                    break;
                case "Parametres":
                    ZoneContenuPrincipal.Content = new SettingsView(_services.LicenceService, _employeConnecte.Role == RoleEmploye.Admin);
                    break;
                default:
                    ZoneContenuPrincipal.Content = _vueAccueilParDefaut;
                    break;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur lors de l'ouverture du module '{titre}' :\n{ex.Message}",
                "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async Task<bool> OuvrirEncaissementAsync(int commandeId)
    {
        if (_services is null || _employeConnecte is null) return false;
        var commande = await _services.RepoCommandes.ObtenirParIdAsync(commandeId);
        if (commande is null) return false;
        var client = await _services.RepoClients.ObtenirParIdAsync(commande.ClientId);
        if (client is null) return false;

        var vm = new PaiementViewModel(
            _services.CaisseService,
            _services.ServicePdfQr,
            commande,
            client,
            _employeConnecte.Id,
            _services.NotificateurEmail);
        await vm.InitialiserAsync();
        return PaymentDialog.Afficher(this, vm);
    }

    private void BtnNouveauDepot_Click(object sender, RoutedEventArgs e)
    {
        if (_services is null || _employeConnecte is null) return;
        TxtTitrePage.Text = "Nouveau dépôt — Fresh & Care";
        var vm = new NewOrderViewModel(
            _services.ClientService,
            _services.TarifService,
            _services.PressingService,
            _employeConnecte.Id,
            _services.CaisseService,
            _services.PhotoArticleIndexeur,
            _services.ServicePdfQr,
            _services.NotificateurEmail,
            OuvrirEncaissementAsync);
        ZoneContenuPrincipal.Content = new NewOrderView(vm);
    }

    private void BtnNaya_Click(object sender, RoutedEventArgs e)
    {
        if (_services is null || _employeConnecte is null) return;
        if (!VerifierAccesForfait("Naya", "Assistante Vocale IA Naya")) return;

        if (_fenetreNaya is { IsLoaded: true })
        {
            _fenetreNaya.Activate();
            return;
        }

        var vm = new NayaViewModel(
            _services.ServiceVocalNaya,
            _services.CaptureMicrophone,
            _services.NayaActionExecutor,
            _services.NayaAuditSink,
            _employeConnecte.Id);

        _fenetreNaya = new Window
        {
            Title = "Naya · Assistante Vocale IA — Fresh & Care",
            Width = 460,
            Height = 560,
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new NayaPanel { DataContext = vm }
        };
        _fenetreNaya.Closed += (_, _) => _fenetreNaya = null;
        _fenetreNaya.Show();
    }

    private void BtnDeconnexion_Click(object sender, RoutedEventArgs e)
    {
        var rep = MessageBox.Show("Voulez-vous vous déconnecter de Fresh & Care ?",
            "Déconnexion", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (rep == MessageBoxResult.Yes)
            Close();
    }
}
