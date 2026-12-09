using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>Cas d'usage de production, du dépôt jusqu'à la remise au client.</summary>
public sealed class AtelierService(
    IRepository<Commande> commandes,
    IRepository<Incident> incidents,
    AuditService audit,
    IRepository<Client>? clients = null,
    INotificateurEmail? notificateurEmail = null)
{
    public async Task<List<Commande>> ListerCommandesAsync()
        => (await commandes.ListerToutAsync()).OrderBy(c => c.DateRetraitPrevue).ToList();

    /// <summary>
    /// Suggère automatiquement le prochain emplacement de cintre libre (RACK-A01, RACK-A02...)
    /// en excluant les cintres actuellement occupés par des commandes Prêtes non encore retirées.
    /// </summary>
    public async Task<string> SuggererProchainCintreAsync()
    {
        var actives = await commandes.ListerToutAsync();
        var occupes = new HashSet<string>(
            actives
                .Where(c => c.Statut is StatutCommande.Prete or StatutCommande.EnLivraison && !string.IsNullOrWhiteSpace(c.EmplacementCintre))
                .Select(c => c.EmplacementCintre!.Trim().ToUpperInvariant()),
            StringComparer.OrdinalIgnoreCase);

        for (char zone = 'A'; zone <= 'Z'; zone++)
        {
            for (int num = 1; num <= 50; num++)
            {
                var candidat = $"RACK-{zone}{num:D2}";
                if (!occupes.Contains(candidat))
                    return candidat;
            }
        }
        return $"RACK-{DateTime.Now:HHmm}";
    }

    public async Task AvancerEtapeAsync(int commandeId, Employe employe)
    {
        var commande = await ObtenirCommandeAsync(commandeId);
        var suivante = commande.Statut switch
        {
            StatutCommande.Deposee => StatutCommande.EnLavage,
            StatutCommande.EnLavage => StatutCommande.EnSechage,
            StatutCommande.EnBlanchiment => StatutCommande.EnSechage,
            StatutCommande.EnSechage => StatutCommande.EnRepassage,
            StatutCommande.EnRepassage => StatutCommande.ControleQualite,
            StatutCommande.Prete when commande.ModeRestitution == ModeRestitution.Livraison => StatutCommande.EnLivraison,
            StatutCommande.EnLivraison => StatutCommande.Livree,
            _ => throw new TransitionEtatInvalideException(commande.Statut, commande.Statut)
        };
        await ChangerEtapeAsync(commande, suivante, employe);
    }

    public async Task AvancerEtapeAsync(int commandeId, StatutCommande etapeCible, Employe employe)
    {
        var commande = await ObtenirCommandeAsync(commandeId);
        await ChangerEtapeAsync(commande, etapeCible, employe);
    }

    public async Task ValiderControleQualiteAsync(int commandeId, string numeroCintre, Employe employe)
    {
        var commande = await ObtenirCommandeAsync(commandeId);
        commande.ChangerStatut(StatutCommande.Prete, numeroCintre);
        await commandes.MettreAJourAsync(commande);
        await audit.EnregistrerAsync(IdAudit(employe), "QUALITE_VALIDEE", $"Commande {commande.Numero} validée, cintre {commande.EmplacementCintre}.");

        // BF-08.2 / BF-10.4 : notification e-mail automatique (non bloquante si SMTP non configuré)
        if (notificateurEmail is not null && clients is not null)
        {
            try
            {
                var client = await clients.ObtenirParIdAsync(commande.ClientId);
                if (client is not null && !string.IsNullOrWhiteSpace(client.Email))
                    await notificateurEmail.EnvoyerNotificationPreteAsync(client, commande);
            }
            catch
            {
                // Ne bloque jamais la validation qualité si le réseau/SMTP est indisponible
            }
        }
    }

    public async Task RenvoyerEnRepriseAsync(int commandeId, StatutCommande etapeReprise, string motif, Employe employe)
    {
        if (string.IsNullOrWhiteSpace(motif)) throw new ArgumentException("Le motif de reprise est obligatoire.", nameof(motif));
        if (employe.Id <= 0) throw new ArgumentException("L'employé doit être enregistré.", nameof(employe));

        var commande = await ObtenirCommandeAsync(commandeId);
        if (commande.Statut != StatutCommande.ControleQualite || etapeReprise is not (StatutCommande.EnLavage or StatutCommande.EnRepassage))
            throw new TransitionEtatInvalideException(commande.Statut, etapeReprise);

        var incident = new Incident(commande.Id, null, employe.Id, CategorieIncident.RepriseQualite,
            $"{motif.Trim()} (Reprise vers {etapeReprise}).");
        var incidentId = await incidents.AjouterAsync(incident);
        if (incident.Id == 0) incident.Id = incidentId;
        try
        {
            commande.RenvoyerEnReprise(etapeReprise);
            await commandes.MettreAJourAsync(commande);
        }
        catch
        {
            if (incident.Id > 0)
                await incidents.SupprimerAsync(incident.Id);
            throw;
        }
        await audit.EnregistrerAsync(IdAudit(employe), "REPRISE_QUALITE",
            $"Commande {commande.Numero} renvoyée en {etapeReprise}. Incident #{incident.Id} créé. Motif : {motif.Trim()}");
    }

    public async Task LivrerComptoirAsync(int commandeId, Employe employe)
    {
        var commande = await ObtenirCommandeAsync(commandeId);
        Client? client = clients is not null ? await clients.ObtenirParIdAsync(commande.ClientId) : null;

        // RG-04 / RG-05 : vérifier solde ou plafond crédit Pro avant remise
        if (client is not null && commande.ResteAPayer > 0m && !client.PeutRetirerACredit(commande.ResteAPayer))
            throw new RetraitImpossibleException(commande.Numero, commande.ResteAPayer);

        commande.ChangerStatut(StatutCommande.Livree);
        await commandes.MettreAJourAsync(commande);

        // RG-04 : +10 points de fidélité automatiques pour les clients particuliers
        if (client is ClientParticulier particulier && clients is not null)
        {
            particulier.AjouterPoints(10);
            await clients.MettreAJourAsync(particulier);
        }

        await audit.EnregistrerAsync(IdAudit(employe), "LIVRAISON_COMPTOIR", $"Commande {commande.Numero} remise au comptoir.");
    }

    public async Task AnnulerCommandeAsync(int commandeId, Employe employe)
    {
        var commande = await ObtenirCommandeAsync(commandeId);
        commande.ChangerStatut(StatutCommande.Annulee, roleActeur: employe.Role);
        await commandes.MettreAJourAsync(commande);
        await audit.EnregistrerAsync(IdAudit(employe), "COMMANDE_ANNULEE", $"Commande {commande.Numero} annulée.");
    }

    private async Task ChangerEtapeAsync(Commande commande, StatutCommande cible, Employe employe)
    {
        commande.ChangerStatut(cible);
        await commandes.MettreAJourAsync(commande);
        await audit.EnregistrerAsync(IdAudit(employe), "ETAPE_ATELIER",
            $"Commande {commande.Numero} passée à {cible}.");
    }

    private async Task<Commande> ObtenirCommandeAsync(int id)
        => await commandes.ObtenirParIdAsync(id) ?? throw new CommandeIntrouvableException(id.ToString());

    private static int? IdAudit(Employe employe) => employe.Id > 0 ? employe.Id : null;
}
