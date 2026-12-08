namespace FreshCare.Core.Modele;

/// <summary>Données d'une commande utilisées par le cycle de production Fresh &amp; Care.</summary>
public partial class Commande
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int EmployeCreateurId { get; set; }
    public DateTime DateDepot { get; set; } = DateTime.Now;
    public DateTime DateRetraitPrevue { get; set; }
    public DateTime? DateRetraitEffective { get; set; }
    public bool EstExpress { get; set; }
    public ModeRestitution ModeRestitution { get; set; } = ModeRestitution.Comptoir;
    public decimal FraisLivraison { get; set; }
    public string? EmplacementCintre { get; private set; }
    public StatutCommande Statut { get; private set; } = StatutCommande.Deposee;
    public decimal TauxRemiseApplique { get; set; }
    public string SignatureQrHmac { get; set; } = string.Empty;
    public decimal MontantTotal { get; set; }
    public decimal MontantPaye { get; private set; }
    public decimal ResteAPayer => Math.Max(0m, MontantTotal - MontantPaye);
    public bool EstEnRetard => DateTime.Now > DateRetraitPrevue && Statut is not (StatutCommande.Livree or StatutCommande.Annulee);
    public string NomClient { get; set; } = string.Empty;

    /// <summary>Hydrate les champs maintenus par la base de données.</summary>
    public void RestaurerDonneesPersistantes(StatutCommande statut, string? emplacementCintre, decimal montantPaye)
    {
        Statut = statut;
        EmplacementCintre = emplacementCintre;
        MontantPaye = Math.Max(0m, montantPaye);
    }
}
