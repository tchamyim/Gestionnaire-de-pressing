namespace FreshCare.Core.Modele;

/// <summary>
/// Classe abstraite de base pour toute personne du système (Clients et Employés).
/// Illustre l'abstraction, l'encapsulation (mot-clé C# 14 'field') et l'héritage.
/// </summary>
public abstract class Personne
{
    public int Id { get; set; }

    public required string Nom
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Le nom est obligatoire.", nameof(Nom));
            field = value.Trim();
        }
    }

    public required string Telephone
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Le numéro de téléphone est obligatoire.", nameof(Telephone));
            field = value.Trim();
        }
    }

    public string? Email
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>
    /// Retourne le nom complet ou la raison sociale selon le type réel (polymorphisme).
    /// </summary>
    public abstract string ObtenirNomComplet();

    public override string ToString() => $"{ObtenirNomComplet()} ({Telephone})";
}
