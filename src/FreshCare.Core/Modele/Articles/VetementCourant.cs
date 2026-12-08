namespace FreshCare.Core.Modele.Articles;

/// <summary>
/// Vêtement courant facturé à l'unité (chemise, pantalon, t-shirt, jupe...).
/// </summary>
public class VetementCourant : ArticlePressing
{
    public override CategorieArticle Categorie => CategorieArticle.Courant;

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

    public decimal PrixUnitaire
    {
        get;
        set
        {
            if (value <= 0m)
                throw new ArgumentOutOfRangeException(nameof(PrixUnitaire), "Le prix unitaire doit être strictement positif.");
            field = value;
        }
    }

    public override decimal CalculerMontant()
        => decimal.Round(Quantite * PrixUnitaire, 2, MidpointRounding.AwayFromZero);

    public override string ObtenirDetailTarification()
        => $"{Quantite} × {PrixUnitaire:N0} FCFA";
}
