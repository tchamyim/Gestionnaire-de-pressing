namespace FreshCare.Core.Modele.Clients;

/// <summary>
/// Client professionnel (hôtel, entreprise, restaurant) avec remise négociée (0 à 25 %)
/// et autorisation de retrait à crédit dans la limite du plafond configuré (RG-05).
/// </summary>
public class ClientProfessionnel : Client
{
    public const decimal TauxRemiseMax = 0.25m;

    public required string RaisonSociale
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("La raison sociale est obligatoire.", nameof(RaisonSociale));
            field = value.Trim();
        }
    }

    public required string NumeroContribuable
    {
        get;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Le numéro contribuable (NIU) est obligatoire.", nameof(NumeroContribuable));
            field = value.Trim();
        }
    }

    public decimal TauxRemiseNegocie
    {
        get;
        set
        {
            if (value < 0m || value > TauxRemiseMax)
                throw new ArgumentOutOfRangeException(nameof(TauxRemiseNegocie), "Le taux de remise négocié doit être compris entre 0 % et 25 % (0.00 à 0.25).");
            field = value;
        }
    }

    public decimal PlafondCredit
    {
        get;
        set
        {
            if (value < 0m)
                throw new ArgumentOutOfRangeException(nameof(PlafondCredit), "Le plafond de crédit ne peut pas être négatif.");
            field = value;
        }
    }

    public override decimal CalculerTauxRemise() => TauxRemiseNegocie;

    public override bool PeutRetirerACredit(decimal encoursTotal)
        => PlafondCredit > 0m && encoursTotal >= 0m && encoursTotal <= PlafondCredit;

    public override string ObtenirNomComplet() => RaisonSociale;
}
