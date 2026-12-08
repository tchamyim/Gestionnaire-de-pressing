using System.Windows;
using System.Windows.Controls;
using FreshCare.Core.Modele;

namespace FreshCare.App;

public partial class MainWindow : Window
{
    private Employe? _employeConnecte;

    public MainWindow()
    {
        InitializeComponent();
        AppliquerPermissionsRole(RoleEmploye.Admin);
    }

    /// <summary>
    /// Configure la fenêtre avec l'employé connecté et filtre la Sidebar selon son rôle (RBAC).
    /// </summary>
    public void InitialiserSession(Employe employe, string texteLicence)
    {
        _employeConnecte = employe;
        TxtNomUtilisateur.Text = employe.ObtenirNomComplet();
        TxtRoleUtilisateur.Text = employe.Role.ToString();
        TxtAvatar.Text = employe.Prenom[..1].ToUpperInvariant();
        TxtStatutLicence.Text = texteLicence;
        AppliquerPermissionsRole(employe.Role);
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
        BtnNouveauDepot.Visibility = (estAdmin || estReception) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string page) return;
        TxtTitrePage.Text = $"{btn.Content.ToString()?.Trim()} — Fresh & Care";

        // Les vues dédiées de chaque membre seront branchées ici au fur et à mesure
        MessageBox.Show($"Navigation vers le module : {page}\n(Les vues dédiées seront branchées ici dès que chaque membre aura fini son module.)",
            "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnNouveauDepot_Click(object sender, RoutedEventArgs e)
    {
        TxtTitrePage.Text = "Nouveau dépôt — Fresh & Care";
        MessageBox.Show("Ouverture du formulaire Nouveau Dépôt (Module Nadia — T2.9).",
            "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnNaya_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Assistante vocale Naya (Local ↔ Gemini — Module Dorcas T5.8).",
            "Naya · Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnDeconnexion_Click(object sender, RoutedEventArgs e)
    {
        var rep = MessageBox.Show("Voulez-vous vous déconnecter de Fresh & Care ?",
            "Déconnexion", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (rep == MessageBoxResult.Yes)
            Close();
    }
}