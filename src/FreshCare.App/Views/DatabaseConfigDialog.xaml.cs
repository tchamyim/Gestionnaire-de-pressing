using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FreshCare.Infrastructure.Data;

namespace FreshCare.App.Views;

public partial class DatabaseConfigDialog : Window
{
    private readonly ParametresApplication _parametres;

    public string? ChaineConnexionValidee { get; private set; }

    public DatabaseConfigDialog(string messageErreurInitial)
    {
        InitializeComponent();
        _parametres = AppSettingsManager.Charger();
        TxtDiagnostic.Text = messageErreurInitial;
        TxtServeur.Text = _parametres.Serveur;
        TxtPort.Text = _parametres.Port.ToString();
        TxtBase.Text = _parametres.BaseDeDonnees;
        TxtUser.Text = _parametres.Utilisateur;
        TxtPassword.Password = _parametres.MotDePasse;
    }

    private ParametresApplication LireFormulaire()
    {
        if (string.IsNullOrWhiteSpace(TxtServeur.Text))
            throw new InvalidOperationException("Veuillez saisir l'adresse IP du PC serveur MySQL (ex. 192.168.1.15 ou localhost).");
        if (!int.TryParse(TxtPort.Text.Trim(), out var port) || port <= 0 || port > 65535)
            throw new InvalidOperationException("Le port MySQL doit être un nombre valide (par défaut 3306).");
        if (string.IsNullOrWhiteSpace(TxtBase.Text))
            throw new InvalidOperationException("Veuillez saisir le nom de la base de données (ex. freshcare_db).");
        if (string.IsNullOrWhiteSpace(TxtUser.Text))
            throw new InvalidOperationException("Veuillez saisir l'utilisateur MySQL (ex. freshcare_app ou root).");

        _parametres.Serveur = TxtServeur.Text.Trim();
        _parametres.Port = port;
        _parametres.BaseDeDonnees = TxtBase.Text.Trim();
        _parametres.Utilisateur = TxtUser.Text.Trim();
        _parametres.MotDePasse = TxtPassword.Password;
        return _parametres;
    }

    private async void BtnDetecter_Click(object sender, RoutedEventArgs e)
    {
        BtnDetecter.IsEnabled = false;
        TxtStatutTest.Foreground = Brushes.DarkSlateGray;
        TxtStatutTest.Text = "Recherche en cours sur le réseau Wi-Fi / LAN (port 3306)...";
        try
        {
            var serveurs = await AppSettingsManager.DetecterServeursMySqlLanAsync();
            if (serveurs.Count == 0)
            {
                TxtStatutTest.Foreground = Brushes.Firebrick;
                TxtStatutTest.Text = "Aucun serveur MySQL détecté sur le réseau local. Vérifiez que XAMPP MySQL est démarré et que le port 3306 est ouvert dans le pare-feu du PC serveur.";
                CboServeursDetectes.Visibility = Visibility.Collapsed;
                return;
            }

            CboServeursDetectes.ItemsSource = serveurs;
            CboServeursDetectes.SelectedIndex = 0;
            CboServeursDetectes.Visibility = Visibility.Visible;
            TxtServeur.Text = serveurs[0];
            TxtStatutTest.Foreground = Brushes.SeaGreen;
            TxtStatutTest.Text = $"{serveurs.Count} serveur(s) MySQL détecté(s) : {string.Join(", ", serveurs)}. Cliquez sur 'Tester' ou 'Enregistrer et se connecter'.";
        }
        finally
        {
            BtnDetecter.IsEnabled = true;
        }
    }

    private void CboServeursDetectes_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CboServeursDetectes.SelectedItem is string ip)
            TxtServeur.Text = ip;
    }

    private async void BtnTester_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var p = LireFormulaire();
            TxtStatutTest.Foreground = Brushes.DarkSlateGray;
            TxtStatutTest.Text = $"Test de connexion vers {p.Serveur}:{p.Port}...";
            var (ok, msg) = await AppSettingsManager.TesterConnexionDetailleeAsync(p.ConstruireChaineConnexion());
            TxtStatutTest.Foreground = ok ? Brushes.SeaGreen : Brushes.Firebrick;
            TxtStatutTest.Text = msg;
        }
        catch (Exception ex)
        {
            TxtStatutTest.Foreground = Brushes.Firebrick;
            TxtStatutTest.Text = ex.Message;
        }
    }

    private async void BtnEnregistrer_Click(object sender, RoutedEventArgs e)
    {
        BtnEnregistrer.IsEnabled = false;
        try
        {
            var p = LireFormulaire();
            var cs = p.ConstruireChaineConnexion();
            var (ok, msg) = await AppSettingsManager.TesterConnexionDetailleeAsync(cs);
            if (!ok)
            {
                TxtStatutTest.Foreground = Brushes.Firebrick;
                TxtStatutTest.Text = msg;
                return;
            }

            AppSettingsManager.Enregistrer(p);
            ChaineConnexionValidee = cs;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            TxtStatutTest.Foreground = Brushes.Firebrick;
            TxtStatutTest.Text = ex.Message;
        }
        finally
        {
            BtnEnregistrer.IsEnabled = true;
        }
    }

    private void BtnQuitter_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
