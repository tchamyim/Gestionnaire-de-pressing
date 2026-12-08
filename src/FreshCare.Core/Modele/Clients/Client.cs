namespace FreshCare.Core.Modele.Clients;

/// <summary>
/// Classe abstraite représentant un client du pressing (Particulier ou Professionnel).
/// Illustre l'héritage (depuis Personne), l'encapsulation et le polymorphisme métier.
/// </summary>
public abstract class Client : Personne
{
    public string? WhatsApp
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public Adresse Adresse
    {
        get;
        set => field = value ?? throw new ArgumentNullException(nameof(Adresse));
    } = new(string.Empty, string.Empty, "Yaoundé");

    public string? PreferencesLavage
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public DateTime DateInscription { get; set; } = DateTime.Now;

    /// <summary>
    /// Retourne le taux de remise applicable (entre 0.00m et 0.25m) selon le profil du client.
    /// </summary>
    public abstract decimal CalculerTauxRemise();

    /// <summary>
    /// Indique si le client est autorisé à retirer ou être livré à crédit pour un encours donné.
    /// </summary>
    public virtual bool PeutRetirerACredit(decimal encoursTotal) => false;
}
