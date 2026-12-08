using System.Windows;
using FreshCare.App.Views;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;
using FreshCare.Infrastructure.Data;

namespace FreshCare.App;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var factory = MySqlConnectionFactory.ChargerDepuisFichier();
            if (!await factory.TesterConnexionAsync())
            {
                MessageBox.Show("Impossible de se connecter à MySQL (XAMPP).\nVérifiez que MySQL est démarré dans XAMPP Control Panel.",
                    "Connexion MySQL", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
                return;
            }

            var repoEmployes = new EmployeRepositoryMySql(factory);
            var repoLicences = new LicenceRepositoryMySql(factory);
            var repoAudit = new AuditRepositoryMySql(factory);

            var auditService = new AuditService(repoAudit);
            var authService = new AuthService(repoEmployes, auditService);
            var licenceService = new LicenceService(repoLicences, auditService, () => factory.ObtenirHeureServeurAsync());

            // 1. Créer un compte Admin par défaut si la table employes est vide
            var employes = await repoEmployes.ListerToutAsync();
            if (employes.Count == 0)
            {
                await authService.CreerEmployeAsync(
                    "ADM-001", "BOUGUIA", "Josiane", "699000000",
                    "fresh.care@gmail.com", "admin", "Admin123!", RoleEmploye.Admin);
            }

            // 2. Vérifier la licence / essai serveur (SELECT NOW())
            var empreinte = $"POSTE-{Environment.MachineName}";
            var etatLicence = await licenceService.VerifierAccesAsync(empreinte);

            if (!etatLicence.EstAutorise)
            {
                var fenLicence = new LicenceWindow(licenceService, empreinte, etatLicence.Message);
                if (fenLicence.ShowDialog() != true)
                {
                    Shutdown();
                    return;
                }
                etatLicence = await licenceService.VerifierAccesAsync(empreinte);
            }

            // 3. Ouvrir l'écran de connexion (2 colonnes Fresh & Care)
            var loginWin = new LoginWindow(authService, etatLicence.Message);
            if (loginWin.ShowDialog() != true || loginWin.EmployeConnecte is null)
            {
                Shutdown();
                return;
            }

            // 4. Ouvrir la fenêtre principale filtrée selon le rôle
            var main = new MainWindow();
            main.InitialiserSession(loginWin.EmployeConnecte, etatLicence.Message, repoEmployes, authService, auditService);
            MainWindow = main;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            main.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur au démarrage : {ex.Message}", "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
}