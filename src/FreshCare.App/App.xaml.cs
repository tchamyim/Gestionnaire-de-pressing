using System.Windows;
using FreshCare.App.ViewModels;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;
using FreshCare.Infrastructure.Configuration;
using FreshCare.Infrastructure.IA;
using FreshCare.Infrastructure.Notifications;
using FreshCare.Infrastructure.Persistence;
using FreshCare.Infrastructure.Vision;
using FreshCare.Infrastructure.Vocal;

namespace FreshCare.App;

public partial class App : Application
{
    private GeminiInteractionsClient? _gemini;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        FreshCareConfiguration configuration;
        try
        {
            configuration = FreshCareConfiguration.Charger();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Configuration Fresh & Care requise", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown(2);
            return;
        }

        try
        {
            var connections = new MySqlConnectionFactory(configuration.MySqlConnectionString);
            var authentification = new AuthentificationMySqlService(connections);
            var login = new LoginWindow(authentification);
            if (login.ShowDialog() != true || login.Session is null)
            {
                Shutdown();
                return;
            }

            var session = login.Session;
            var audit = new AuditMySqlSink(connections);
            var visionLocale = new MoteurVisionLocal();
            _gemini = GeminiInteractionsClient.TryCreateFromConfiguration();
            var vision = new ServiceVisionHybride(
                visionLocale,
                _gemini is null ? null : new MoteurGeminiCloud(_gemini));
            var serviceLivraison = new LivraisonService(
                new LivraisonMySqlRepository(connections),
                new EmployeActiviteMySqlProvider(connections),
                new LivraisonCommandeMySqlGateway(connections),
                audit);
            var serviceVocal = new ServiceVocalNayaHybride(
                new MoteurVocalWindows(),
                _gemini is null ? null : new MoteurGeminiAudio(_gemini));
            var email = new SmtpNotificateurEmail(configuration);
            var executeurNaya = new NayaMySqlActionExecutor(connections, email);
            var mainWindow = new MainWindow();
            await mainWindow.ConfigurerModulesAsync(
                new DeliveriesViewModel(serviceLivraison, new LivraisonViewDataMySqlProvider(connections), session.Id, session.Role),
                new PhotoSearchViewModel(vision, new PhotoSearchCandidateMySqlProvider(connections)),
                new NayaViewModel(serviceVocal, new CaptureMicrophoneNAudio(), executeurNaya, audit, session.Id),
                session);
            MainWindow = mainWindow;
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Impossible de démarrer Fresh & Care.\n\n{ex.Message}", "Erreur de démarrage", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _gemini?.Dispose();
        base.OnExit(e);
    }
}
