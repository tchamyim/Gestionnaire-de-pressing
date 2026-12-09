using System.Windows;
using FreshCare.Core.Exceptions;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

public partial class LicenceWindow : Window
{
    private readonly LicenceService _licenceService;
    private readonly string _empreinte;

    public bool EstActivee { get; private set; }

    public LicenceWindow(LicenceService licenceService, string empreinte, string messageEtat)
    {
        InitializeComponent();
        _licenceService = licenceService;
        _empreinte = empreinte;
        TxtMessageEtat.Text = messageEtat;
    }

    private async void BtnActiver_Click(object sender, RoutedEventArgs e)
    {
        TxtErreur.Visibility = Visibility.Collapsed;
        BtnActiver.IsEnabled = false;
        try
        {
            await _licenceService.ActiverCleAsync(TxtCle.Text, _empreinte);
            EstActivee = true;
            MessageBox.Show("Licence activée avec succès ! Bienvenue dans Fresh & Care.",
                "Activation réussie", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        catch (CleLicenceInvalideException ex)
        {
            TxtErreur.Text = ex.Message;
            TxtErreur.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            TxtErreur.Text = $"Erreur technique : {ex.Message}";
            TxtErreur.Visibility = Visibility.Visible;
        }
        finally
        {
            BtnActiver.IsEnabled = true;
        }
    }

    private void BtnOuvrirPortail_Click(object sender, RoutedEventArgs e)
    {
        PortailCommercialHelper.OuvrirPortail("tarifs");
    }

    private void BtnQuitter_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}