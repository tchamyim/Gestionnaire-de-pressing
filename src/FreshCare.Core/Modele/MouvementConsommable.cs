namespace FreshCare.Core.Modele;

/// <summary>Trace immuable d'une entrée ou sortie de stock.</summary>
public sealed record MouvementConsommable(
    int Id,
    int ConsommableId,
    int EmployeId,
    TypeMouvementConsommable Type,
    decimal Quantite,
    DateTime DateMouvement,
    string Motif);
