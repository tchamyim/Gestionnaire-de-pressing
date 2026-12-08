using FreshCare.Core.Modele;

namespace FreshCare.Core.Exceptions;

/// <summary>
/// Classe de base pour toutes les exceptions métier de Fresh &amp; Care.
/// </summary>
public class FreshCareException(string message) : Exception(message);

public sealed class LicenceExpireeException(DateTime dateExpiration)
    : FreshCareException($"La licence ou période d'essai a expiré le {dateExpiration:dd/MM/yyyy HH:mm}.")
{
    public DateTime DateExpiration { get; } = dateExpiration;
}

public sealed class CleLicenceInvalideException(string cle)
    : FreshCareException($"La clé de licence '{cle}' est invalide, expirée ou révoquée.")
{
    public string Cle { get; } = cle;
}

public sealed class AuthentificationException(string message)
    : FreshCareException(message);

public sealed class AccesRefuseException(RoleEmploye roleActuel, string action)
    : FreshCareException($"Accès refusé : le rôle '{roleActuel}' n'est pas autorisé à effectuer '{action}'.")
{
    public RoleEmploye RoleActuel { get; } = roleActuel;
    public string Action { get; } = action;
}

public sealed class ClientIntrouvableException(int clientId)
    : FreshCareException($"Aucun client trouvé avec l'identifiant #{clientId}.")
{
    public int ClientId { get; } = clientId;
}

public sealed class SuppressionClientImpossibleException(int clientId, int nbCommandesBloquantes)
    : FreshCareException($"Impossible de supprimer le client #{clientId} : {nbCommandesBloquantes} commande(s) en cours ou impayée(s).")
{
    public int ClientId { get; } = clientId;
    public int NbCommandesBloquantes { get; } = nbCommandesBloquantes;
}

public sealed class CommandeIntrouvableException(string numeroCommande)
    : FreshCareException($"Aucune commande trouvée avec le numéro '{numeroCommande}'.")
{
    public string NumeroCommande { get; } = numeroCommande;
}

public sealed class LivraisonIntrouvableException(int livraisonId)
    : FreshCareException($"Aucune mission de livraison trouvée avec l'identifiant #{livraisonId}.")
{
    public int LivraisonId { get; } = livraisonId;
}

public sealed class MissionLivraisonInvalideException(string message)
    : FreshCareException(message);

public sealed class CommandeInvalideException(string message)
    : FreshCareException(message);

public sealed class TransitionEtatInvalideException(StatutCommande actuel, StatutCommande cible)
    : FreshCareException($"Transition interdite : impossible de passer de '{actuel}' à '{cible}'.")
{
    public StatutCommande StatutActuel { get; } = actuel;
    public StatutCommande StatutCible { get; } = cible;
}

public sealed class PaiementInvalideException : FreshCareException
{
    public decimal MontantPropose { get; }
    public decimal ResteAPayer { get; }

    public PaiementInvalideException(decimal montantPropose, decimal resteAPayer)
        : base($"Paiement refusé ({montantPropose:N0} FCFA) : le montant doit être compris entre 1 et {resteAPayer:N0} FCFA.")
    {
        MontantPropose = montantPropose;
        ResteAPayer = resteAPayer;
    }

    public PaiementInvalideException(string message)
        : base(message)
    {
    }
}

public sealed class RetraitImpossibleException(string numeroCommande, decimal resteAPayer)
    : FreshCareException($"Retrait impossible pour '{numeroCommande}' : solde restant de {resteAPayer:N0} FCFA non autorisé à crédit.")
{
    public string NumeroCommande { get; } = numeroCommande;
    public decimal ResteAPayer { get; } = resteAPayer;
}

public sealed class StockInsuffisantException(string nomConsommable, decimal disponible, decimal demande)
    : FreshCareException($"Stock insuffisant pour '{nomConsommable}' : demandé {demande}, disponible {disponible}.")
{
    public string NomConsommable { get; } = nomConsommable;
    public decimal Disponible { get; } = disponible;
    public decimal Demande { get; } = demande;
}

public sealed class QrCodeFalsifieException(string message)
    : FreshCareException(message);
