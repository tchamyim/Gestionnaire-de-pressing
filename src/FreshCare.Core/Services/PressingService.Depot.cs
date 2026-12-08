using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>
/// Service métier principal du pressing Fresh &amp; Care.
/// Fichier partiel dédié à la création et à la consultation des dépôts (T2.5).
/// </summary>
public partial class PressingService(
    IRepository<Commande> commandeRepository,
    IRepository<Client> clientRepository,
    Func<int?, string, string, Task>? auditCallback = null)
{
    public async Task<List<Commande>> ListerCommandesAsync()
    {
        var commandes = await commandeRepository.ListerToutAsync();
        return commandes.OrderByDescending(c => c.DateDepot).ToList();
    }

    public async Task<Commande> ObtenirCommandeParNumeroAsync(string numero)
    {
        if (string.IsNullOrWhiteSpace(numero))
            throw new CommandeIntrouvableException(numero ?? string.Empty);

        var numeroNormalise = numero.Trim().ToUpperInvariant();
        var commandes = await commandeRepository.ListerToutAsync();
        return commandes.FirstOrDefault(c => string.Equals(c.Numero, numeroNormalise, StringComparison.OrdinalIgnoreCase))
            ?? throw new CommandeIntrouvableException(numeroNormalise);
    }

    /// <summary>
    /// Enregistre un nouveau dépôt : vérifie client + articles (RG-01), génère CMD-AAAA-NNNN (RG-02),
    /// applique remise client (RG-04/05) et délai Normal 48h / Express 24h +30 % (RG-06).
    /// </summary>
    public async Task<Commande> CreerCommandeAsync(
        int clientId,
        IEnumerable<ArticlePressing> articles,
        bool estExpress,
        ModeRestitution modeRestitution,
        decimal fraisLivraison,
        int employeCreateurId,
        decimal acompteInitial = 0m,
        DateTime? dateDepot = null)
    {
        ArgumentNullException.ThrowIfNull(articles);

        var listeArticles = articles.ToList();
        if (listeArticles.Count == 0)
            throw new CommandeInvalideException("Une commande doit contenir au moins un article (RG-01).");

        if (fraisLivraison < 0m)
            throw new CommandeInvalideException("Les frais de livraison ne peuvent pas être négatifs.");

        var client = await clientRepository.ObtenirParIdAsync(clientId)
            ?? throw new ClientIntrouvableException(clientId);

        var dateDepotEffective = dateDepot ?? DateTime.Now;
        var numero = await GenererProchainNumeroCommandeAsync(dateDepotEffective.Year);

        var commande = new Commande
        {
            Numero = numero,
            ClientId = client.Id,
            NomClient = client.ObtenirNomComplet(),
            EmployeCreateurId = employeCreateurId,
            DateDepot = dateDepotEffective,
            DateRetraitPrevue = Commande.CalculerDateRetraitPrevue(dateDepotEffective, estExpress),
            EstExpress = estExpress,
            ModeRestitution = modeRestitution,
            FraisLivraison = fraisLivraison,
            Statut = StatutCommande.Deposee,
            TauxRemiseApplique = client.CalculerTauxRemise(),
            Articles = listeArticles
        };

        if (acompteInitial < 0m || acompteInitial > commande.MontantTotal)
            throw new PaiementInvalideException(acompteInitial, commande.MontantTotal);

        commande.MontantPaye = acompteInitial;

        var id = await commandeRepository.AjouterAsync(commande);
        commande.Id = id;

        foreach (var article in commande.Articles)
        {
            article.CommandeId = id;
        }

        if (auditCallback is not null)
        {
            await auditCallback(
                employeCreateurId,
                "CREATION_COMMANDE",
                $"Dépôt {commande.Numero} pour {client.ObtenirNomComplet()} : {commande.Articles.Count} article(s), Total {commande.MontantTotal:N0} FCFA");
        }

        return commande;
    }

    public async Task<string> GenererProchainNumeroCommandeAsync(int annee)
    {
        var prefixe = $"CMD-{annee}-";
        var commandes = await commandeRepository.ListerToutAsync();

        var maxSequence = 0;
        foreach (var cmd in commandes)
        {
            if (cmd.Numero.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(cmd.Numero[prefixe.Length..], out var seq)
                && seq > maxSequence)
            {
                maxSequence = seq;
            }
        }

        return $"{prefixe}{maxSequence + 1:D4}";
    }
}
