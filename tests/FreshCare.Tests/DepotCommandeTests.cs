using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Services;

namespace FreshCare.Tests;

public class DepotCommandeTests
{
    [Fact]
    public async Task PressingService_CreerCommandeExpress_AppliqueMajoration30PourcentDelai24hEtRemise()
    {
        var clientRepo = new RepositoryMemoire<Client>(c => c.Id, (c, id) => c.Id = id);
        var commandeRepo = new RepositoryMemoire<Commande>(c => c.Id, (c, id) => c.Id = id);

        var auditLog = new List<string>();
        var service = new PressingService(
            commandeRepo,
            clientRepo,
            (_, action, details) =>
            {
                auditLog.Add($"{action}: {details}");
                return Task.CompletedTask;
            });

        var clientId = await clientRepo.AjouterAsync(new ClientParticulier
        {
            Nom = "Ndiaye",
            Prenom = "Awa",
            Telephone = "677112233",
            PointsFidelite = 120 // 10 % de remise fidélité
        });

        var articles = new ArticlePressing[]
        {
            new VetementCourant { Code = "CHEM-01", Designation = "Chemise", Quantite = 2, PrixUnitaire = 1000m }, // 2 000
            new TextileDelicat { Code = "COST-01", Designation = "Costume", Quantite = 1, PrixBase = 4000m, CoefficientDelicat = 1.25m }, // 5 000
            new LingeMaison { Code = "COUE-01", Designation = "Couette", PoidsKg = 2m, PrixAuKg = 1500m } // 3 000
        };

        var dateDepot = new DateTime(2026, 12, 8, 10, 0, 0);
        var commande = await service.CreerCommandeAsync(
            clientId,
            articles,
            estExpress: true,
            modeRestitution: ModeRestitution.Livraison,
            fraisLivraison: 1000m,
            employeCreateurId: 1,
            acompteInitial: 5000m,
            dateDepot: dateDepot);

        // Sous-total polymorphe = 2000 + 5000 + 3000 = 10 000
        // Express (+30 %) = 3 000
        // Remise 10 % sur (10 000 + 3 000) = 1 300
        // Total = 10 000 + 3 000 - 1 300 + 1 000 = 12 700
        Assert.Equal("CMD-2026-0001", commande.Numero);
        Assert.Equal(dateDepot.AddHours(24), commande.DateRetraitPrevue);
        Assert.Equal(10000m, commande.SousTotal);
        Assert.Equal(3000m, commande.MajorationExpress);
        Assert.Equal(1300m, commande.MontantRemise);
        Assert.Equal(12700m, commande.MontantTotal);
        Assert.Equal(5000m, commande.MontantPaye);
        Assert.Equal(7700m, commande.ResteAPayer);
        Assert.Equal(StatutPaiement.PartiellementPayee, commande.StatutPaiement);
        Assert.Single(auditLog);
    }

    [Fact]
    public async Task PressingService_CreerCommandeNormale_FixeDelai48hEtNumerotationSequentielle()
    {
        var clientRepo = new RepositoryMemoire<Client>(c => c.Id, (c, id) => c.Id = id);
        var commandeRepo = new RepositoryMemoire<Commande>(c => c.Id, (c, id) => c.Id = id);
        var service = new PressingService(commandeRepo, clientRepo);

        var clientId = await clientRepo.AjouterAsync(new ClientParticulier
        {
            Nom = "Fopa",
            Prenom = "Brice",
            Telephone = "699112233"
        });

        var dateDepot = new DateTime(2026, 12, 8, 9, 0, 0);
        var c1 = await service.CreerCommandeAsync(
            clientId,
            [new VetementCourant { Code = "PANT-01", Designation = "Pantalon", Quantite = 1, PrixUnitaire = 1200m }],
            estExpress: false,
            ModeRestitution.Comptoir,
            0m,
            1,
            dateDepot: dateDepot);

        var c2 = await service.CreerCommandeAsync(
            clientId,
            [new VetementCourant { Code = "CHEM-01", Designation = "Chemise", Quantite = 1, PrixUnitaire = 1000m }],
            estExpress: false,
            ModeRestitution.Comptoir,
            0m,
            1,
            dateDepot: dateDepot);

        Assert.Equal("CMD-2026-0001", c1.Numero);
        Assert.Equal("CMD-2026-0002", c2.Numero);
        Assert.Equal(dateDepot.AddHours(48), c1.DateRetraitPrevue);
        Assert.Equal(0m, c1.MajorationExpress);
    }

    [Fact]
    public async Task PressingService_CreerCommandeSansArticle_LeveCommandeInvalideException()
    {
        var clientRepo = new RepositoryMemoire<Client>(c => c.Id, (c, id) => c.Id = id);
        var commandeRepo = new RepositoryMemoire<Commande>(c => c.Id, (c, id) => c.Id = id);
        var service = new PressingService(commandeRepo, clientRepo);

        var clientId = await clientRepo.AjouterAsync(new ClientParticulier
        {
            Nom = "Tchoumi",
            Prenom = "Claire",
            Telephone = "677998877"
        });

        await Assert.ThrowsAsync<CommandeInvalideException>(() => service.CreerCommandeAsync(
            clientId,
            [],
            estExpress: false,
            ModeRestitution.Comptoir,
            0m,
            1));
    }

    [Fact]
    public void Commande_EstEnRetard_VraiUniquementSiDateDepasseeEtNonTerminee()
    {
        var cmdEnRetard = new Commande
        {
            Numero = "CMD-2026-0010",
            DateRetraitPrevue = DateTime.Now.AddHours(-3),
            Statut = StatutCommande.EnRepassage
        };
        Assert.True(cmdEnRetard.EstEnRetard);

        cmdEnRetard.Statut = StatutCommande.Livree;
        Assert.False(cmdEnRetard.EstEnRetard);

        var cmdAnnulee = new Commande
        {
            Numero = "CMD-2026-0011",
            DateRetraitPrevue = DateTime.Now.AddHours(-5),
            Statut = StatutCommande.Annulee
        };
        Assert.False(cmdAnnulee.EstEnRetard);
    }

    [Fact]
    public async Task TarifService_ModificationParNonAdmin_LeveAccesRefuseException()
    {
        var tarifRepo = new RepositoryMemoire<TarifReference>(t => t.Id, (t, id) => t.Id = id);
        var service = new TarifService(tarifRepo);

        var tarif = new TarifReference(0, "CHEM-01", "Chemise", CategorieArticle.Courant, 1000m);

        await Assert.ThrowsAsync<AccesRefuseException>(
            () => service.AjouterTarifAsync(tarif, RoleEmploye.Reception));

        var id = await service.AjouterTarifAsync(tarif, RoleEmploye.Admin, employeId: 1);
        Assert.True(id > 0);
        Assert.Single(await service.ListerTarifsAsync());
    }

    [Fact]
    public void Commande_GenererResumeTexte_ContientNumeroArticlesEtTotaux()
    {
        var cmd = new Commande
        {
            Numero = "CMD-2026-0042",
            NomClient = "Awa Ndiaye",
            EstExpress = true,
            Articles =
            [
                new VetementCourant
                {
                    Code = "CHEM-01",
                    Designation = "Chemise blanche",
                    Quantite = 2,
                    PrixUnitaire = 1000m,
                    Observations = "Bouton manquant au col"
                }
            ]
        };

        var resume = cmd.GenererResumeTexte();

        Assert.Contains("CMD-2026-0042", resume);
        Assert.Contains("Awa Ndiaye", resume);
        Assert.Contains("Chemise blanche", resume);
        Assert.Contains("Bouton manquant au col", resume);
        Assert.Contains("EXPRESS", resume);
        Assert.Contains("2", resume);
    }
}
