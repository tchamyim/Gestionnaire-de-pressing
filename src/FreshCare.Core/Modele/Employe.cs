namespace FreshCare.Core.Modele;

/// <summary>
/// Représente un employé de Fresh &amp; Care (Admin, Réception, Atelier ou Livreur).
/// Hérite de la classe abstraite Personne.
/// </summary>
public class Employe : Personne
{
    public const int MaxTentativesAvantBlocage = 5;
    public const int DureeBlocageMinutes = 15;

    public required string Matricule
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Le matricule est obligatoire.", nameof(Matricule));
            field = value.Trim().ToUpperInvariant();
        }
    }

    public required string Prenom
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Le prénom est obligatoire.", nameof(Prenom));
            field = value.Trim();
        }
    }

    public required string Login
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("L'identifiant de connexion est obligatoire.", nameof(Login));
            field = value.Trim().ToLowerInvariant();
        }
    }

    // Encapsulation : modifiable uniquement via DefinirMotDePasseHash()
    public string MotDePasseHash { get; private set; } = string.Empty;

    public RoleEmploye Role { get; set; } = RoleEmploye.Reception;
    public bool EstActif { get; set; } = true;
    public int TentativesEchouees { get; private set; }
    public DateTime? VerrouilleJusqua { get; private set; }
    public DateTime DateEmbauche { get; init; } = DateTime.Now;

    /// <summary>
    /// Définit le hash BCrypt du mot de passe (jamais stocké en clair).
    /// </summary>
    public void DefinirMotDePasseHash(string hash)
    {
        if (string.IsNullOrWhiteSpace(hash))
            throw new ArgumentException("Le hash du mot de passe ne peut pas être vide.", nameof(hash));
        MotDePasseHash = hash;
    }

    /// <summary>
    /// Indique si le compte est actuellement bloqué suite à trop d'échecs.
    /// </summary>
    public bool EstVerrouille(DateTime maintenant)
        => VerrouilleJusqua.HasValue && VerrouilleJusqua.Value > maintenant;

    /// <summary>
    /// Incrémente le compteur d'échecs et verrouille 15 min au 5e échec (RG-18).
    /// </summary>
    public void EnregistrerEchecConnexion(DateTime maintenant)
    {
        TentativesEchouees++;
        if (TentativesEchouees >= MaxTentativesAvantBlocage)
        {
            VerrouilleJusqua = maintenant.AddMinutes(DureeBlocageMinutes);
        }
    }

    /// <summary>
    /// Remet à zéro le compteur après une connexion réussie ou déblocage Admin.
    /// </summary>
    public void ReinitialiserTentatives()
    {
        TentativesEchouees = 0;
        VerrouilleJusqua = null;
    }

    /// <summary>
    /// Restaure l'état de verrouillage lors du chargement depuis MySQL.
    /// </summary>
    public void RestaurerEtatConnexion(int tentatives, DateTime? verrouilleJusqua)
    {
        TentativesEchouees = Math.Max(0, tentatives);
        VerrouilleJusqua = verrouilleJusqua;
    }

    /// <summary>
    /// Contrôle d'accès par rôle (RBAC) via expression switch.
    /// </summary>
    public bool ADroit(string permission) => Role switch
    {
        RoleEmploye.Admin => true,
        RoleEmploye.Reception => permission is
            "CLIENTS" or "DEPOT" or "PAIEMENT" or "LIVRAISON_PLANIFIER" or
            "INCIDENT_CREER" or "VERIF_QR" or "EMAIL" or "NAYA" or "RECHERCHE_PHOTO",
        RoleEmploye.Atelier => permission is
            "ATELIER" or "QUALITE" or "RECHERCHE_PHOTO" or "INCIDENT_CREER" or
            "SIGNALER_PANNE" or "NAYA",
        RoleEmploye.Livreur => permission is
            "LIVRAISON_EXEC" or "PAIEMENT" or "VERIF_QR" or "INCIDENT_CREER",
        _ => false
    };

    public override string ObtenirNomComplet() => $"{Prenom} {Nom.ToUpperInvariant()}";
}