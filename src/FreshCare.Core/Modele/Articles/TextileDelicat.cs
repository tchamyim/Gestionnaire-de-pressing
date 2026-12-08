namespace FreshCare.Core.Modele.Articles;

/// <summary>
/// Textile délicat (costume, robe de soirée, soie, laine...) avec coefficient multiplicateur (RG-07).
/// </summary>
public class TextileDelicat : ArticlePressing
{
    public const decimal CoefficientDefaut = 1.25m;

    public override CategorieArticle Categorie => CategorieArticle.Delicat;

    public int Quantite
    {
        get;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(Quantite), "La quantité doit être strictement positive.");
            field = value;
        }
    } = 1;

    public decimal PrixBase
    {
        get;
        set
        {
            if (value <= 0m)
                throw new ArgumentOutOfRangeException(nameof(PrixBase), "Le prix de base doit être strictement positif.");
            field = value;
        }
    }

    public decimal CoefficientDelicat
    {
        get;
        set
        {
            if (value <= 0m)
                throw new ArgumentOutOfRangeException(nameof(CoefficientDelicat), "Le coefficient délicat doit être strictement positif.");
            field = value;
        }
    } = CoefficientDefaut;

    public string Matiere
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("La matière est obligatoire pour un textile délicat.", nameof(Matiere));
            field = value.Trim();
        }
    } = "Soie / Laine";

    public override decimal CalculerMontant()
        => decimal.Round(Quantite * PrixBase * CoefficientDelicat, 2, MidpointRounding.AwayFromZero);

    public override string ObtenirDetailTarification()
        => $"{Quantite} × {PrixBase:N0} FCFA × {CoefficientDelicat:0.##} ({Matiere})";
}
