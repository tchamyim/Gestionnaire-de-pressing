using System.Windows;
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

public partial class LoginWindow : Window
{
    private readonly AuthService _authService;

    public Employe? EmployeConnecte { get; private set; }

    public LoginWindow(AuthService authService, string texteLicence)
    {
        InitializeComponent();
        _authService = authService;
        TxtInfoLicence.Text = texteLicence;
        TxtLogin.Focus();
    }

    private async void BtnConnexion_Click(object sender, RoutedEventArgs e)
    {
        ZoneErreur.Visibility = Visibility.Collapsed;
        if (string.IsNullOrWhiteSpace(TxtLogin.Text) || string.IsNullOrWhiteSpace(TxtMotDePasse.Password))
        {
            AfficherErreur("Veuillez saisir votre identifiant et votre mot de passe.");
            return;
        }

        BtnConnexion.IsEnabled = false;
        try
        {
            EmployeConnecte = await _authService.ConnecterAsync(TxtLogin.Text, TxtMotDePasse.Password);
            DialogResult = true;
            Close();
        }
        catch (AuthentificationException ex)
        {
            AfficherErreur(ex.Message);
            TxtMotDePasse.Clear();
            TxtMotDePasse.Focus();
        }
        catch (Exception ex)
        {
            AfficherErreur($"Erreur de connexion MySQL : {ex.Message}");
        }
        finally
        {
            BtnConnexion.IsEnabled = true;
        }
    }

    private void AfficherErreur(string msg)
    {
        TxtErreur.Text = msg;
        ZoneErreur.Visibility = Visibility.Visible;
    }
}