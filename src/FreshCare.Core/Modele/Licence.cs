namespace FreshCare.Core.Modele;

/// <summary>
/// Représente une session d'essai ou une licence commerciale Fresh &amp; Care.
/// La validité est toujours vérifiée contre l'horloge du serveur MySQL (anti-triche).
/// </summary>
public class Licence
{
    public const int DureeEssaiMinutesParDefaut = 10;

    public int Id { get; set; }

    public required string CleActivation
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("La clé d'activation est obligatoire.", nameof(CleActivation));
            field = value.Trim().ToUpperInvariant();
        }
    }

    public required string EmpreinteInstallation
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("L'empreinte d'installation est obligatoire.", nameof(EmpreinteInstallation));
            field = value.Trim();
        }
    }

    public bool EstEssai { get; set; } = true;
    public DateTime DateDebut { get; init; } = DateTime.Now;
    public DateTime DateExpiration { get; set; }
    public int MaxPostes { get; set; } = 5;
    public bool EstRevoquee { get; private set; }

    /// <summary>
    /// Vérifie si la licence est active par rapport à l'heure du serveur MySQL (NOW()).
    /// </summary>
    public bool EstValide(DateTime maintenantServeur)
        => !EstRevoquee && maintenantServeur <= DateExpiration;

    /// <summary>
    /// Calcule le temps restant avant expiration (TimeSpan.Zero si expirée).
    /// </summary>
    public TimeSpan TempsRestant(DateTime maintenantServeur)
    {
        if (!EstValide(maintenantServeur))
            return TimeSpan.Zero;
        return DateExpiration - maintenantServeur;
    }

    /// <summary>
    /// Révoque définitivement la licence (action réservée à l'Administrateur).
    /// </summary>
    public void Revoquer() => EstRevoquee = true;

    /// <summary>
    /// Restaure l'état de révocation lors du chargement depuis MySQL.
    /// </summary>
    public void RestaurerRevocation(bool estRevoquee) => EstRevoquee = estRevoquee;
}