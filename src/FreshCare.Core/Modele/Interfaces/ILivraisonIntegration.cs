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
    Task DemarrerLivraisonAsync(Livraison mission);
    Task<bool> ConfirmerLivraisonAsync(Livraison mission, DateTime dateEffective);
    Task RemettrePreteAsync(Livraison mission);
}

public interface IPhotoArticleRepository
{
    Task<int> AjouterAsync(PhotoArticle photo);
    Task<IReadOnlyList<PhotoArticle>> ListerParArticleAsync(int articleId);
}

public interface ILivraisonViewDataProvider
{
    Task<IReadOnlyList<LivreurActif>> ListerLivreursActifsAsync();
    Task<decimal?> ObtenirResteAPayerAsync(int commandeId);
}

public sealed record LivreurActif(int Id, string NomComplet);

public interface IPhotoSearchCandidateProvider
{
    Task<List<CandidatPhotoArticle>> ListerCandidatsActifsAsync();
}

public interface IPhotoArticleIndexeur
{
    Task<PhotoArticle> IndexerAsync(int articleId, byte[] imageJpeg, string cheminFichier);
}

public sealed record SessionEmploye(int Id, string Login, string NomComplet, RoleEmploye Role);

public interface IServiceAuthentification
{
    Task<SessionEmploye> ConnexionAsync(string login, string motDePasse);
}

/// <summary>
/// Port d'audit en ajout seul à raccorder à AuditService lorsque cette dépendance sera disponible.
/// </summary>
public interface ILivraisonAuditSink
{
    Task EnregistrerAsync(int employeId, string typeAction, string details);
}

