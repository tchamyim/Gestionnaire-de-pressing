namespace FreshCare.Core.Modele;

/// <summary>Article de stock dont les sorties sont limitées à la quantité disponible.</summary>
public sealed class Consommable
{
    public int Id { get; set; }
    public string Nom { get; private set; }
    public string Unite { get; private set; }
    public decimal QuantiteStock { get; private set; }
    public decimal SeuilAlerte { get; private set; }
    public DateTime DerniereMaj { get; private set; }
    public bool EstEnAlerte => QuantiteStock <= SeuilAlerte;

    public Consommable(string nom, string unite, decimal quantiteStock = 0m, decimal seuilAlerte = 5m,
        DateTime? derniereMaj = null)
    {
        ValiderTexte(nom, nameof(nom));
        ValiderTexte(unite, nameof(unite));
        if (quantiteStock < 0) throw new ArgumentOutOfRangeException(nameof(quantiteStock));
        if (seuilAlerte < 0) throw new ArgumentOutOfRangeException(nameof(seuilAlerte));
        Nom = nom.Trim();
        Unite = unite.Trim();
        QuantiteStock = quantiteStock;
        SeuilAlerte = seuilAlerte;
        DerniereMaj = derniereMaj ?? DateTime.Now;
    }

    public void Modifier(string nom, string unite, decimal seuilAlerte)
    {
        ValiderTexte(nom, nameof(nom));
        ValiderTexte(unite, nameof(unite));
        if (seuilAlerte < 0) throw new ArgumentOutOfRangeException(nameof(seuilAlerte));
        Nom = nom.Trim();
        Unite = unite.Trim();
        SeuilAlerte = seuilAlerte;
        DerniereMaj = DateTime.Now;
    }

    public void EnregistrerEntree(decimal quantite)
    {
        ValiderQuantite(quantite);
        QuantiteStock += quantite;
        DerniereMaj = DateTime.Now;
    }

    public void EnregistrerSortie(decimal quantite)
    {
        ValiderQuantite(quantite);
        if (quantite > QuantiteStock)
            throw new FreshCare.Core.Exceptions.StockInsuffisantException(Nom, QuantiteStock, quantite);
        QuantiteStock -= quantite;
        DerniereMaj = DateTime.Now;
    }

    public void RestaurerQuantite(decimal quantite, DateTime? derniereMaj = null)
    {
        if (quantite < 0) throw new ArgumentOutOfRangeException(nameof(quantite));
        QuantiteStock = quantite;
        DerniereMaj = derniereMaj ?? DateTime.Now;
    }

    private static void ValiderQuantite(decimal quantite)
    {
        if (quantite <= 0) throw new ArgumentOutOfRangeException(nameof(quantite), "La quantité doit être positive.");
    }

    private static void ValiderTexte(string value, string parametre)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("La valeur est obligatoire.", parametre);
    }
}
