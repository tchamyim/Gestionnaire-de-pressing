// [T4.1] Junior — Module 4
namespace FreshCare.Core.Modele;

/// <summary>Une ligne du rapport Z : total encaissé pour un mode de paiement.</summary>
public sealed record LigneRapportZ(ModePaiement Mode, int NombrePaiements, decimal Montant);

/// <summary>
/// Rapport Z = clôture de caisse d'une journée.
/// Les totaux sont des propriétés calculées : impossible d'avoir un rapport incohérent.
/// </summary>
/// <param name="Jour">Journée clôturée.</param>
/// <param name="DateGeneration">Moment où le rapport a été calculé.</param>
/// <param name="DetailParMode">Une ligne par mode de paiement (même à 0 FCFA).</param>
/// <param name="Mouvements">Entrées / sorties manuelles d'espèces de la journée.</param>
/// <param name="SoldeOuvertureEspeces">Espèces dans le tiroir au début de la journée.</param>
public sealed record RapportCaisseZ(
    DateOnly Jour,
    DateTime DateGeneration,
    IReadOnlyList<LigneRapportZ> DetailParMode,
    IReadOnlyList<MouvementCaisse> Mouvements,
    decimal SoldeOuvertureEspeces)
{
    public int NombrePaiements => DetailParMode.Sum(l => l.NombrePaiements);

    /// <summary>Tout ce qui a été encaissé, tous modes confondus.</summary>
    public decimal TotalEncaisse => DetailParMode.Sum(l => l.Montant);

    public decimal TotalEspeces => DetailParMode
        .Where(l => l.Mode == ModePaiement.Especes)
        .Sum(l => l.Montant);

    /// <summary>Mobile Money + Carte + Virement : soldent les impayés sans toucher au tiroir.</summary>
    public decimal TotalElectronique => TotalEncaisse - TotalEspeces;

    public decimal TotalEntrees => Mouvements
        .Where(m => m.Type == TypeMouvementCaisse.Entree)
        .Sum(m => m.Montant);

    public decimal TotalSorties => Mouvements
        .Where(m => m.Type == TypeMouvementCaisse.Sortie)
        .Sum(m => m.Montant);

    /// <summary>Variation du tiroir sur la journée : espèces + entrées − sorties.</summary>
    public decimal MouvementNetEspeces => TotalEspeces + TotalEntrees - TotalSorties;

    /// <summary>Ce qui doit se trouver dans le tiroir à la fermeture (à comparer au comptage réel).</summary>
    public decimal SoldeClotureEspeces => SoldeOuvertureEspeces + MouvementNetEspeces;
}
