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
        Loaded += async (_, _) => await ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        GridEmployes.ItemsSource = await _repoEmployes.ListerToutAsync();
    }

    private async void BtnAjouter_Click(object sender, RoutedEventArgs e)
    {
        BtnAjouter.IsEnabled = false;
        try
        {
            var role = (RoleEmploye)(CboRole.SelectedItem ?? RoleEmploye.Reception);
            await _authService.CreerEmployeAsync(
                TxtMatricule.Text, TxtNom.Text, TxtPrenom.Text,
                TxtTelephone.Text, null, TxtLogin.Text, TxtMdp.Password, role);

            TxtNom.Clear(); TxtPrenom.Clear(); TxtTelephone.Clear(); TxtLogin.Clear(); TxtMdp.Clear();
            await ChargerAsync();
            MessageBox.Show("Compte employé créé avec succès !", "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            BtnAjouter.IsEnabled = true;
        }
    }

    private async void BtnBasculerActif_Click(object sender, RoutedEventArgs e)
    {
        if (GridEmployes.SelectedItem is not Employe emp) return;
        emp.EstActif = !emp.EstActif;
        await _repoEmployes.MettreAJourAsync(emp);
        await ChargerAsync();
    }
}