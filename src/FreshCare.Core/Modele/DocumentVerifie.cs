// [T4.9] Junior — Module 4
namespace FreshCare.Core.Modele;

/// <summary>Document reconnu comme authentique par le vérificateur de QR code, avec son statut RÉEL en base.</summary>
/// <param name="ModePaiement">Libellé du mode de paiement (reçus uniquement).</param>
/// <param name="StatutReel">Statut actuel de la commande dans MySQL (pas celui du jour de l'impression).</param>
/// <param name="ResteAPayer">Reste à payer actuel de la commande.</param>
public sealed record DocumentVerifie(
    TypeDocumentQr Type,
    string NumeroCommande,
    string NomClient,
    decimal Montant,
    DateTime DateDocument,
    string? ModePaiement,
    StatutCommande StatutReel,
    decimal ResteAPayer);
