namespace FreshCare.Core.Modele.Clients;

/// <summary>
/// Client particulier bénéficiant d'un programme de fidélité (10 % dès 100 points).
/// Doit solder sa commande avant retrait ou livraison (RG-04).
/// </summary>
public class ClientParticulier : Client
{
    public const int SeuilPointsRemise = 100;
    public const decimal TauxRemiseFidelite = 0.10m;

    public required string Prenom
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Le prénom est obligatoire pour un client particulier.", nameof(Prenom));
            field = value.Trim();
        }
    }

    public int PointsFidelite
    {
        get;
        set
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(PointsFidelite), "Les points de fidélité ne peuvent pas être négatifs.");
            field = value;
        }
    }

    public void AjouterPoints(int points)
    {
        if (points <= 0)
            throw new ArgumentOutOfRangeException(nameof(points), "Le nombre de points ajoutés doit être strictement positif.");
        PointsFidelite += points;
    }

    public override decimal CalculerTauxRemise()
        => PointsFidelite >= SeuilPointsRemise ? TauxRemiseFidelite : 0m;

    public override string ObtenirNomComplet()
        => $"{Prenom} {Nom}".Trim();
}
