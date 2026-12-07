namespace FreshCare.Core.Modele.Interfaces;

/// <summary>
/// Contrat polymorphe pour tout élément ayant un montant calculable en FCFA.
/// Implémenté par ArticlePressing (et ses dérivées) ainsi que Commande.
/// </summary>
public interface IFacturable
{
    decimal CalculerMontant();
}
