using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Modele.Articles;

/// <summary>
/// Classe abstraite de base pour tout article confié au pressing.
/// Démontre l'abstraction, l'encapsulation et le polymorphisme via IFacturable.CalculerMontant().
/// </summary>
public abstract class ArticlePressing : IFacturable
{
    public int Id { get; set; }
    public int CommandeId { get; set; }

    public abstract CategorieArticle Categorie { get; }

    public required string Code
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Le code article est obligatoire.", nameof(Code));
            field = value.Trim().ToUpperInvariant();
        }
    }

    public required string Designation
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("La désignation de l'article est obligatoire.", nameof(Designation));
            field = value.Trim();
        }
    }

    public TypeTraitement Traitement { get; set; } = TypeTraitement.LavageRepassage;

    public string? Couleur
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>
    /// Réserves préexistantes constatées à l'inspection (tache ancienne, bouton manquant, déchirure...).
    /// </summary>
    public string? Observations
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>
    /// Calcule le montant de la ligne en FCFA selon les règles tarifaires propres à la catégorie.
    /// </summary>
    public abstract decimal CalculerMontant();

    /// <summary>
    /// Description lisible des paramètres quantitatifs (quantité ou poids) pour l'affichage et les résumés.
    /// </summary>
    public abstract string ObtenirDetailTarification();
}
