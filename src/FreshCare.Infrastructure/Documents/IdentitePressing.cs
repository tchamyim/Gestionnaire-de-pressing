// [T4.4] Junior — Module 4 : en-tête des documents PDF
namespace FreshCare.Infrastructure.Documents;

/// <summary>Coordonnées du pressing imprimées en haut des factures, reçus et rapports Z.</summary>
/// <param name="LogoPng">Logo (App/Assets/fresh-care-logo.png). Sans logo, le nom est écrit en toutes lettres.</param>
public sealed record IdentitePressing(
    string Nom,
    string Slogan,
    string Adresse,
    string Telephone,
    string Email,
    byte[]? LogoPng = null)
{
    public static IdentitePressing ParDefaut { get; } = new(
        "Fresh & Care",
        "« Le soin du linge, en toute simplicité. »",
        "Yaoundé, Cameroun",
        "",
        "");

    /// <summary>Adresse · téléphone · e-mail (les champs vides sont ignorés).</summary>
    public string Coordonnees => string.Join("  ·  ",
        new[] { Adresse, Telephone, Email }.Where(s => !string.IsNullOrWhiteSpace(s)));
}
