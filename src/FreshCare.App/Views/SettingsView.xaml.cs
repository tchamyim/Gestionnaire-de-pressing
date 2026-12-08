using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FreshCare.Infrastructure.Data;

namespace FreshCare.App.Views;

public partial class SettingsView : UserControl
{
    private readonly ParametresApplication _parametres;

    public SettingsView()
    {
        InitializeComponent();
        _parametres = AppSettingsManager.Charger();

        var ipLocale = AppSettingsManager.ObtenirIpLocalePrincipale();
        TxtIpLocaleInfo.Text = $"Adresse IP de CE poste sur le Wi-Fi : {ipLocale} (à partager aux coéquipiers si ce PC héberge XAMPP)";

        TxtServeur.Text = _parametres.Serveur;
        TxtPort.Text = _parametres.Port.ToString();
        TxtBase.Text = _parametres.BaseDeDonnees;
        TxtUser.Text = _parametres.Utilisateur;
        TxtPassword.Password = _parametres.MotDePasse;

        TxtCleHmac.Text = _parametres.CleHmacQr;
        TxtGeminiKey.Password = _parametres.GeminiApiKey;

        TxtSmtpHote.Text = _parametres.SmtpHote;
        TxtSmtpPort.Text = _parametres.SmtpPort.ToString();
        TxtSmtpNom.Text = _parametres.SmtpExpediteurNom;
        TxtSmtpUser.Text = _parametres.SmtpUtilisateur;
        TxtSmtpPass.Password = _parametres.SmtpMotDePasse;
    }

    private ParametresApplication LireEtValider()
    {
        if (string.IsNullOrWhiteSpace(TxtServeur.Text))
            throw new InvalidOperationException("Champ 'Serveur / Adresse IP' manquant (ex. localhost ou 192.168.1.15).");
        if (!int.TryParse(TxtPort.Text.Trim(), out var port) || port <= 0 || port > 65535)
            throw new InvalidOperationException("Le port MySQL doit être un entier valide (ex. 3306).");
        if (string.IsNullOrWhiteSpace(TxtBase.Text))
            throw new InvalidOperationException("Champ 'Base de données' manquant (ex. freshcare_db).");
        if (string.IsNullOrWhiteSpace(TxtUser.Text))
            throw new InvalidOperationException("Champ 'Utilisateur MySQL' manquant (ex. freshcare_app ou root).");
        if (string.IsNullOrWhiteSpace(TxtCleHmac.Text) || TxtCleHmac.Text.Trim().Length < 32)
            throw new InvalidOperationException("La clé secrète HMAC doit contenir au moins 32 caractères.");
        if (!int.TryParse(TxtSmtpPort.Text.Trim(), out var smtpPort) || smtpPort <= 0 || smtpPort > 65535)
            throw new InvalidOperationException("Le port SMTP doit être un entier valide (ex. 587 ou 465).");

        _parametres.Serveur = TxtServeur.Text.Trim();
        _parametres.Port = port;
        _parametres.BaseDeDonnees = TxtBase.Text.Trim();
        _parametres.Utilisateur = TxtUser.Text.Trim();
        _parametres.MotDePasse = TxtPassword.Password;
        _parametres.CleHmacQr = TxtCleHmac.Text.Trim();
        _parametres.GeminiApiKey = TxtGeminiKey.Password.Trim();
        _parametres.SmtpHote = TxtSmtpHote.Text.Trim();
        _parametres.SmtpPort = smtpPort;
        _parametres.SmtpExpediteurNom = TxtSmtpNom.Text.Trim();
        _parametres.SmtpUtilisateur = TxtSmtpUser.Text.Trim();
        _parametres.SmtpMotDePasse = TxtSmtpPass.Password;
        return _parametres;
    }

    private async void BtnDetecterLan_Click(object sender, RoutedEventArgs e)
    {
        BtnDetecterLan.IsEnabled = false;
        TxtResultatMySql.Foreground = Brushes.DarkSlateGray;
        TxtResultatMySql.Text = "Scan du réseau local (port 3306) en cours...";
        try
        {
            var serveurs = await AppSettingsManager.DetecterServeursMySqlLanAsync();
            if (serveurs.Count == 0)
            {
                TxtResultatMySql.Foreground = Brushes.Firebrick;
                TxtResultatMySql.Text = "Aucun serveur MySQL détecté sur le réseau local (port 3306).";
                CboServeursLan.Visibility = Visibility.Collapsed;
                return;
            }

            CboServeursLan.ItemsSource = serveurs;
            CboServeursLan.SelectedIndex = 0;
            CboServeursLan.Visibility = Visibility.Visible;
            TxtServeur.Text = serveurs[0];
            TxtResultatMySql.Foreground = Brushes.SeaGreen;
            TxtResultatMySql.Text = $"Serveur(s) trouvé(s) : {string.Join(", ", serveurs)}.";
        }
        finally
        {
            BtnDetecterLan.IsEnabled = true;
        }
    }

    private void CboServeursLan_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CboServeursLan.SelectedItem is string ip)
            TxtServeur.Text = ip;
    }

    private async void BtnTesterMySql_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var p = LireEtValider();
            TxtResultatMySql.Foreground = Brushes.DarkSlateGray;
            TxtResultatMySql.Text = $"Test vers {p.Serveur}:{p.Port}...";
            var (ok, msg) = await AppSettingsManager.TesterConnexionDetailleeAsync(p.ConstruireChaineConnexion());
            TxtResultatMySql.Foreground = ok ? Brushes.SeaGreen : Brushes.Firebrick;
            TxtResultatMySql.Text = msg;
        }
        catch (Exception ex)
        {
            TxtResultatMySql.Foreground = Brushes.Firebrick;
            TxtResultatMySql.Text = ex.Message;
        }
    }

    private void BtnEnregistrerTout_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var p = LireEtValider();
            AppSettingsManager.Enregistrer(p);
            TxtStatutSauvegarde.Foreground = Brushes.SeaGreen;
            TxtStatutSauvegarde.Text = "Paramètres enregistrés dans appsettings.local.json ! Redémarrez l'application pour appliquer une nouvelle IP MySQL.";
        }
        catch (Exception ex)
        {
            TxtStatutSauvegarde.Foreground = Brushes.Firebrick;
            TxtStatutSauvegarde.Text = ex.Message;
        }
    }
}
