// DÉMO LOCALE (Junior) — ne pas committer sur main : assemble les services du module 4 avec des dépôts en mémoire.
// Dans la vraie application, Josiane fournit les RepositoryMySql<T> (T1.3) et l'AuditService (T1.5).
using System.IO;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;
using FreshCare.Infrastructure;
using FreshCare.Infrastructure.Documents;
using FreshCare.Infrastructure.Email;

namespace FreshCare.App.Demo;

public sealed class ServicesDemo
{
    /// <summary>Employé « connecté » pour la démo (dans l'application : session de LoginWindow).</summary>
    public const int EmployeConnecte = 1;

    // Clé de DÉMONSTRATION uniquement. En vrai : section « Securite » de appsettings.local.json (jamais sur GitHub).
    private const string CleDemo = "cle-de-demonstration-fresh-and-care-NE-PAS-UTILISER-EN-PRODUCTION";

    public RepositoryDemo<Client> Clients { get; } = new();
    public RepositoryDemo<Commande> Commandes { get; } = new();
    public RepositoryDemo<Paiement> Paiements { get; } = new();
    public RepositoryDemo<MouvementCaisse> Mouvements { get; } = new();
    public RepositoryDemo<JournalAudit> Journal { get; } = new();
    public RepositoryDemo<Incident> Incidents { get; } = new();
    public RepositoryDemo<Consommable> Consommables { get; } = new();
    public RepositoryDemo<Machine> Machines { get; } = new();
    public RepositoryDemo<TarifReference> Tarifs { get; } = new();

    public HmacQrHelper Hmac { get; }
    public AuditService Audit { get; }
    public CaisseService Caisse { get; }
    public DashboardService Dashboard { get; }
    public VerificationQrService Verification { get; }
    public IServicePdfQr Pdf { get; }
    public INotificateurEmail? Notificateur { get; }

    /// <summary>Texte affiché en bas de la barre latérale (clé utilisée, e-mail actif ou non).</summary>
    public string ResumeConfiguration { get; }

    public ServicesDemo()
    {
        string origineCle;
        string? cleConfig = null;
        ParametresSmtp smtp = new();
        try
        {
            cleConfig = ConfigurationLocale.LireTexte("Securite", "CleHmacQr");
            smtp = ParametresSmtp.DepuisConfiguration();
        }
        catch (InvalidOperationException)
        {
            // appsettings.local.json mal formé : on continue en mode démo.
        }

        if (cleConfig is { Length: >= HmacQrHelper.LongueurMinimaleCle })
        {
            Hmac = new HmacQrHelper(cleConfig);
            origineCle = "Clé HMAC : appsettings.local.json";
        }
        else
        {
            Hmac = new HmacQrHelper(CleDemo);
            origineCle = "Clé HMAC : clé de démonstration";
        }

        Audit = new AuditService(Journal);
        Caisse = new CaisseService(Commandes, Paiements, Mouvements, Audit, Hmac);
        Dashboard = new DashboardService(Clients, Commandes, Paiements, Incidents, Consommables, Machines, Tarifs);
        Verification = new VerificationQrService(Hmac, Commandes, Paiements, Clients, Audit);
        Pdf = new ServicePdfQr(Hmac, ChargerIdentite());
        Notificateur = smtp.EstConfigure ? new NotificateurEmailSmtp(smtp) : null;

        ResumeConfiguration = $"{origineCle}\nE-mail : {(Notificateur is null ? "non configuré" : smtp.Utilisateur)}";

        DonneesDemo.Remplir(this);
    }

    /// <summary>Utilise le logo de Josiane (Assets/fresh-care-logo.png) s'il est copié à côté de l'exe.</summary>
    private static IdentitePressing ChargerIdentite()
    {
        string logo = Path.Combine(AppContext.BaseDirectory, "Assets", "fresh-care-logo.png");
        return File.Exists(logo)
            ? IdentitePressing.ParDefaut with { LogoPng = File.ReadAllBytes(logo) }
            : IdentitePressing.ParDefaut;
    }
}
