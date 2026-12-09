using System.Windows;
using FreshCare.App.Views;
using FreshCare.Core.Modele;
using FreshCare.Infrastructure.Data;

namespace FreshCare.App;

public partial class App : Application
{
    private FreshCareAppServices? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            while (true)
            {
                var parametres = AppSettingsManager.Charger();
                var chaineConnexion = parametres.ConstruireChaineConnexion();
                var (ok, messageDiag) = await AppSettingsManager.TesterConnexionDetailleeAsync(chaineConnexion);

                if (!ok)
                {
                    var configDialog = new DatabaseConfigDialog(messageDiag);
                    if (configDialog.ShowDialog() != true || string.IsNullOrWhiteSpace(configDialog.ChaineConnexionValidee))
                    {
                        Shutdown();
                        return;
                    }
                    parametres = AppSettingsManager.Charger();
                    chaineConnexion = configDialog.ChaineConnexionValidee;
                }

                _services?.Dispose();
                var factory = new MySqlConnectionFactory(chaineConnexion);
                _services = new FreshCareAppServices(factory);

                // 1. Créer un compte Admin par défaut si la table employes est vide
                var employes = await _services.RepoEmployes.ListerToutAsync();
                if (employes.Count == 0)
                {
                    await _services.AuthService.CreerEmployeAsync(
                        "ADM-001", "BOUGUIA", "Josiane", "699000000",
                        "fresh.care@gmail.com", "admin", "Admin123!", RoleEmploye.Admin);
                }

                // 2. Vérifier la licence / essai serveur (SELECT NOW()) avec empreinte matérielle unique du poste
                var empreinte = Core.Services.LicenceB2BHelper.CalculerEmpreintePoste();
                var etatLicence = await _services.LicenceService.VerifierAccesAsync(empreinte);

                if (!etatLicence.EstAutorise)
                {
                    var fenLicence = new LicenceWindow(_services.LicenceService, empreinte, etatLicence.Message);
                    if (fenLicence.ShowDialog() != true)
                    {
                        Shutdown();
                        return;
                    }
                    etatLicence = await _services.LicenceService.VerifierAccesAsync(empreinte);
                }

                // 3. Ouvrir l'écran de connexion (avec possibilité de changer de serveur réseau)
                var loginWin = new LoginWindow(_services.AuthService, etatLicence.Message, parametres.Serveur);
                var connecte = loginWin.ShowDialog() == true;

                if (loginWin.ChangementServeurDemande)
                {
                    var configDialog = new DatabaseConfigDialog("Choisissez l'adresse IP du PC serveur de votre établissement ou cliquez sur 'Détecter le serveur'.");
                    configDialog.ShowDialog();
                    continue;
                }

                if (!connecte || loginWin.EmployeConnecte is null)
                {
                    Shutdown();
                    return;
                }

                // 4. Ouvrir la fenêtre principale unifiée filtrée selon le rôle ET le forfait de licence
                var forfaitActif = Core.Services.LicenceB2BHelper.DeterminerForfait(
                    etatLicence.LicenceActive?.CleActivation, etatLicence.EstEssai);
                var main = new MainWindow();
                main.InitialiserSession(loginWin.EmployeConnecte, etatLicence.Message, _services, forfaitActif);
                MainWindow = main;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                main.Show();
                break;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur au démarrage de Fresh & Care :\n{ex.Message}", "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
