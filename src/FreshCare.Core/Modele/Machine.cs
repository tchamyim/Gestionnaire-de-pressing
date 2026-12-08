namespace FreshCare.Core.Modele;

/// <summary>Équipement de production du pressing et son état opérationnel.</summary>
public sealed class Machine
{
    public int Id { get; set; }
    public string Reference { get; private set; }
    public string Nom { get; private set; }
    public TypeMachine Type { get; private set; }
    public decimal CapaciteKg { get; private set; }
    public EtatMachine Etat { get; private set; }
    public DateTime? DateDerniereMaintenance { get; private set; }

    public Machine(string reference, string nom, TypeMachine type, decimal capaciteKg = 10m,
        EtatMachine etat = EtatMachine.Disponible, DateTime? dateDerniereMaintenance = null)
    {
        if (string.IsNullOrWhiteSpace(reference)) throw new ArgumentException("La référence de la machine est obligatoire (ex. LAV-01).", nameof(reference));
        if (string.IsNullOrWhiteSpace(nom)) throw new ArgumentException("Le nom de la machine est obligatoire.", nameof(nom));
        if (capaciteKg < 0) throw new ArgumentOutOfRangeException(nameof(capaciteKg), "La capacité (kg) ne peut pas être négative (mettez 0 pour une presse ou table à repasser).");
        Reference = reference.Trim().ToUpperInvariant();
        Nom = nom.Trim();
        Type = type;
        CapaciteKg = capaciteKg;
        Etat = etat;
        DateDerniereMaintenance = dateDerniereMaintenance;
    }

    public void Modifier(string nom, TypeMachine type, decimal capaciteKg)
    {
        if (string.IsNullOrWhiteSpace(nom)) throw new ArgumentException("Le nom de la machine est obligatoire.", nameof(nom));
        if (capaciteKg < 0) throw new ArgumentOutOfRangeException(nameof(capaciteKg), "La capacité (kg) ne peut pas être négative (mettez 0 pour une presse ou table à repasser).");
        Nom = nom.Trim();
        Type = type;
        CapaciteKg = capaciteKg;
    }

    public void Demarrer()
    {
        if (Etat != EtatMachine.Disponible)
            throw new InvalidOperationException("Seule une machine disponible peut être démarrée.");
        Etat = EtatMachine.EnMarche;
    }

    public void SignalerPanne()
    {
        if (Etat == EtatMachine.EnMaintenance)
            throw new InvalidOperationException("Une machine en maintenance ne peut pas être déclarée en panne.");
        Etat = EtatMachine.EnPanne;
    }

    public void MettreEnMaintenance(DateTime? date = null)
    {
        Etat = EtatMachine.EnMaintenance;
        DateDerniereMaintenance = date ?? DateTime.Now;
    }

    public void RemettreEnService()
    {
        if (Etat is not (EtatMachine.EnMaintenance or EtatMachine.EnPanne))
            throw new InvalidOperationException("Seule une machine en panne ou en maintenance peut être remise en service.");
        Etat = EtatMachine.Disponible;
    }

    public void RestaurerEtat(EtatMachine etat, DateTime? dateDerniereMaintenance)
    {
        Etat = etat;
        DateDerniereMaintenance = dateDerniereMaintenance;
    }
}
