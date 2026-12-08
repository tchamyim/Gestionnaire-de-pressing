namespace FreshCare.Core.Modele;

/// <summary>
/// Mission de collecte ou de livraison assignée à un livreur.
/// Les changements de statut sont centralisés ici afin d'empêcher les transitions incohérentes.
/// </summary>
public sealed class Livraison
{
    public int Id { get; set; }
    public int? CommandeId { get; init; }
    public int ClientId { get; init; }
    public int LivreurId { get; init; }
    public TypeMissionLivraison TypeMission { get; init; }
    public Adresse AdresseLivraison { get; init; }
    public DateTime DateLivraisonPrevue { get; init; }
    public string CreneauHoraire { get; init; }
    public StatutLivraison Statut { get; private set; } = StatutLivraison.Planifiee;
    public DateTime? DateLivraisonEffective { get; private set; }
    public string? PreuveOuCommentaire { get; private set; }

    public Livraison(
        int clientId,
        int livreurId,
        TypeMissionLivraison typeMission,
        Adresse adresseLivraison,
        DateTime dateLivraisonPrevue,
        string creneauHoraire,
        int? commandeId = null)
    {
        if (clientId <= 0)
            throw new ArgumentOutOfRangeException(nameof(clientId), "Le client doit être enregistré.");
        if (livreurId <= 0)
            throw new ArgumentOutOfRangeException(nameof(livreurId), "Le livreur doit être enregistré.");
        if (!Enum.IsDefined(typeMission))
            throw new ArgumentOutOfRangeException(nameof(typeMission));
        if (adresseLivraison is null)
            throw new ArgumentNullException(nameof(adresseLivraison));
        if (string.IsNullOrWhiteSpace(adresseLivraison.Quartier) || string.IsNullOrWhiteSpace(adresseLivraison.Ville))
            throw new ArgumentException("Le quartier et la ville de livraison sont obligatoires.", nameof(adresseLivraison));
        if (typeMission == TypeMissionLivraison.Livraison && commandeId is <= 0)
            throw new ArgumentOutOfRangeException(nameof(commandeId), "Une mission de livraison doit être rattachée à une commande.");
        if (commandeId is <= 0)
            throw new ArgumentOutOfRangeException(nameof(commandeId));
        if (string.IsNullOrWhiteSpace(creneauHoraire))
            throw new ArgumentException("Le créneau horaire est obligatoire.", nameof(creneauHoraire));

        ClientId = clientId;
        LivreurId = livreurId;
        TypeMission = typeMission;
        AdresseLivraison = adresseLivraison;
        DateLivraisonPrevue = dateLivraisonPrevue.Date;
        CreneauHoraire = creneauHoraire.Trim();
        CommandeId = commandeId;
    }

    public void Demarrer()
    {
        if (Statut != StatutLivraison.Planifiee)
            throw new InvalidOperationException($"Une mission {Statut} ne peut pas démarrer.");
        Statut = StatutLivraison.EnCours;
    }

    public void Confirmer(DateTime dateEffective, string? preuveOuCommentaire)
    {
        if (Statut != StatutLivraison.EnCours)
            throw new InvalidOperationException($"Une mission {Statut} ne peut pas être confirmée.");
        if (dateEffective == default)
            throw new ArgumentException("La date effective est obligatoire.", nameof(dateEffective));

        Statut = StatutLivraison.Livree;
        DateLivraisonEffective = dateEffective;
        PreuveOuCommentaire = NormaliserPreuve(preuveOuCommentaire);
    }

    public void SignalerClientAbsent(DateTime dateEffective, string commentaire)
    {
        if (Statut != StatutLivraison.EnCours)
            throw new InvalidOperationException($"Une mission {Statut} ne peut pas être déclarée en échec.");
        if (dateEffective == default)
            throw new ArgumentException("La date effective est obligatoire.", nameof(dateEffective));
        if (string.IsNullOrWhiteSpace(commentaire))
            throw new ArgumentException("Un commentaire est obligatoire pour signaler l'absence du client.", nameof(commentaire));

        Statut = StatutLivraison.EchecClientAbsent;
        DateLivraisonEffective = dateEffective;
        PreuveOuCommentaire = commentaire.Trim();
    }

    /// <summary>Restaure un enregistrement persisté en appliquant les mêmes invariants de transition.</summary>
    public static Livraison Restaurer(
        int id,
        int clientId,
        int livreurId,
        TypeMissionLivraison typeMission,
        Adresse adresseLivraison,
        DateTime dateLivraisonPrevue,
        string creneauHoraire,
        int? commandeId,
        StatutLivraison statut,
        DateTime? dateLivraisonEffective,
        string? preuveOuCommentaire)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id));
        var mission = new Livraison(clientId, livreurId, typeMission, adresseLivraison,
            dateLivraisonPrevue, creneauHoraire, commandeId) { Id = id };
        switch (statut)
        {
            case StatutLivraison.Planifiee when dateLivraisonEffective is null:
                return mission;
            case StatutLivraison.EnCours when dateLivraisonEffective is null:
                mission.Demarrer();
                return mission;
            case StatutLivraison.Livree when dateLivraisonEffective is not null:
                mission.Demarrer();
                mission.Confirmer(dateLivraisonEffective.Value, preuveOuCommentaire);
                return mission;
            case StatutLivraison.EchecClientAbsent when dateLivraisonEffective is not null && !string.IsNullOrWhiteSpace(preuveOuCommentaire):
                mission.Demarrer();
                mission.SignalerClientAbsent(dateLivraisonEffective.Value, preuveOuCommentaire);
                return mission;
            default:
                throw new ArgumentException("L'état persisté de la mission est incohérent.", nameof(statut));
        }
    }

    private static string? NormaliserPreuve(string? preuve)
        => string.IsNullOrWhiteSpace(preuve) ? null : preuve.Trim();
}
