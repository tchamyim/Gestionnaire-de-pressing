// [T4.6] Junior — Module 4 : Service Statistiques & Dashboard (LINQ)
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>
/// Calcule tous les indicateurs du dashboard avec LINQ (Where, GroupBy, Sum, Count, OrderByDescending…).
/// Chaque requête est une méthode statique « pure » : elle reçoit des listes et renvoie un résultat,
/// ce qui permet de la tester avec xUnit sans base de données.
/// </summary>
public sealed class DashboardService(
    IRepository<Client> clients,
    IRepository<Commande> commandes,
    IRepository<Paiement> paiements,
    IRepository<Incident> incidents,
    IRepository<Consommable> consommables,
    IRepository<Machine> machines,
    IRepository<TarifReference> tarifs,
    TimeProvider? horloge = null)
{
    /// <summary>Étapes affichées dans les barres de progression (ordre du workflow de l'atelier).</summary>
    public static readonly IReadOnlyList<StatutCommande> EtapesAtelier =
    [
        StatutCommande.Deposee, StatutCommande.EnLavage, StatutCommande.EnBlanchiment, StatutCommande.EnSechage,
        StatutCommande.EnRepassage, StatutCommande.ControleQualite, StatutCommande.Prete
    ];

    private readonly TimeProvider _horloge = horloge ?? TimeProvider.System;

    /// <summary>Charge les données depuis MySQL puis calcule tous les indicateurs.</summary>
    public async Task<StatistiquesDashboard> CalculerStatistiquesAsync()
    {
        // Chargement l'un après l'autre : un DbContext EF Core refuse deux requêtes en parallèle.
        var lesClients = await clients.ObtenirTousAsync();
        var lesCommandes = await commandes.ObtenirTousAsync();
        var lesPaiements = await paiements.ObtenirTousAsync();
        var lesIncidents = await incidents.RechercherAsync(i => i.Statut != StatutIncident.Resolu);
        var lesConsommables = await consommables.ObtenirTousAsync();
        var lesMachines = await machines.ObtenirTousAsync();
        DateTime maintenant = _horloge.GetLocalNow().DateTime;

        var retards = ListerRetards(lesCommandes, lesClients, maintenant);

        return new StatistiquesDashboard(
            DateCalcul: maintenant,
            ClientsActifs: CompterClientsActifs(lesCommandes, maintenant),
            TicketsEnCours: CompterTicketsEnCours(lesCommandes),
            ArticlesPrets: CompterArticlesPrets(lesCommandes),
            ImpayesTotaux: CalculerImpayesTotaux(lesCommandes, lesPaiements),
            Encaissements7Jours: CalculerEncaissements(lesPaiements, maintenant, 7),
            Encaissements30Jours: CalculerEncaissements(lesPaiements, maintenant, 30),
            EncaissementsParJour: EncaissementsParJour(lesPaiements, maintenant, 7),
            RepartitionAtelier: RepartitionParEtape(lesCommandes),
            Retards: retards,
            TicketsRecents: TicketsRecents(lesCommandes, lesClients, lesPaiements),
            Alertes: GenererAlertes(retards, lesIncidents, lesConsommables, lesMachines, lesCommandes));
    }

    /// <summary>Quelques lignes de la grille tarifaire (aperçu sur le dashboard).</summary>
    public async Task<IReadOnlyList<TarifReference>> ObtenirApercuTarifsAsync(int nombre = 6)
    {
        var grille = await tarifs.ObtenirTousAsync();
        return grille.OrderBy(t => t.Categorie).ThenBy(t => t.PrixBase).Take(nombre).ToList();
    }

    // ─────────────────────── Requêtes LINQ (méthodes pures, testables) ───────────────────────

    /// <summary>Clients ayant déposé au moins une commande non annulée sur les N derniers jours.</summary>
    public static int CompterClientsActifs(IEnumerable<Commande> lesCommandes, DateTime maintenant, int jours = 30) =>
        lesCommandes
            .Where(c => c.Statut != StatutCommande.Annulee && c.DateDepot >= maintenant.Date.AddDays(-jours))
            .Select(c => c.ClientId)
            .Distinct()
            .Count();

    /// <summary>Tickets en cours : ni livrés ni annulés (les commandes « Prête » attendent leur retrait).</summary>
    public static int CompterTicketsEnCours(IEnumerable<Commande> lesCommandes) =>
        lesCommandes.Count(c => !c.Statut.EstTerminee);

    /// <summary>Nombre d'ARTICLES (pas de commandes) prêts à être retirés.</summary>
    public static int CompterArticlesPrets(IEnumerable<Commande> lesCommandes) =>
        lesCommandes
            .Where(c => c.Statut == StatutCommande.Prete)
            .Sum(c => c.Articles.Count);

    /// <summary>Total des impayés : pour chaque commande non annulée, total − paiements reçus.</summary>
    public static decimal CalculerImpayesTotaux(IEnumerable<Commande> lesCommandes, IEnumerable<Paiement> lesPaiements)
    {
        Dictionary<int, decimal> payeParCommande = PayeParCommande(lesPaiements);

        return lesCommandes
            .Where(c => c.Statut != StatutCommande.Annulee)
            .Sum(c => Math.Max(0m, c.MontantTotal - payeParCommande.GetValueOrDefault(c.Id)));
    }

    /// <summary>Encaissements des N derniers jours, aujourd'hui inclus (tous modes de paiement).</summary>
    public static decimal CalculerEncaissements(IEnumerable<Paiement> lesPaiements, DateTime maintenant, int jours)
    {
        DateTime debut = maintenant.Date.AddDays(-(jours - 1));
        DateTime fin = maintenant.Date.AddDays(1);

        return lesPaiements
            .Where(p => p.DatePaiement >= debut && p.DatePaiement < fin)
            .Sum(p => p.Montant);
    }

    /// <summary>Une valeur par jour pour le graphique en barres, y compris les jours sans encaissement.</summary>
    public static IReadOnlyList<EncaissementJour> EncaissementsParJour(IEnumerable<Paiement> lesPaiements,
        DateTime maintenant, int jours = 7)
    {
        DateTime debut = maintenant.Date.AddDays(-(jours - 1));
        DateTime fin = maintenant.Date.AddDays(1);

        var totauxParJour = lesPaiements
            .Where(p => p.DatePaiement >= debut && p.DatePaiement < fin)
            .GroupBy(p => DateOnly.FromDateTime(p.DatePaiement))
            .ToDictionary(g => g.Key, g => new EncaissementJour(g.Key, g.Sum(p => p.Montant), g.Count()));

        return Enumerable.Range(0, jours)
            .Select(i => DateOnly.FromDateTime(debut.AddDays(i)))
            .Select(jour => totauxParJour.GetValueOrDefault(jour) ?? new EncaissementJour(jour, 0m, 0))
            .ToList();
    }

    /// <summary>Répartition des commandes par étape de l'atelier (GroupBy sur le statut).</summary>
    public static IReadOnlyList<RepartitionEtape> RepartitionParEtape(IEnumerable<Commande> lesCommandes)
    {
        Dictionary<StatutCommande, int> nombreParStatut = lesCommandes
            .GroupBy(c => c.Statut)
            .ToDictionary(g => g.Key, g => g.Count());

        int total = EtapesAtelier.Sum(etape => nombreParStatut.GetValueOrDefault(etape));

        return EtapesAtelier
            .Select(etape =>
            {
                int nombre = nombreParStatut.GetValueOrDefault(etape);
                double pourcentage = total == 0 ? 0 : Math.Round(100.0 * nombre / total, 1);
                return new RepartitionEtape(etape, nombre, pourcentage);
            })
            .ToList();
    }

    /// <summary>Retard = date de retrait promise dépassée alors que le linge est encore à l'atelier.</summary>
    public static bool EstEnRetard(Commande commande, DateTime maintenant) =>
        commande.Statut.EstEnAtelier && commande.DateRetraitPrevue < maintenant;

    /// <summary>Liste des retards, du plus ancien au plus récent (OrderByDescending sur la durée du retard).</summary>
    public static IReadOnlyList<CommandeEnRetard> ListerRetards(IEnumerable<Commande> lesCommandes,
        IEnumerable<Client> lesClients, DateTime maintenant)
    {
        Dictionary<int, string> noms = NomsClients(lesClients);

        return lesCommandes
            .Where(c => EstEnRetard(c, maintenant))
            .Select(c => new CommandeEnRetard(c.Id, c.Numero, noms.GetValueOrDefault(c.ClientId, "Client inconnu"),
                c.DateRetraitPrevue, c.Statut, maintenant - c.DateRetraitPrevue))
            .OrderByDescending(r => r.Retard)
            .ToList();
    }

    /// <summary>Les derniers tickets déposés, avec le reste à payer de chacun.</summary>
    public static IReadOnlyList<TicketResume> TicketsRecents(IEnumerable<Commande> lesCommandes,
        IEnumerable<Client> lesClients, IEnumerable<Paiement> lesPaiements, int nombre = 6)
    {
        Dictionary<int, string> noms = NomsClients(lesClients);
        Dictionary<int, decimal> payeParCommande = PayeParCommande(lesPaiements);

        return lesCommandes
            .OrderByDescending(c => c.DateDepot)
            .Take(nombre)
            .Select(c => new TicketResume(
                c.Id, c.Numero, noms.GetValueOrDefault(c.ClientId, "Client inconnu"), c.DateDepot, c.Statut,
                c.EstExpress, c.MontantTotal,
                c.Statut == StatutCommande.Annulee ? 0m : Math.Max(0m, c.MontantTotal - payeParCommande.GetValueOrDefault(c.Id))))
            .ToList();
    }

    /// <summary>Alertes : retards, incidents non résolus, stocks bas et machines en panne (les critiques d'abord).</summary>
    public static IReadOnlyList<AlerteDashboard> GenererAlertes(IEnumerable<CommandeEnRetard> retards,
        IEnumerable<Incident> lesIncidents, IEnumerable<Consommable> lesConsommables, IEnumerable<Machine> lesMachines,
        IEnumerable<Commande> lesCommandes)
    {
        Dictionary<int, string> numeros = lesCommandes.ToDictionary(c => c.Id, c => c.Numero);
        var alertes = new List<AlerteDashboard>();

        alertes.AddRange(retards.Select(r => new AlerteDashboard(
            r.Retard.TotalHours >= 24 ? NiveauAlerte.Critique : NiveauAlerte.Attention,
            CategorieAlerte.Retard,
            $"Retard — {r.Numero}",
            $"{r.NomClient} · {FormaterRetard(r.Retard)} · {r.Statut.Libelle}")));

        alertes.AddRange(lesIncidents
            .Where(i => i.Statut != StatutIncident.Resolu)
            .OrderBy(i => i.DateCreation)
            .Select(i => new AlerteDashboard(
                NiveauAlerte.Attention,
                CategorieAlerte.Incident,
                $"Incident — {numeros.GetValueOrDefault(i.CommandeId, $"commande n°{i.CommandeId}")}",
                i.Description)));

        alertes.AddRange(lesConsommables
            .Where(c => c.EstEnAlerte)
            .OrderBy(c => c.QuantiteStock)
            .Select(c => new AlerteDashboard(
                c.QuantiteStock <= 0 ? NiveauAlerte.Critique : NiveauAlerte.Attention,
                CategorieAlerte.Stock,
                $"Stock bas — {c.Nom}",
                $"Reste {c.QuantiteStock:0.##} {c.Unite} (seuil d'alerte : {c.SeuilAlerte:0.##} {c.Unite})")));

        alertes.AddRange(lesMachines
            .Where(m => m.Etat is EtatMachine.EnPanne or EtatMachine.EnMaintenance)
            .Select(m => new AlerteDashboard(
                m.Etat == EtatMachine.EnPanne ? NiveauAlerte.Critique : NiveauAlerte.Information,
                CategorieAlerte.Machine,
                m.Etat == EtatMachine.EnPanne ? $"Machine en panne — {m.Nom}" : $"Machine en maintenance — {m.Nom}",
                $"Référence {m.Reference}")));

        // OrderBy est stable : Critique (0) puis Attention (1) puis Information (2), l'ordre d'origine est conservé.
        return alertes.OrderBy(a => a.Niveau).ToList();
    }

    /// <summary>« 2 j 5 h de retard », « 3 h de retard » ou « 40 min de retard ».</summary>
    public static string FormaterRetard(TimeSpan retard) => retard switch
    {
        { TotalDays: >= 1 } => $"{(int)retard.TotalDays} j {retard.Hours} h de retard",
        { TotalHours: >= 1 } => $"{(int)retard.TotalHours} h de retard",
        _ => $"{Math.Max(1, (int)retard.TotalMinutes)} min de retard"
    };

    // ─────────────────────── Outils internes ───────────────────────

    /// <summary>Montant déjà payé pour chaque commande (GroupBy CommandeId + Sum).</summary>
    private static Dictionary<int, decimal> PayeParCommande(IEnumerable<Paiement> lesPaiements) =>
        lesPaiements
            .GroupBy(p => p.CommandeId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Montant));

    private static Dictionary<int, string> NomsClients(IEnumerable<Client> lesClients) =>
        lesClients.ToDictionary(c => c.Id, c => c.ObtenirNomComplet());
}
