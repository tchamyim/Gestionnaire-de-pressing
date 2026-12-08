using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;

namespace FreshCare.App.Services;

/// <summary>
/// Contexte applicatif autonome en mémoire pour exécuter et tester le module Clients/Tarifs/Dépôts
/// en attendant l'intégration du RepositoryMySql (T1.3).
/// </summary>
public sealed class DemoAppContext
{
    public RoleEmploye RoleActif { get; set; } = RoleEmploye.Admin;
    public int EmployeActifId { get; set; } = 1;

    public ClientService ClientService { get; }
    public TarifService TarifService { get; }
    public PressingService PressingService { get; }

    private DemoAppContext()
    {
        var clientRepo = new LocalMemoryRepository<Client>(c => c.Id, (c, id) => c.Id = id);
        var tarifRepo = new LocalMemoryRepository<TarifReference>(t => t.Id, (t, id) => t.Id = id);
        var commandeRepo = new LocalMemoryRepository<Commande>(c => c.Id, (c, id) => c.Id = id);

        SeedData(clientRepo, tarifRepo, commandeRepo);

        ClientService = new ClientService(clientRepo, commandeRepo);
        TarifService = new TarifService(tarifRepo);
        PressingService = new PressingService(commandeRepo, clientRepo);
    }

    public static DemoAppContext Instance { get; } = new();

    private static void SeedData(
        LocalMemoryRepository<Client> clientRepo,
        LocalMemoryRepository<TarifReference> tarifRepo,
        LocalMemoryRepository<Commande> commandeRepo)
    {
        // Clients de démonstration Yaoundé
        var awa = new ClientParticulier
        {
            Nom = "Ndiaye",
            Prenom = "Awa",
            Telephone = "677 11 22 33",
            WhatsApp = "677 11 22 33",
            Email = "awa.ndiaye@exemple.cm",
            Adresse = new Adresse("Rue 1204", "Bastos", "Yaoundé", "Face pharmacie du Soleil"),
            PreferencesLavage = "Sans javel, repassage doux sur soie",
            PointsFidelite = 120
        };
        var brice = new ClientParticulier
        {
            Nom = "Fopa",
            Prenom = "Brice",
            Telephone = "699 45 78 12",
            Email = "brice.fopa@exemple.cm",
            Adresse = new Adresse("Avenue Kennedy", "Centre-Ville", "Yaoundé"),
            PreferencesLavage = "Amidon léger sur cols de chemise",
            PointsFidelite = 40
        };
        var hotel = new ClientProfessionnel
        {
            Nom = "Kamga",
            RaisonSociale = "Hôtel Mont Fébé",
            NumeroContribuable = "M0123456789A",
            Telephone = "222 21 40 02",
            WhatsApp = "699 88 77 66",
            Email = "intendance@montfebe.cm",
            Adresse = new Adresse("Montée Mont Fébé", "Mont Fébé", "Yaoundé", "Entrée principale"),
            PreferencesLavage = "Désinfection haute température pour draps",
            TauxRemiseNegocie = 0.15m,
            PlafondCredit = 250000m
        };

        clientRepo.AjouterAsync(awa).GetAwaiter().GetResult();
        clientRepo.AjouterAsync(brice).GetAwaiter().GetResult();
        clientRepo.AjouterAsync(hotel).GetAwaiter().GetResult();

        // Grille tarifaire officielle (alignée sur database/freshcare_schema.sql)
        var tarifs = new[]
        {
            new TarifReference(0, "CHEM-01", "Chemise / Chemisier", CategorieArticle.Courant, 1000m, 1.00m),
            new TarifReference(0, "PANT-01", "Pantalon classique", CategorieArticle.Courant, 1200m, 1.00m),
            new TarifReference(0, "TSHT-01", "T-shirt / Polo", CategorieArticle.Courant, 800m, 1.00m),
            new TarifReference(0, "COST-01", "Costume 2 pièces", CategorieArticle.Delicat, 4000m, 1.25m),
            new TarifReference(0, "ROBE-01", "Robe de soirée / Soie", CategorieArticle.Delicat, 3500m, 1.30m),
            new TarifReference(0, "COUE-01", "Couette / Couverture (kg)", CategorieArticle.Maison, 1500m, 1.00m),
            new TarifReference(0, "RIDE-01", "Rideaux (kg)", CategorieArticle.Maison, 1200m, 1.00m)
        };
        foreach (var t in tarifs)
            tarifRepo.AjouterAsync(t).GetAwaiter().GetResult();

        // Commandes initiales pour alimenter l'historique et tester RG-11
        var cmd1 = new Commande
        {
            Numero = "CMD-2026-0001",
            ClientId = awa.Id,
            NomClient = awa.ObtenirNomComplet(),
            EmployeCreateurId = 1,
            DateDepot = DateTime.Now.AddDays(-2),
            DateRetraitPrevue = DateTime.Now.AddDays(-1),
            EstExpress = false,
            ModeRestitution = ModeRestitution.Comptoir,
            Statut = StatutCommande.EnRepassage,
            TauxRemiseApplique = awa.CalculerTauxRemise(),
            MontantPaye = 2000m,
            Articles =
            [
                new VetementCourant { Id = 1, Code = "CHEM-01", Designation = "Chemise blanche", Quantite = 2, PrixUnitaire = 1000m, Observations = "Bouton manquant au poignet" },
                new TextileDelicat { Id = 2, Code = "ROBE-01", Designation = "Robe en soie", Quantite = 1, PrixBase = 3500m, CoefficientDelicat = 1.30m, Matiere = "Soie" }
            ]
        };

        var cmd2 = new Commande
        {
            Numero = "CMD-2026-0002",
            ClientId = hotel.Id,
            NomClient = hotel.ObtenirNomComplet(),
            EmployeCreateurId = 1,
            DateDepot = DateTime.Now.AddDays(-1),
            DateRetraitPrevue = DateTime.Now.AddHours(12),
            EstExpress = true,
            ModeRestitution = ModeRestitution.Livraison,
            FraisLivraison = 2500m,
            Statut = StatutCommande.Prete,
            EmplacementCintre = "RACK-A04",
            TauxRemiseApplique = hotel.CalculerTauxRemise(),
            MontantPaye = 0m,
            Articles =
            [
                new LingeMaison { Id = 3, Code = "COUE-01", Designation = "Couettes King Size", PoidsKg = 12m, PrixAuKg = 1500m }
            ]
        };

        commandeRepo.AjouterAsync(cmd1).GetAwaiter().GetResult();
        commandeRepo.AjouterAsync(cmd2).GetAwaiter().GetResult();
    }

    private sealed class LocalMemoryRepository<T>(Func<T, int> obtenirId, Action<T, int> definirId) : IRepository<T>
        where T : class
    {
        private readonly List<T> _items = [];
        private int _nextId = 1;

        public Task<T?> ObtenirParIdAsync(int id)
            => Task.FromResult(_items.FirstOrDefault(x => obtenirId(x) == id));

        public Task<List<T>> ListerToutAsync()
            => Task.FromResult(_items.ToList());

        public Task<int> AjouterAsync(T entite)
        {
            var id = obtenirId(entite);
            if (id <= 0)
            {
                id = _nextId++;
                definirId(entite, id);
            }
            else if (id >= _nextId)
            {
                _nextId = id + 1;
            }
            _items.Add(entite);
            return Task.FromResult(id);
        }

        public Task MettreAJourAsync(T entite)
        {
            var id = obtenirId(entite);
            var idx = _items.FindIndex(x => obtenirId(x) == id);
            if (idx >= 0)
                _items[idx] = entite;
            return Task.CompletedTask;
        }

        public Task SupprimerAsync(int id)
        {
            _items.RemoveAll(x => obtenirId(x) == id);
            return Task.CompletedTask;
        }
    }
}
