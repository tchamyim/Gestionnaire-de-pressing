// [T4.6] Junior — Module 4 : objets renvoyés par DashboardService (lecture seule)
namespace FreshCare.Core.Modele;

/// <summary>Total encaissé un jour donné (une barre du graphique 7 jours).</summary>
public sealed record EncaissementJour(DateOnly Jour, decimal Montant, int NombrePaiements);

/// <summary>Nombre de commandes à une étape de l'atelier et part en % (barres de progression).</summary>
public sealed record RepartitionEtape(StatutCommande Etape, int Nombre, double Pourcentage);

/// <summary>Commande dont la date de retrait promise est dépassée alors qu'elle est encore à l'atelier.</summary>
public sealed record CommandeEnRetard(int CommandeId, string Numero, string NomClient, DateTime DateRetraitPrevue,
    StatutCommande Statut, TimeSpan Retard);

/// <summary>Ligne du tableau « Tickets récents ».</summary>
public sealed record TicketResume(int CommandeId, string Numero, string NomClient, DateTime DateDepot,
    StatutCommande Statut, bool EstExpress, decimal MontantTotal, decimal ResteAPayer);

public enum NiveauAlerte { Critique, Attention, Information }

public enum CategorieAlerte { Retard, Incident, Stock, Machine }

/// <summary>Alerte affichée dans le panneau « Alertes » du dashboard.</summary>
public sealed record AlerteDashboard(NiveauAlerte Niveau, CategorieAlerte Categorie, string Titre, string Detail);

/// <summary>Tous les indicateurs du dashboard, calculés en une seule fois.</summary>
public sealed record StatistiquesDashboard(
    DateTime DateCalcul,
    int ClientsActifs,
    int TicketsEnCours,
    int ArticlesPrets,
    decimal ImpayesTotaux,
    decimal Encaissements7Jours,
    decimal Encaissements30Jours,
    IReadOnlyList<EncaissementJour> EncaissementsParJour,
    IReadOnlyList<RepartitionEtape> RepartitionAtelier,
    IReadOnlyList<CommandeEnRetard> Retards,
    IReadOnlyList<TicketResume> TicketsRecents,
    IReadOnlyList<AlerteDashboard> Alertes);
