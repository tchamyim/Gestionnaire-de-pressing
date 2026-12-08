// [T4.10] Junior — Module 4 : tests xUnit des requêtes LINQ du dashboard et du rapport Z
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Services;

namespace FreshCare.Tests;

public sealed class DashboardLinqTests
{
    private static readonly DateTime Maintenant = new(2026, 12, 8, 15, 0, 0);

    private static readonly List<Client> Clients =
    [
        new ClientParticulier { Id = 1, Nom = "NGO", Prenom = "Marie", Telephone = "699 11 22 33" },
        new ClientProfessionnel { Id = 2, Nom = "DJEUGA", RaisonSociale = "Hôtel Djeuga", NumeroContribuable = "M012600001234A", Telephone = "677 44 55 66" }
    ];

    // ───────────── Test 5 : requêtes LINQ des retards et rapport Z exacts ─────────────
    [Fact]
    public void RequetesLinq_RetardsEtRapportZ_SontExactes()
    {
        // Retards : seules les commandes encore à l'atelier et dont la date promise est dépassée.
        List<Commande> commandes =
        [
            NouvelleCommande(1, 1, StatutCommande.EnLavage, retraitPrevu: Maintenant.AddHours(-30)),       // 30 h de retard
            NouvelleCommande(2, 2, StatutCommande.ControleQualite, retraitPrevu: Maintenant.AddHours(-2)), // 2 h de retard
            NouvelleCommande(3, 1, StatutCommande.Prete, retraitPrevu: Maintenant.AddDays(-3)),           // prête : pas un retard atelier
            NouvelleCommande(4, 2, StatutCommande.EnRepassage, retraitPrevu: Maintenant.AddHours(5)),     // dans les temps
            NouvelleCommande(5, 1, StatutCommande.Annulee, retraitPrevu: Maintenant.AddDays(-5))          // annulée : ignorée
        ];

        IReadOnlyList<CommandeEnRetard> retards = DashboardService.ListerRetards(commandes, Clients, Maintenant);

        Assert.Equal(new[] { "CMD-2026-0001", "CMD-2026-0002" }, retards.Select(r => r.Numero)); // le plus en retard d'abord
        Assert.Equal("Marie NGO", retards[0].NomClient);
        Assert.Equal(TimeSpan.FromHours(30), retards[0].Retard);

        // Rapport Z : 2 paiements espèces, 1 Mobile Money, 1 carte + 1 entrée et 1 sortie manuelles.
        List<Paiement> paiementsDuJour =
        [
            NouveauPaiement(1, ModePaiement.Especes, 10_000m, heure: 9),
            NouveauPaiement(2, ModePaiement.Especes, 2_500m, heure: 11),
            NouveauPaiement(3, ModePaiement.MobileMoney, 7_000m, heure: 12),
            NouveauPaiement(4, ModePaiement.CarteBancaire, 4_000m, heure: 14)
        ];
        List<MouvementCaisse> mouvements =
        [
            new(1, 1, Maintenant.Date.AddHours(8), TypeMouvementCaisse.Entree, 20_000m, "Fond de caisse"),
            new(2, 1, Maintenant.Date.AddHours(13), TypeMouvementCaisse.Sortie, 3_000m, "Achat lessive")
        ];

        RapportCaisseZ rapport = CaisseService.ConstruireRapportZ(DateOnly.FromDateTime(Maintenant), Maintenant,
            paiementsDuJour, mouvements, soldeOuverture: 5_000m);

        Assert.Equal(4, rapport.NombrePaiements);
        Assert.Equal(23_500m, rapport.TotalEncaisse);
        Assert.Equal(12_500m, rapport.TotalEspeces);
        Assert.Equal(11_000m, rapport.TotalElectronique);
        Assert.Equal(4, rapport.DetailParMode.Count);                                          // les 4 modes…
        Assert.Equal(0m, rapport.DetailParMode.Single(l => l.Mode == ModePaiement.Virement).Montant); // … même à 0
        Assert.Equal(34_500m, rapport.SoldeClotureEspeces);                                    // 5 000 + 12 500 + 20 000 − 3 000
    }

    // ───────────── Test bonus : indicateurs et graphique 7 jours ─────────────
    [Fact]
    public void IndicateursEtGraphique7Jours_SontExacts()
    {
        List<Commande> commandes =
        [
            NouvelleCommande(1, 1, StatutCommande.Prete, retraitPrevu: Maintenant, prix: 6_000m, nombreArticles: 3),
            NouvelleCommande(2, 2, StatutCommande.EnLavage, retraitPrevu: Maintenant.AddDays(1), prix: 10_000m),
            NouvelleCommande(3, 2, StatutCommande.Livree, retraitPrevu: Maintenant.AddDays(-2), prix: 4_000m),
            NouvelleCommande(4, 1, StatutCommande.Annulee, retraitPrevu: Maintenant, prix: 9_000m)
        ];
        List<Paiement> paiements =
        [
            NouveauPaiement(1, ModePaiement.Especes, 6_000m, heure: 9, commandeId: 1),
            NouveauPaiement(2, ModePaiement.MobileMoney, 4_000m, heure: 10, commandeId: 2, ilYAJours: 2),
            NouveauPaiement(3, ModePaiement.CarteBancaire, 4_000m, heure: 11, commandeId: 3, ilYAJours: 10)
        ];

        var parJour = DashboardService.EncaissementsParJour(paiements, Maintenant, 7);

        Assert.Equal(2, DashboardService.CompterTicketsEnCours(commandes));          // prête + en lavage
        Assert.Equal(3, DashboardService.CompterArticlesPrets(commandes));           // 3 articles dans la commande prête
        Assert.Equal(6_000m, DashboardService.CalculerImpayesTotaux(commandes, paiements)); // 10 000 − 4 000 (l'annulée ne compte pas)
        Assert.Equal(10_000m, DashboardService.CalculerEncaissements(paiements, Maintenant, 7));
        Assert.Equal(14_000m, DashboardService.CalculerEncaissements(paiements, Maintenant, 30));
        Assert.Equal(7, parJour.Count);                                              // 7 barres, même les jours à 0
        Assert.Equal(6_000m, parJour[^1].Montant);                                   // aujourd'hui
        Assert.Equal(4_000m, parJour[^3].Montant);                                   // avant-hier
        Assert.Equal(0m, parJour[0].Montant);
    }

    // ───────────── Outils ─────────────
    private static Commande NouvelleCommande(int id, int clientId, StatutCommande statut, DateTime retraitPrevu,
        decimal prix = 5_000m, int nombreArticles = 1) => new()
    {
        Id = id,
        Numero = $"CMD-2026-{id:D4}",
        ClientId = clientId,
        Statut = statut,
        DateDepot = retraitPrevu.AddDays(-2),
        DateRetraitPrevue = retraitPrevu,
        Articles = Enumerable.Range(1, nombreArticles)
            .Select(n => (ArticlePressing)new VetementCourant
            {
                Code = $"A{n}",
                Designation = "Chemise",
                Quantite = 1,
                PrixUnitaire = prix / nombreArticles
            })
            .ToList()
    };

    private static Paiement NouveauPaiement(int id, ModePaiement mode, decimal montant, int heure,
        int commandeId = 1, int ilYAJours = 0) =>
        new(id, commandeId, EmployeId: 1, Maintenant.Date.AddDays(-ilYAJours).AddHours(heure), montant, mode, "signature");
}
