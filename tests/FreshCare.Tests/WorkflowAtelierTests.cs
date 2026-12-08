using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;

namespace FreshCare.Tests;

public sealed class WorkflowAtelierTests
{
    [Fact]
    public void Commande_AutoriseTransitionValideEtRefuseTransitionInterdite()
    {
        var commande = NouvelleCommande();
        commande.ChangerStatut(StatutCommande.EnLavage);
        Assert.Equal(StatutCommande.EnLavage, commande.Statut);
        Assert.Throws<TransitionEtatInvalideException>(() => commande.ChangerStatut(StatutCommande.Prete, "A-12"));
    }

    [Fact]
    public void Commande_RefusePassageApreteSansNumeroDeCintre()
    {
        var commande = NouvelleCommande();
        commande.ChangerStatut(StatutCommande.EnLavage);
        commande.ChangerStatut(StatutCommande.EnSechage);
        commande.ChangerStatut(StatutCommande.EnRepassage);
        commande.ChangerStatut(StatutCommande.ControleQualite);

        Assert.Throws<TransitionEtatInvalideException>(() => commande.ChangerStatut(StatutCommande.Prete));
        commande.ChangerStatut(StatutCommande.Prete, "  RACK-A12  ");
        Assert.Equal("RACK-A12", commande.EmplacementCintre);
    }

    [Fact]
    public async Task RepriseQualite_CreeUnIncidentEtUneTraceAudit()
    {
        var commandes = new RepositoryMemoire<Commande>(c => c.Id, (c, id) => c.Id = id);
        var incidents = new RepositoryMemoire<Incident>(i => i.Id, (i, id) => i.Id = id);
        var journal = new JournalAuditMemoire();
        var commande = NouvelleCommande();
        commande.Id = await commandes.AjouterAsync(commande);
        commande.ChangerStatut(StatutCommande.EnLavage);
        commande.ChangerStatut(StatutCommande.EnSechage);
        commande.ChangerStatut(StatutCommande.EnRepassage);
        commande.ChangerStatut(StatutCommande.ControleQualite);
        var employe = CreerEmploye();
        var service = new AtelierService(commandes, incidents, new AuditService(journal));

        await service.RenvoyerEnRepriseAsync(commande.Id, StatutCommande.EnRepassage, "Faux pli à reprendre", employe);

        var incidentCree = Assert.Single(await incidents.ListerToutAsync());
        Assert.Equal(CategorieIncident.RepriseQualite, incidentCree.Categorie);
        Assert.Contains("Faux pli", incidentCree.Description);
        Assert.Equal(StatutCommande.EnRepassage, (await commandes.ObtenirParIdAsync(commande.Id))!.Statut);
        Assert.Contains(journal.Entrees, e => e.TypeAction == "REPRISE_QUALITE");
    }

    internal static Commande NouvelleCommande() => new()
    {
        Numero = "CMD-2026-0010", ClientId = 2, EmployeCreateurId = 1,
        DateDepot = DateTime.Now, DateRetraitPrevue = DateTime.Now.AddDays(2)
    };

    internal static Employe CreerEmploye() => new()
    {
        Id = 7, Nom = "Ndiaye", Prenom = "Awa", Telephone = "699000000",
        Matricule = "AT-007", Login = "awa.ndiaye", Role = RoleEmploye.Atelier
    };

    internal sealed class JournalAuditMemoire : IRepository<JournalAudit>
    {
        public List<JournalAudit> Entrees { get; } = [];
        public Task<JournalAudit?> ObtenirParIdAsync(int id) => Task.FromResult(Entrees.FirstOrDefault(e => e.Id == id));
        public Task<List<JournalAudit>> ListerToutAsync() => Task.FromResult(Entrees.ToList());
        public Task<int> AjouterAsync(JournalAudit entite) { Entrees.Add(entite); return Task.FromResult(Entrees.Count); }
        public Task MettreAJourAsync(JournalAudit entite) => throw new NotSupportedException();
        public Task SupprimerAsync(int id) => throw new NotSupportedException();
    }
}
