namespace FreshCare.Core.Modele.Articles;

/// <summary>
/// Linge de maison facturé au poids avec un minimum facturable de 1 kg (RG-07).
/// </summary>
public class LingeMaison : ArticlePressing
{
    public const decimal PoidsMinimumFacturableKg = 1m;

    public override CategorieArticle Categorie => CategorieArticle.Maison;

    public decimal PoidsKg
    {
        get;
        set
        {
            if (value <= 0m)
                throw new ArgumentOutOfRangeException(nameof(PoidsKg), "Le poids en kg doit être strictement positif.");
            field = value;
        }
    }

    public decimal PrixAuKg
    {
        get;
        set
        {
            if (value <= 0m)
                throw new ArgumentOutOfRangeException(nameof(PrixAuKg), "Le prix au kg doit être strictement positif.");
            field = value;
        }
    }

    public decimal PoidsFactureKg => Math.Max(PoidsMinimumFacturableKg, PoidsKg);

    public override decimal CalculerMontant()
        => decimal.Round(PoidsFactureKg * PrixAuKg, 2, MidpointRounding.AwayFromZero);

    public override string ObtenirDetailTarification()
        => PoidsKg < PoidsMinimumFacturableKg
            ? $"{PoidsKg:0.##} kg (min 1 kg facturé) × {PrixAuKg:N0} FCFA/kg"
            : $"{PoidsKg:0.##} kg × {PrixAuKg:N0} FCFA/kg";
}
