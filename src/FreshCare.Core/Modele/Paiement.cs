// [T4.1] Junior — Module 4 (Caisse, PDF/QR HMAC, E-mail & Dashboard)
namespace FreshCare.Core.Modele;

/// <summary>
/// Paiement encaissé sur une commande (acompte ou solde).
/// C'est un record : il est immuable. Un paiement enregistré ne se modifie jamais,
/// on ne fait qu'ajouter de nouvelles lignes dans la table paiements.
/// </summary>
/// <param name="Id">Identifiant attribué par MySQL (0 avant l'enregistrement).</param>
/// <param name="CommandeId">Commande concernée.</param>
/// <param name="EmployeId">Employé qui a encaissé (traçabilité).</param>
/// <param name="DatePaiement">Date et heure, arrondies à la seconde (voir CaisseService).</param>
/// <param name="Montant">Montant en FCFA (toujours en decimal, jamais en double).</param>
/// <param name="Mode">Espèces, Mobile Money, Carte ou Virement.</param>
/// <param name="SignatureQrHmac">Signature HMAC-SHA256 du QR code du reçu (anti-falsification).</param>
public sealed record Paiement(
    int Id,
    int CommandeId,
    int EmployeId,
    DateTime DatePaiement,
    decimal Montant,
    ModePaiement Mode,
    string SignatureQrHmac)
{
    /// <summary>Seules les espèces entrent physiquement dans le tiroir-caisse.</summary>
    public bool EstEnEspeces => Mode == ModePaiement.Especes;
}
