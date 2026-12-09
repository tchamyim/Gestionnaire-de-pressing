using System.Windows;
using System.Windows.Controls;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

public partial class EmployeesView : UserControl
{
    private readonly IRepository<Employe> _repoEmployes;
    private readonly AuthService _authService;

    public EmployeesView(IRepository<Employe> repoEmployes, AuthService authService)
    {
        InitializeComponent();
        _repoEmployes = repoEmployes;
        _authService = authService;
        CboRole.ItemsSource = Enum.GetValues<RoleEmploye>();
        CboRole.SelectedItem = RoleEmploye.Reception;
        Loaded += async (_, _) =>
        {
            try
            {
                await ChargerAsync();
                await ActualiserMatriculeAutoAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors du chargement des employés : {ex.Message}",
                    "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
    }

    private async Task ChargerAsync()
    {
        GridEmployes.ItemsSource = await _repoEmployes.ListerToutAsync();
    }

    private async Task ActualiserMatriculeAutoAsync()
    {
        var role = (RoleEmploye)(CboRole.SelectedItem ?? RoleEmploye.Reception);
        TxtMatricule.Text = await _authService.GenererProchainMatriculeAsync(role);
    }

    private async void CboRole_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        try { await ActualiserMatriculeAutoAsync(); }
        catch { /* ignore lors du changement rapide */ }
    }

    private async void BtnAjouter_Click(object sender, RoutedEventArgs e)
    {
        BtnAjouter.IsEnabled = false;
        try
        {
            var role = (RoleEmploye)(CboRole.SelectedItem ?? RoleEmploye.Reception);
            var cree = await _authService.CreerEmployeAsync(
                null, TxtNom.Text, TxtPrenom.Text,
                TxtTelephone.Text, null, TxtLogin.Text, TxtMdp.Password, role);

            TxtNom.Clear();
            TxtPrenom.Clear();
            TxtTelephone.Clear();
            TxtLogin.Clear();
            TxtMdp.Clear();
            await ChargerAsync();
            await ActualiserMatriculeAutoAsync();
            MessageBox.Show($"Compte employé {cree.Matricule} ({cree.ObtenirNomComplet()}) créé avec succès !",
                "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Saisie invalide — Employé", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            BtnAjouter.IsEnabled = true;
        }
    }

    private async void BtnResetMdp_Click(object sender, RoutedEventArgs e)
    {
        if (GridEmployes.SelectedItem is not Employe emp)
        {
            MessageBox.Show("Sélectionnez d'abord un employé dans le tableau avant de réinitialiser son mot de passe.",
                "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _authService.ReinitialiserMotDePasseAsync(emp.Id, TxtNouveauMdp.Password);
            TxtNouveauMdp.Clear();
            MessageBox.Show($"Le mot de passe de {emp.Matricule} ({emp.ObtenirNomComplet()}) a été réinitialisé et son compte est déverrouillé.",
                "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Réinitialisation mot de passe", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void BtnBasculerActif_Click(object sender, RoutedEventArgs e)
    {
        if (GridEmployes.SelectedItem is not Employe emp)
        {
            MessageBox.Show("Sélectionnez d'abord un employé dans le tableau.",
                "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            emp.EstActif = !emp.EstActif;
            await _repoEmployes.MettreAJourAsync(emp);
            await ChargerAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Impossible de modifier le statut de l'employé : {ex.Message}",
                "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
