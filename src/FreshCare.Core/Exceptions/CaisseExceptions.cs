// [T4.2] Junior — Module 4
// Exception propre à la caisse (dans un fichier séparé pour ne pas toucher à PressingExceptions.cs de Josiane).
namespace FreshCare.Core.Exceptions;

/// <summary>Entrée/sortie d'espèces refusée : montant nul, motif vide ou tiroir insuffisant.</summary>
public sealed class MouvementCaisseInvalideException(string message) : FreshCareException(message);
