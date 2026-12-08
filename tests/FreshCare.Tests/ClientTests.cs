using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Services;

namespace FreshCare.Tests;

public class ClientTests
{
    [Theory]
    [InlineData(0, 0.00)]
    [InlineData(99, 0.00)]
    [InlineData(100, 0.10)]
    [InlineData(240, 0.10)]
    public void ClientParticulier_CalculerTauxRemise_AppliqueDixPourcentDesCentPoints(
        int points, decimal tauxAttendu)
    {
        var client = new ClientParticulier
        {
            Nom = "Ndiaye",
            Prenom = "Awa",
            Telephone = "677112233",
            PointsFidelite = points
        };

        Assert.Equal("Awa Ndiaye", client.ObtenirNomComplet());
        Assert.Equal(tauxAttendu, client.CalculerTauxRemise());
        Assert.False(client.PeutRetirerACredit(0m));
    }

    [Theory]
    [InlineData(100000, 50000, true)]
    [InlineData(100000, 100000, true)]
    [InlineData(100000, 120000, false)]
    [InlineData(0, 0, false)]
    public void ClientProfessionnel_PeutRetirerACredit_RespectePlafondCredit(
        decimal plafond, decimal encours, bool autoriseAttendu)
    {
        var pro = new ClientProfessionnel
        {
            Nom = "Kamga",
            RaisonSociale = "Hôtel Mont Fébé",
            NumeroContribuable = "M0123456789A",
            Telephone = "699887766",
            TauxRemiseNegocie = 0.15m,
            PlafondCredit = plafond
        };

        Assert.Equal("Hôtel Mont Fébé", pro.ObtenirNomComplet());
        Assert.Equal(0.15m, pro.CalculerTauxRemise());
        Assert.Equal(autoriseAttendu, pro.PeutRetirerACredit(encours));
    }

    [Fact]
    public void ClientProfessionnel_RemiseSuperieureA25Pourcent_LeveException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ClientProfessionnel
        {
            Nom = "Kamga",
            RaisonSociale = "Hôtel Mont Fébé",
            NumeroContribuable = "M0123456789A",
            Telephone = "699887766",
            TauxRemiseNegocie = 0.30m
        });
    }

    [Fact]
    public async Task ClientService_SupprimerClient_RefuseSiCommandeEnCoursOuImpayeeEtAutoriseSinon()
    {
        var clientRepo = new RepositoryMemoire<Client>(c => c.Id, (c, id) => c.Id = id);
        var commandeRepo = new RepositoryMemoire<Commande>(c => c.Id, (c, id) => c.Id = id);
        var service = new ClientService(clientRepo, commandeRepo);

        var client = new ClientParticulier
        {
            Nom = "Mbarga",
            Prenom = "Paul",
            Telephone = "655001122"
        };
        var clientId = await service.AjouterClientAsync(client);

        var commande = new Commande
        {
            Numero = "CMD-2026-0001",
            ClientId = clientId,
            Statut = StatutCommande.EnLavage,
            Articles =
            [
                new VetementCourant
                {
                    Code = "CHEM-01",
                    Designation = "Chemise",
                    Quantite = 2,
                    PrixUnitaire = 1000m
                }
            ]
        };
        await commandeRepo.AjouterAsync(commande);

        // Bloqué : commande en cours et impayée
        await Assert.ThrowsAsync<SuppressionClientImpossibleException>(() => service.SupprimerClientAsync(clientId));

        // Livrée mais encore impayée : toujours bloqué
        commande.Statut = StatutCommande.Livree;
        await Assert.ThrowsAsync<SuppressionClientImpossibleException>(() => service.SupprimerClientAsync(clientId));

        // Soldée et livrée : suppression autorisée
        commande.MontantPaye = commande.MontantTotal;
        await service.SupprimerClientAsync(clientId);
        Assert.Empty(await service.ListerClientsAsync());
    }

    [Fact]
    public async Task ClientService_RechercherClients_TrouveParNomTelephoneEtRaisonSociale()
    {
        var clientRepo = new RepositoryMemoire<Client>(c => c.Id, (c, id) => c.Id = id);
        var commandeRepo = new RepositoryMemoire<Commande>(c => c.Id, (c, id) => c.Id = id);
        var service = new ClientService(clientRepo, commandeRepo);

        await service.AjouterClientAsync(new ClientParticulier
        {
            Nom = "Ndiaye",
            Prenom = "Awa",
            Telephone = "677112233",
            Adresse = new Adresse("Rue 1204", "Bastos", "Yaoundé")
        });
        await service.AjouterClientAsync(new ClientProfessionnel
        {
            Nom = "Tchami",
            RaisonSociale = "Clinique Espoir",
            NumeroContribuable = "NIU-9988",
            Telephone = "699445566"
        });

        Assert.Single(await service.RechercherClientsAsync("Awa"));
        Assert.Single(await service.RechercherClientsAsync("699445566"));
        Assert.Single(await service.RechercherClientsAsync("Clinique"));
    }
}
