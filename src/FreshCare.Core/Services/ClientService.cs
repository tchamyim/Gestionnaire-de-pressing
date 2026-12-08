using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>
/// Service métier de gestion des clients (Particuliers et Professionnels).
/// Implémente la recherche LINQ, le calcul d'encours et la règle RG-11 (interdiction de suppression).
/// </summary>
public class ClientService(
    IRepository<Client> clientRepository,
    IRepository<Commande> commandeRepository)
{
    public async Task<List<Client>> ListerClientsAsync()
    {
        var clients = await clientRepository.ListerToutAsync();
        return clients.OrderBy(c => c.ObtenirNomComplet(), StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<Client> ObtenirParIdAsync(int id)
    {
        var client = await clientRepository.ObtenirParIdAsync(id);
        return client ?? throw new ClientIntrouvableException(id);
    }

    public async Task<List<Client>> RechercherClientsAsync(string? terme)
    {
        var clients = await ListerClientsAsync();
        if (string.IsNullOrWhiteSpace(terme))
            return clients;

        var filtre = terme.Trim();
        return clients.Where(c =>
            c.ObtenirNomComplet().Contains(filtre, StringComparison.OrdinalIgnoreCase)
            || c.Nom.Contains(filtre, StringComparison.OrdinalIgnoreCase)
            || c.Telephone.Contains(filtre, StringComparison.OrdinalIgnoreCase)
            || (!string.IsNullOrWhiteSpace(c.WhatsApp) && c.WhatsApp.Contains(filtre, StringComparison.OrdinalIgnoreCase))
            || (!string.IsNullOrWhiteSpace(c.Email) && c.Email.Contains(filtre, StringComparison.OrdinalIgnoreCase))
            || (c is ClientParticulier p && p.Prenom.Contains(filtre, StringComparison.OrdinalIgnoreCase))
            || (c is ClientProfessionnel pro && (
                pro.RaisonSociale.Contains(filtre, StringComparison.OrdinalIgnoreCase)
                || pro.NumeroContribuable.Contains(filtre, StringComparison.OrdinalIgnoreCase)))
        ).ToList();
    }

    public async Task<int> AjouterClientAsync(Client client)
    {
        ArgumentNullException.ThrowIfNull(client);
        return await clientRepository.AjouterAsync(client);
    }

    public async Task MettreAJourClientAsync(Client client)
    {
        ArgumentNullException.ThrowIfNull(client);
        var existant = await clientRepository.ObtenirParIdAsync(client.Id);
        if (existant is null)
            throw new ClientIntrouvableException(client.Id);

        await clientRepository.MettreAJourAsync(client);
    }

    public async Task<List<Commande>> ObtenirHistoriqueCommandesAsync(int clientId)
    {
        var commandes = await commandeRepository.ListerToutAsync();
        return commandes
            .Where(c => c.ClientId == clientId)
            .OrderByDescending(c => c.DateDepot)
            .ToList();
    }

    public async Task<decimal> CalculerEncoursClientAsync(int clientId)
    {
        var commandes = await commandeRepository.ListerToutAsync();
        return commandes
            .Where(c => c.ClientId == clientId && c.Statut != StatutCommande.Annulee)
            .Sum(c => c.ResteAPayer);
    }

    public async Task<decimal> CalculerTotalDepenseAsync(int clientId)
    {
        var commandes = await commandeRepository.ListerToutAsync();
        return commandes
            .Where(c => c.ClientId == clientId && c.Statut != StatutCommande.Annulee)
            .Sum(c => c.MontantTotal);
    }

    /// <summary>
    /// Supprime un client uniquement s'il n'a aucune commande en cours ni aucun solde impayé (RG-11).
    /// </summary>
    public async Task SupprimerClientAsync(int clientId)
    {
        _ = await ObtenirParIdAsync(clientId);

        var commandes = await commandeRepository.ListerToutAsync();
        var nbBloquantes = commandes.Count(c =>
            c.ClientId == clientId
            && c.Statut != StatutCommande.Annulee
            && (c.Statut != StatutCommande.Livree || c.ResteAPayer > 0m));

        if (nbBloquantes > 0)
            throw new SuppressionClientImpossibleException(clientId, nbBloquantes);

        await clientRepository.SupprimerAsync(clientId);
    }
}
