namespace FreshCare.Core.Modele;

/// <summary>
/// Entrée de la grille tarifaire officielle du pressing Fresh &amp; Care (en FCFA).
/// </summary>
public record TarifReference(
    int Id,
    string Code,
    string Designation,
    CategorieArticle Categorie,
    decimal PrixBase,
    decimal CoefficientDefaut = 1.00m)
{
    public int Id { get; set; } = Id;

    public string Code { get; init; } = string.IsNullOrWhiteSpace(Code)
        ? throw new ArgumentException("Le code tarif est obligatoire.", nameof(Code))
        : Code.Trim().ToUpperInvariant();

    public string Designation { get; init; } = string.IsNullOrWhiteSpace(Designation)
        ? throw new ArgumentException("La désignation du tarif est obligatoire.", nameof(Designation))
        : Designation.Trim();

    public decimal PrixBase { get; init; } = PrixBase > 0m
        ? PrixBase
        : throw new ArgumentOutOfRangeException(nameof(PrixBase), "Le prix de base doit être strictement positif.");

    public decimal CoefficientDefaut { get; init; } = CoefficientDefaut > 0m
        ? CoefficientDefaut
        : throw new ArgumentOutOfRangeException(nameof(CoefficientDefaut), "Le coefficient par défaut doit être strictement positif.");
}
