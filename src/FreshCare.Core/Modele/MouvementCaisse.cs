// [T4.1] Junior — Module 4
namespace FreshCare.Core.Modele;

/// <summary>
/// Entrée ou sortie d'espèces qui n'est pas un paiement client
/// (ex. « Fond de caisse », « Achat lessive », « Versement banque »).
/// </summary>
public sealed record MouvementCaisse(
    int Id,
    int EmployeId,
    DateTime DateMouvement,
    TypeMouvementCaisse Type,
    decimal Montant,
    string Motif)
{
    /// <summary>+Montant pour une entrée, −Montant pour une sortie : pratique pour faire un Sum().</summary>
    public decimal MontantSigne => Type == TypeMouvementCaisse.Entree ? Montant : -Montant;
}
