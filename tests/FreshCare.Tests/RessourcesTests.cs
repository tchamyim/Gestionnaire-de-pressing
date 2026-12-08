using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;

namespace FreshCare.Tests;

public sealed class RessourcesTests
{
    [Fact]
    public async Task SortieStock_RefuseUneQuantiteSuperieureAuDisponible()
    {
        var consommable = new Consommable("Lessive", "L", 2m, 1m) { Id = 1 };
        var depot = new RepositoryMemoire<Consommable>(c => c.Id, (c, id) => c.Id = id);
        await depot.AjouterAsync(consommable);
        var service = CreerService(consommables: depot);

        var erreur = await Assert.ThrowsAsync<StockInsuffisantException>(
            () => service.EnregistrerSortieAsync(consommable.Id, 2.5m, "Nettoyage quotidien", WorkflowAtelierTests.CreerEmploye()));

        Assert.Equal(2m, erreur.Disponible);
        Assert.Equal(2m, consommable.QuantiteStock);
    }

    [Fact]
    public async Task ObtenirAlertesStock_RetourneLesStocksAuSeuilOuEnDessous()
    {
        var depot = new RepositoryMemoire<Consommable>(c => c.Id, (c, id) => c.Id = id);
        await depot.AjouterAsync(new Consommable("Lessive", "L", 5m, 5m));
        await depot.AjouterAsync(new Consommable("Détachant", "L", 2m, 4m));
        await depot.AjouterAsync(new Consommable("Housses", "pièce", 12m, 4m));
        var service = CreerService(consommables: depot);

        var alertes = await service.ObtenirAlertesStock();

        Assert.Equal(2, alertes.Count);
        Assert.All(alertes, c => Assert.True(c.EstEnAlerte));
    }

    private static RessourcesService CreerService(IRepository<Consommable>? consommables = null)
    {
        var depotMachines = new RepositoryMemoire<Machine>(m => m.Id, (m, id) => m.Id = id);
        var depotConsommables = consommables ?? new RepositoryMemoire<Consommable>(c => c.Id, (c, id) => c.Id = id);
        var audit = new AuditService(new WorkflowAtelierTests.JournalAuditMemoire());
        return new RessourcesService(depotMachines, depotConsommables, new MouvementsMemoire(), audit);
    }

    private sealed class MouvementsMemoire : IMouvementsConsommablesRepository
    {
        public Task<decimal> EnregistrerMouvementAsync(MouvementConsommable mouvement)
            => Task.FromResult(mouvement.Quantite);
        public Task<List<MouvementConsommable>> ListerToutAsync()
            => Task.FromResult(new List<MouvementConsommable>());
    }
}
