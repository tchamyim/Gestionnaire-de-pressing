using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;
using FreshCare.Infrastructure;
using FreshCare.Infrastructure.Data;
using FreshCare.Infrastructure.Documents;
using FreshCare.Infrastructure.Email;
using FreshCare.Infrastructure.IA;
using FreshCare.Infrastructure.Persistence;
using FreshCare.Infrastructure.Vision;
using FreshCare.Infrastructure.Vocal;
using DataMySqlFactory = FreshCare.Infrastructure.Data.MySqlConnectionFactory;
using PersistenceMySqlFactory = FreshCare.Infrastructure.Persistence.MySqlConnectionFactory;

namespace FreshCare.App;

/// <summary>
/// Conteneur léger d'intégration réunissant les 5 modules (Josiane, Nadia, Dylan, Junior, Dorcas)
/// sur la même connexion MySQL XAMPP centrale.
/// </summary>
public sealed class FreshCareAppServices : IDisposable
{
    public DataMySqlFactory MySqlFactory { get; }
    private readonly GeminiInteractionsClient? _gemini;

    // Module 1 — Josiane (Socle, Sécurité, Licence, Audit)
    public IRepository<Employe> RepoEmployes { get; }
    public IRepository<Licence> RepoLicences { get; }
    public IRepository<JournalAudit> RepoAudit { get; }
    public AuditService AuditService { get; }
    public AuthService AuthService { get; }
    public LicenceService LicenceService { get; }

    // Module 2 — Nadia (Clients, Tarifs, Dépôts)
    public IRepository<Client> RepoClients { get; }
    public IRepository<TarifReference> RepoTarifs { get; }
    public ClientService ClientService { get; }
    public TarifService TarifService { get; }
    public PressingService PressingService { get; }

    // Module 3 — Dylan (Atelier, Qualité, Incidents, Machines & Stocks)
    public IRepository<Commande> RepoCommandes { get; }
    public IRepository<Incident> RepoIncidents { get; }
    public IRepository<Machine> RepoMachines { get; }
    public IRepository<Consommable> RepoConsommables { get; }
    public IMouvementsConsommablesRepository RepoMouvementsConsommables { get; }
    public AtelierService AtelierService { get; }
    public IncidentService IncidentService { get; }
    public RessourcesService RessourcesService { get; }

    // Module 4 — Junior (Caisse, PDF/QR HMAC, Email SMTP, Dashboard LINQ)
    public IRepository<Paiement> RepoPaiements { get; }
    public IRepository<MouvementCaisse> RepoMouvementsCaisse { get; }
    public ISignatureHmac SignatureHmac { get; }
    public IServicePdfQr ServicePdfQr { get; }
    public INotificateurEmail NotificateurEmail { get; }
    public CaisseService CaisseService { get; }
    public DashboardService DashboardService { get; }
    public VerificationQrService VerificationQrService { get; }

    // Module 5 — Dorcas (Livraisons, Webcam OpenCV, IA Vision, Naya Vocal)
    public LivraisonService LivraisonService { get; }
    public ILivraisonViewDataProvider LivraisonViewData { get; }
    public IServiceVision ServiceVision { get; }
    public IPhotoArticleIndexeur PhotoArticleIndexeur { get; }
    public IPhotoSearchCandidateProvider PhotoSearchCandidates { get; }
    public IServiceVocalNaya ServiceVocalNaya { get; }
    public ICaptureMicrophone CaptureMicrophone { get; }
    public INayaActionExecutor NayaActionExecutor { get; }
    public INayaAuditSink NayaAuditSink { get; }

    public FreshCareAppServices(DataMySqlFactory factory)
    {
        MySqlFactory = factory;
        var persistenceFactory = new PersistenceMySqlFactory(factory.ChaineConnexion);
        var parametresSmtp = ParametresSmtp.DepuisConfiguration();
        var sectionSecurite = ConfigurationLocale.LireSection("Securite");
        string? cleConfiguree = sectionSecurite is { ValueKind: System.Text.Json.JsonValueKind.Object } sec
            && sec.TryGetProperty("CleHmacQr", out var propCle)
            ? propCle.GetString()
            : null;

        // Module 1
        RepoEmployes = new EmployeRepositoryMySql(factory);
        RepoLicences = new LicenceRepositoryMySql(factory);
        RepoAudit = new AuditRepositoryMySql(factory);
        AuditService = new AuditService(RepoAudit);
        AuthService = new AuthService(RepoEmployes, AuditService);
        LicenceService = new LicenceService(RepoLicences, AuditService, () => factory.ObtenirHeureServeurAsync());

        // Module 3 repositories (partagés avec M2 & M4)
        RepoCommandes = new CommandeRepositoryMySql(factory);
        RepoIncidents = new IncidentRepositoryMySql(factory);
        RepoMachines = new MachineRepositoryMySql(factory);
        RepoConsommables = new ConsommableRepositoryMySql(factory);
        RepoMouvementsConsommables = new MouvementConsommableRepositoryMySql(factory);

        // Module 2
        RepoClients = new ClientRepositoryMySql(factory);
        RepoTarifs = new TarifReferenceRepositoryMySql(factory);
        Func<int?, string, string, Task> auditCallback = (empId, action, details)
            => AuditService.EnregistrerAsync(empId, action, details);
        ClientService = new ClientService(RepoClients, RepoCommandes);
        TarifService = new TarifService(RepoTarifs, auditCallback);
        PressingService = new PressingService(RepoCommandes, RepoClients, auditCallback);

        // Module 4
        RepoPaiements = new PaiementRepositoryMySql(factory);
        RepoMouvementsCaisse = new MouvementCaisseRepositoryMySql(factory);
        string cleHmac = !string.IsNullOrWhiteSpace(cleConfiguree) && cleConfiguree.Length >= HmacQrHelper.LongueurMinimaleCle
            ? cleConfiguree
            : "FreshCare-Yaounde-2026-CleHmac-Secrete-Par-Defaut";
        SignatureHmac = new HmacQrHelper(cleHmac);
        ServicePdfQr = new ServicePdfQr(SignatureHmac);
        NotificateurEmail = new NotificateurEmailSmtp(parametresSmtp);
        CaisseService = new CaisseService(RepoCommandes, RepoPaiements, RepoMouvementsCaisse, AuditService, SignatureHmac);
        DashboardService = new DashboardService(RepoClients, RepoCommandes, RepoPaiements, RepoIncidents, RepoConsommables, RepoMachines, RepoTarifs);
        VerificationQrService = new VerificationQrService(SignatureHmac, RepoCommandes, RepoPaiements, RepoClients, AuditService);

        // Module 3 services (branchés avec RepoClients + NotificateurEmail pour e-mail auto Prête & fidélité RG-04)
        AtelierService = new AtelierService(RepoCommandes, RepoIncidents, AuditService, RepoClients, NotificateurEmail);
        IncidentService = new IncidentService(RepoIncidents, AuditService);
        RessourcesService = new RessourcesService(RepoMachines, RepoConsommables, RepoMouvementsConsommables, AuditService);

        // Module 5
        var auditSink = new AuditMySqlSink(persistenceFactory);
        NayaAuditSink = auditSink;
        _gemini = GeminiInteractionsClient.TryCreateFromConfiguration();
        ServiceVision = new ServiceVisionHybride(
            new MoteurVisionLocal(),
            _gemini is null ? null : new MoteurGeminiCloud(_gemini));
        PhotoArticleIndexeur = new PhotoArticleService(
            new PhotoArticleMySqlRepository(persistenceFactory),
            ServiceVision);
        LivraisonService = new LivraisonService(
            new LivraisonMySqlRepository(persistenceFactory),
            new EmployeActiviteMySqlProvider(persistenceFactory),
            new LivraisonCommandeMySqlGateway(persistenceFactory),
            auditSink);
        LivraisonViewData = new LivraisonViewDataMySqlProvider(persistenceFactory);
        PhotoSearchCandidates = new PhotoSearchCandidateMySqlProvider(persistenceFactory);
        ServiceVocalNaya = new ServiceVocalNayaHybride(
            new MoteurVocalWindows(),
            _gemini is null ? null : new MoteurGeminiAudio(_gemini));
        CaptureMicrophone = new CaptureMicrophoneNAudio();
        NayaActionExecutor = new NayaMySqlActionExecutor(persistenceFactory, NotificateurEmail);
    }

    public void Dispose()
    {
        _gemini?.Dispose();
    }
}
