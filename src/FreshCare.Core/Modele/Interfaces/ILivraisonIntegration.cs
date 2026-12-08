namespace FreshCare.Core.Modele.Interfaces;

/// <summary>
/// Port à raccorder au dépôt MySQL des employés pour contrôler le statut du livreur.
/// </summary>
public interface IEmployeActiviteProvider
{
    Task<bool> EstLivreurActifAsync(int employeId);
}

/// <summary>
/// État financier et opérationnel nécessaire pour autoriser une remise au client.
/// </summary>
public sealed record EtatCommandeLivraison(
    int CommandeId,
    string NumeroCommande,
    StatutCommande Statut,
    decimal ResteAPayer,
    bool EstClientProfessionnel,
    bool CreditProfessionnelAutorise)
{
    public bool PeutEtreLivree
        => ResteAPayer <= 0 || (EstClientProfessionnel && CreditProfessionnelAutorise);
}

/// <summary>
/// Port vers le service de commandes. ConfirmerLivraisonAsync doit vérifier à nouveau le solde
/// et appliquer la transition en une opération transactionnelle côté dépôt.
/// </summary>
public interface ICommandeLivraisonGateway
{
    Task<EtatCommandeLivraison?> ObtenirEtatLivraisonAsync(int commandeId);
    Task DemarrerLivraisonAsync(int commandeId);
    Task<bool> ConfirmerLivraisonAsync(int commandeId, DateTime dateEffective);
    Task RemettrePreteAsync(int commandeId);
}

/// <summary>
/// Port d'audit en ajout seul à raccorder à AuditService lorsque cette dépendance sera disponible.
/// </summary>
public interface ILivraisonAuditSink
{
    Task EnregistrerAsync(int employeId, string typeAction, string details);
}

