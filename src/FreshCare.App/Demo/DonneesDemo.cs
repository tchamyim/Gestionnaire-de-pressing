// DÉMO LOCALE (Junior) — ne pas committer sur main : jeu de données réaliste (dates relatives à aujourd'hui).
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Clients;

namespace FreshCare.App.Demo;

public static class DonneesDemo
{
    public static void Remplir(ServicesDemo s)
    {
        DateTime j = DateTime.Today;
        int numero = 100;
        int code = 0;

        // ───────────── Grille tarifaire ─────────────
        foreach (var (categorie, designation, traitement, prix, unite) in new[]
        {
            ("Courant", "Chemise", TypeTraitement.Lavage, 1000m, "pièce"),
            ("Courant", "Pantalon / jean", TypeTraitement.Lavage, 1200m, "pièce"),
            ("Courant", "Costume 2 pièces", TypeTraitement.NettoyageASec, 4500m, "pièce"),
            ("Courant", "Boubou / kaba", TypeTraitement.Lavage, 2500m, "pièce"),
            ("Délicat", "Robe de soirée", TypeTraitement.NettoyageASec, 4000m, "pièce"),
            ("Maison", "Draps et linge de lit", TypeTraitement.Lavage, 800m, "kg"),
            ("Maison", "Couette 2 places", TypeTraitement.Lavage, 6000m, "pièce"),
            ("Maison", "Rideaux", TypeTraitement.Lavage, 1000m, "kg")
        })
        {
            s.Tarifs.Ajouter(new TarifReference(0, categorie, designation, traitement, prix, unite));
        }

        // ───────────── Clients (fictifs) ─────────────
        Client aicha = s.Clients.Ajouter(new ClientParticulier { Prenom = "Aïcha", Nom = "MBALLA", Telephone = "+237 6 99 12 34 56", Email = "aicha.mballa@example.com", PointsFidelite = 120, Adresse = new Adresse("Rue 1.024", "Bastos", "Yaoundé") });
        Client paul = s.Clients.Ajouter(new ClientParticulier { Prenom = "Paul", Nom = "NJOYA", Telephone = "+237 6 77 45 10 22", Email = "paul.njoya@example.com", PointsFidelite = 30 });
        Client brigitte = s.Clients.Ajouter(new ClientParticulier { Prenom = "Brigitte", Nom = "ATANGANA", Telephone = "+237 6 55 31 88 04" });
        Client herve = s.Clients.Ajouter(new ClientParticulier { Prenom = "Hervé", Nom = "TCHOUA", Telephone = "+237 6 90 02 17 63", PointsFidelite = 60 });
        Client carine = s.Clients.Ajouter(new ClientParticulier { Prenom = "Carine", Nom = "FOTSO", Telephone = "+237 6 98 76 54 32", Email = "carine.fotso@example.com", PointsFidelite = 150 });
        Client palmiers = s.Clients.Ajouter(new ClientProfessionnel { RaisonSociale = "Résidence Les Palmiers", NIU = "M012345678901X", Telephone = "+237 2 22 20 11 00", Email = "intendance@example.com", TauxRemiseNegocie = 0.15m, PlafondCredit = 200_000m, Adresse = new Adresse("Avenue Kennedy", "Centre-ville", "Yaoundé") });
        Client terrasse = s.Clients.Ajouter(new ClientProfessionnel { RaisonSociale = "Restaurant La Terrasse", NIU = "P098765432109Y", Telephone = "+237 6 51 00 42 42", TauxRemiseNegocie = 0.10m, PlafondCredit = 100_000m });
        Client samuel = s.Clients.Ajouter(new ClientParticulier { Prenom = "Samuel", Nom = "NGUEMA", Telephone = "+237 6 70 33 21 90" });

        // Date exacte : T(-1, 9, 30) = hier à 09:30.
        DateTime T(int jours, int heure, int minute = 0) => j.AddDays(jours).AddHours(heure).AddMinutes(minute);

        // ───────────── Outils de saisie ─────────────
        VetementCourant V(string designation, decimal prix, int quantite = 1, string? observations = null) =>
            new() { Code = $"A{++code}", Designation = designation, PrixUnitaire = prix, Quantite = quantite, Observations = observations, Traitement = TypeTraitement.Lavage };

        TextileDelicat D(string designation, decimal prixBase, string matiere, string? observations = null) =>
            new() { Code = $"A{++code}", Designation = designation, PrixBase = prixBase, Matiere = matiere, Observations = observations, Traitement = TypeTraitement.NettoyageASec };

        LingeMaison L(string designation, decimal poidsKg, decimal prixAuKg, string? observations = null) =>
            new() { Code = $"A{++code}", Designation = designation, PoidsKg = poidsKg, PrixAuKg = prixAuKg, Observations = observations, Traitement = TypeTraitement.Lavage };

        Commande Cmd(Client client, DateTime depot, DateTime retrait, StatutCommande statut, bool express = false,
            string? cintre = null, decimal fraisLivraison = 0m, params ArticlePressing[] articles) =>
            s.Commandes.Ajouter(new Commande
            {
                Numero = $"CMD-{depot.Year}-{++numero:D4}",
                ClientId = client.Id,
                EmployeId = ServicesDemo.EmployeConnecte,
                DateDepot = depot,
                DateRetraitPrevue = retrait,
                Statut = statut,
                EstExpress = express,
                EmplacementCintre = cintre,
                FraisLivraison = fraisLivraison,
                ModeRestitution = fraisLivraison > 0 ? ModeRestitution.Livraison : ModeRestitution.Comptoir,
                TauxRemise = client.CalculerTauxRemise(),
                Articles = [.. articles]
            });

        // Même signature que CaisseService : le QR des reçus de démo est vérifiable.
        void Payer(Commande commande, decimal? montant, ModePaiement mode, DateTime date)
        {
            date = new DateTime((date.Ticks + TimeSpan.TicksPerMinute / 2) / TimeSpan.TicksPerMinute * TimeSpan.TicksPerMinute);
            decimal dejaPaye = s.Paiements.ObtenirTousAsync().Result.Where(p => p.CommandeId == commande.Id).Sum(p => p.Montant);
            decimal aPayer = montant ?? commande.MontantTotal - dejaPaye;
            var brouillon = new Paiement(0, commande.Id, ServicesDemo.EmployeConnecte, date, aPayer, mode, "");
            string signature = s.Hmac.GenererSignatureHmac(ContenuQr.PourRecu(brouillon, commande.Numero).Payload);
            s.Paiements.Ajouter(brouillon with { SignatureQrHmac = signature });
        }

        // ───────────── Commandes et paiements (null = solde complet) ─────────────
        Commande c1 = Cmd(aicha, T(-9, 9, 18), T(-7, 17), StatutCommande.Livree, articles: [V("Chemise", 1000, 3), V("Pantalon", 1200, 2)]);
        Payer(c1, 3000, ModePaiement.Especes, T(-9, 9, 24));
        Payer(c1, null, ModePaiement.MobileMoney, T(-7, 16, 42));

        Commande c2 = Cmd(palmiers, T(-8, 8, 45), T(-6, 12), StatutCommande.Livree, fraisLivraison: 1500,
            articles: [L("Draps (lot)", 12.5m, 800), L("Serviettes de bain", 6, 700), V("Nappe", 1500, 8)]);
        Payer(c2, null, ModePaiement.Virement, T(-6, 11));

        Commande c3 = Cmd(paul, T(-6, 17, 12), T(-4, 17), StatutCommande.Livree,
            articles: [D("Robe de soirée", 4000, "Soie", "Perle décousue au col"), V("Costume 2 pièces", 4500)]);
        Payer(c3, 5000, ModePaiement.Especes, T(-6, 17, 15));
        Payer(c3, null, ModePaiement.Carte, T(-4, 17, 30));

        Cmd(brigitte, T(-5, 10), T(-3, 17), StatutCommande.Annulee, articles: [V("Veste", 2500)]);

        Commande c5 = Cmd(terrasse, T(-5, 14, 30), T(-4, 14, 30), StatutCommande.Livree, express: true,
            articles: [V("Tablier", 800, 12), V("Veste de cuisinier", 1500, 6)]);
        Payer(c5, null, ModePaiement.MobileMoney, T(-3, 10, 12));

        Commande c6 = Cmd(herve, T(-4, 9, 6), T(-2, 18), StatutCommande.Prete, cintre: "B-12",
            articles: [V("Boubou brodé", 2500, 1, "Broderie fragile"), V("Chemise", 1000, 2)]);
        Payer(c6, 2000, ModePaiement.Especes, T(-4, 9, 9));

        Commande c7 = Cmd(carine, T(-3, 11, 42), T(-1, 17), StatutCommande.Prete, cintre: "A-03",
            articles: [D("Kaba en wax", 3000, "Coton wax"), V("Pantalon", 1200)]);
        Payer(c7, null, ModePaiement.MobileMoney, T(-3, 11, 45));

        Commande c8 = Cmd(samuel, T(-3, 16), T(-1, 12), StatutCommande.EnRepassage,
            articles: [V("Couette 2 places", 6000), V("Rideaux (paire)", 3500, 1, "Tache de rouille")]);
        Payer(c8, 5000, ModePaiement.Especes, T(-3, 16, 6));

        Commande c9 = Cmd(aicha, T(-2, 9, 30), T(0, 8), StatutCommande.EnSechage, express: true,
            articles: [V("Chemise", 1000, 5), V("Pantalon", 1200, 2)]);
        Payer(c9, 4000, ModePaiement.Carte, T(-2, 9, 36));

        Cmd(palmiers, T(-2, 10, 15), T(1, 12), StatutCommande.EnLavage, fraisLivraison: 1500,
            articles: [L("Draps (lot)", 18, 800), L("Taies d'oreiller", 4, 800), V("Peignoir", 2000, 10)]);

        Commande c11 = Cmd(paul, T(-1, 8, 48), T(1, 17), StatutCommande.ControleQualite,
            articles: [V("Costume 3 pièces", 6000), D("Cravate", 600, "Soie", "Ne pas repasser fort")]);
        Payer(c11, 3000, ModePaiement.Especes, T(-1, 8, 51));

        Commande c12 = Cmd(brigitte, T(-1, 15, 18), T(1, 17), StatutCommande.EnBlanchiment,
            articles: [V("Nappe blanche", 1500, 4, "Taches de vin"), V("Serviettes de table", 300, 12)]);
        Payer(c12, 2000, ModePaiement.MobileMoney, T(-1, 15, 21));

        Cmd(terrasse, T(-1, 18), T(2, 12), StatutCommande.Deposee,
            articles: [V("Tablier", 800, 10), V("Torchon", 300, 20)]);

        Commande c14 = Cmd(herve, T(0, 8, 30), T(2, 17), StatutCommande.Deposee,
            articles: [V("Jean", 1200, 3), V("Polo", 900, 4)]);
        Payer(c14, 3000, ModePaiement.Especes, T(0, 8, 33));

        Commande c15 = Cmd(carine, T(0, 9, 45), T(1, 9, 45), StatutCommande.EnLavage, express: true,
            articles: [D("Robe de mariée", 16000, "Satin et dentelle", "Traîne à manipuler avec soin")]);
        Payer(c15, 10000, ModePaiement.MobileMoney, T(0, 9, 48));

        Commande c16 = Cmd(samuel, T(0, 10, 18), T(2, 17), StatutCommande.Deposee,
            articles: [V("Chemise", 1000, 2), V("Pantalon", 1200)]);
        Payer(c16, null, ModePaiement.Especes, T(0, 10, 21));

        Cmd(aicha, T(-6, 12), T(-4, 17), StatutCommande.Prete, cintre: "C-07",
            articles: [V("Manteau", 3500), V("Écharpe", 700)]);

        Commande c18 = Cmd(palmiers, T(-1, 9), T(1, 10), StatutCommande.EnLivraison, fraisLivraison: 1500,
            articles: [L("Draps (lot)", 10, 800)]);
        Payer(c18, null, ModePaiement.Virement, T(-1, 9, 12));

        // ───────────── Tiroir-caisse ─────────────
        s.Mouvements.Ajouter(new MouvementCaisse(0, 1, T(-1, 7, 54), TypeMouvementCaisse.Entree, 20000, "Fond de caisse"));
        s.Mouvements.Ajouter(new MouvementCaisse(0, 1, T(-1, 18, 30), TypeMouvementCaisse.Sortie, 25000, "Versement en banque"));
        s.Mouvements.Ajouter(new MouvementCaisse(0, 1, T(0, 7, 48), TypeMouvementCaisse.Entree, 15000, "Fond de caisse"));
        s.Mouvements.Ajouter(new MouvementCaisse(0, 1, T(0, 11, 6), TypeMouvementCaisse.Sortie, 3500, "Achat lessive et cintres"));

        // ───────────── Atelier : incidents, stocks, machines (données de Dylan) ─────────────
        s.Incidents.Ajouter(new Incident { CommandeId = c8.Id, EmployeId = 2, Categorie = CategorieIncident.Tache, Description = "Tache de rouille persistante sur les rideaux après 2 lavages.", DateCreation = T(-1, 10) });
        s.Incidents.Ajouter(new Incident { CommandeId = c3.Id, EmployeId = 2, Categorie = CategorieIncident.Reclamation, Description = "Cliente : perle décousue au retrait, reprise demandée.", Statut = StatutIncident.EnCours, DateCreation = T(-3, 15) });
        s.Incidents.Ajouter(new Incident { CommandeId = c1.Id, EmployeId = 2, Categorie = CategorieIncident.Retard, Description = "Retard de 2 h au retrait.", Statut = StatutIncident.Resolu, DateCreation = T(-7, 17) });

        s.Consommables.Ajouter(new Consommable { Nom = "Lessive professionnelle", Unite = "kg", QuantiteStock = 4, SeuilAlerte = 10 });
        s.Consommables.Ajouter(new Consommable { Nom = "Assouplissant", Unite = "L", QuantiteStock = 0, SeuilAlerte = 5 });
        s.Consommables.Ajouter(new Consommable { Nom = "Cintres", Unite = "pièces", QuantiteStock = 180, SeuilAlerte = 50 });
        s.Consommables.Ajouter(new Consommable { Nom = "Housses plastique", Unite = "pièces", QuantiteStock = 35, SeuilAlerte = 100 });

        s.Machines.Ajouter(new Machine { Reference = "LL-01", Nom = "Lave-linge n°1 (18 kg)", Type = TypeMachine.LaveLinge, CapaciteKg = 18 });
        s.Machines.Ajouter(new Machine { Reference = "LL-02", Nom = "Lave-linge n°2 (18 kg)", Type = TypeMachine.LaveLinge, CapaciteKg = 18, Etat = EtatMachine.EnPanne });
        s.Machines.Ajouter(new Machine { Reference = "CAL-01", Nom = "Calandre à repasser", Type = TypeMachine.Repasseuse, Etat = EtatMachine.EnMaintenance });
        s.Machines.Ajouter(new Machine { Reference = "SL-01", Nom = "Sèche-linge (15 kg)", Type = TypeMachine.SecheLinge, CapaciteKg = 15 });
    }
}
