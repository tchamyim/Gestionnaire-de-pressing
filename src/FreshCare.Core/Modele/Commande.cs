using System.Text;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Modele;

/// <summary>
/// Représente un dépôt (commande de pressing) chez Fresh &amp; Care.
/// Classe partielle unifiée : calculs &amp; facturation (Nadia) + cycle atelier (Commande.Workflow.cs, Dylan).
/// </summary>
public partial class Commande : IFacturable, IImprimable
{
    public const decimal TauxMajorationExpress = 0.30m;
    public const int DelaiNormalHeures = 48;
    public const int DelaiExpressHeures = 24;

    private decimal? _montantTotalPersiste;

    public int Id { get; set; }

    public string Numero
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
    } = string.Empty;

    public int ClientId { get; set; }

    public string? NomClient
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public int EmployeCreateurId { get; set; }
    public DateTime DateDepot { get; set; } = DateTime.Now;
    public DateTime DateRetraitPrevue { get; set; } = DateTime.Now.AddHours(DelaiNormalHeures);
    public DateTime? DateRetraitEffectif { get; set; }

    /// <summary>Alias de compatibilité avec Commande.Workflow.cs et CommandeRepositoryMySql.</summary>
    public DateTime? DateRetraitEffective
    {
        get => DateRetraitEffectif;
        set => DateRetraitEffectif = value;
    }

    public bool EstExpress { get; set; }
    public ModeRestitution ModeRestitution { get; set; } = ModeRestitution.Comptoir;

    public decimal FraisLivraison
    {
        get;
        set
        {
            if (value < 0m)
                throw new ArgumentOutOfRangeException(nameof(FraisLivraison), "Les frais de livraison ne peuvent pas être négatifs.");
            field = value;
        }
    }

    public string? EmplacementCintre
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public StatutCommande Statut { get; set; } = StatutCommande.Deposee;

    public decimal TauxRemiseApplique
    {
        get;
        set
        {
            if (value < 0m || value > 1m)
                throw new ArgumentOutOfRangeException(nameof(TauxRemiseApplique), "Le taux de remise doit être compris entre 0 et 1.");
            field = value;
        }
    }

    public string SignatureQrHmac { get; set; } = string.Empty;

    public List<ArticlePressing> Articles { get; set; } = [];

    public decimal MontantPaye
    {
        get;
        set
        {
            if (value < 0m)
                throw new ArgumentOutOfRangeException(nameof(MontantPaye), "Le montant payé ne peut pas être négatif.");
            field = value;
        }
    }

    /// <summary>Somme polymorphe des montants de tous les articles de la commande.</summary>
    public decimal SousTotal => Articles.Sum(a => a.CalculerMontant());

    /// <summary>Majoration Express (+30 % sur le sous-total, RG-06).</summary>
    public decimal MajorationExpress => EstExpress
        ? decimal.Round(SousTotal * TauxMajorationExpress, 2, MidpointRounding.AwayFromZero)
        : 0m;

    /// <summary>Montant de la remise client appliquée sur (SousTotal + MajorationExpress).</summary>
    public decimal MontantRemise => decimal.Round(
        (SousTotal + MajorationExpress) * TauxRemiseApplique,
        2,
        MidpointRounding.AwayFromZero);

    public decimal MontantTotal
    {
        get => Articles.Count > 0
            ? Math.Max(0m, SousTotal + MajorationExpress - MontantRemise + FraisLivraison)
            : (_montantTotalPersiste ?? 0m);
        set => _montantTotalPersiste = Math.Max(0m, value);
    }

    public decimal ResteAPayer => Math.Max(0m, MontantTotal - MontantPaye);

    public StatutPaiement StatutPaiement => MontantPaye <= 0m
        ? StatutPaiement.NonPayee
        : (ResteAPayer <= 0m ? StatutPaiement.Soldee : StatutPaiement.PartiellementPayee);

    /// <summary>Indique si la commande a dépassé la date de retrait prévue sans être livrée ni annulée (RG-13).</summary>
    public bool EstEnRetard => DateTime.Now > DateRetraitPrevue
        && Statut is not (StatutCommande.Livree or StatutCommande.Annulee);

    public static DateTime CalculerDateRetraitPrevue(DateTime dateDepot, bool estExpress)
        => dateDepot.AddHours(estExpress ? DelaiExpressHeures : DelaiNormalHeures);

    /// <summary>Hydrate les champs maintenus par la base de données MySQL.</summary>
    public void RestaurerDonneesPersistantes(StatutCommande statut, string? emplacementCintre, decimal montantPaye)
    {
        Statut = statut;
        EmplacementCintre = emplacementCintre;
        MontantPaye = Math.Max(0m, montantPaye);
    }

    public decimal CalculerMontant() => MontantTotal;

    public string GenererResumeTexte()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== FRESH & CARE — TICKET {Numero} ===");
        if (!string.IsNullOrWhiteSpace(NomClient))
            sb.AppendLine($"Client : {NomClient}");
        sb.AppendLine($"Dépôt : {DateDepot:dd/MM/yyyy HH:mm} | Retrait prévu : {DateRetraitPrevue:dd/MM/yyyy HH:mm}");
        sb.AppendLine($"Service : {(EstExpress ? "EXPRESS (24h, +30 %)" : "Normal (48h)")} | Restitution : {ModeRestitution}");
        sb.AppendLine($"Statut : {Statut}{(string.IsNullOrWhiteSpace(EmplacementCintre) ? string.Empty : $" | Cintre : {EmplacementCintre}")}");
        sb.AppendLine("--- Articles ---");
        foreach (var article in Articles)
        {
            sb.AppendLine($"• [{article.Code}] {article.Designation} ({article.Traitement}) : {article.ObtenirDetailTarification()} = {article.CalculerMontant():N0} FCFA");
            if (!string.IsNullOrWhiteSpace(article.Observations))
                sb.AppendLine($"  Réserve : {article.Observations}");
        }
        sb.AppendLine("----------------");
        sb.AppendLine($"Sous-total : {SousTotal:N0} FCFA");
        if (MajorationExpress > 0m)
            sb.AppendLine($"Majoration Express (+30 %) : {MajorationExpress:N0} FCFA");
        if (MontantRemise > 0m)
            sb.AppendLine($"Remise ({TauxRemiseApplique:P0}) : -{MontantRemise:N0} FCFA");
        if (FraisLivraison > 0m)
            sb.AppendLine($"Frais de livraison : {FraisLivraison:N0} FCFA");
        sb.AppendLine($"TOTAL : {MontantTotal:N0} FCFA | Payé : {MontantPaye:N0} FCFA | Reste : {ResteAPayer:N0} FCFA");
        return sb.ToString().TrimEnd();
    }
}
