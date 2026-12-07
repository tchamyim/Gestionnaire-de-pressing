namespace FreshCare.Core.Modele;

/// <summary>
/// Objet-valeur immuable représentant une adresse postale ou un lieu de livraison.
/// </summary>
public record Adresse(
    string Rue,
    string Quartier,
    string Ville = "Yaoundé",
    string? Repere = null)
{
    public override string ToString()
    {
        var baseAdr = string.IsNullOrWhiteSpace(Rue)
            ? $"{Quartier}, {Ville}"
            : $"{Rue}, {Quartier}, {Ville}";
        return string.IsNullOrWhiteSpace(Repere) ? baseAdr : $"{baseAdr} ({Repere})";
    }
}
