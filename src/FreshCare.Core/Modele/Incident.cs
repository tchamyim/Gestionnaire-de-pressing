namespace FreshCare.Core.Modele;

/// <summary>Réclamation ou incident atelier rattaché à une commande.</summary>
public sealed class Incident
{
    public int Id { get; set; }
    public int CommandeId { get; private set; }
    public int? ArticleId { get; private set; }
    public int EmployeId { get; private set; }
    public CategorieIncident Categorie { get; private set; }
    public string Description { get; private set; }
    public StatutIncident Statut { get; private set; }
    public string? Resolution { get; private set; }
    public DateTime DateCreation { get; private set; }
    public DateTime? DateResolution { get; private set; }

    public Incident(int commandeId, int? articleId, int employeId, CategorieIncident categorie,
        string description, DateTime? dateCreation = null)
    {
        if (commandeId <= 0) throw new ArgumentOutOfRangeException(nameof(commandeId));
        if (articleId is <= 0) throw new ArgumentOutOfRangeException(nameof(articleId));
        if (employeId <= 0) throw new ArgumentOutOfRangeException(nameof(employeId));
        if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("La description est obligatoire.", nameof(description));

        CommandeId = commandeId;
        ArticleId = articleId;
        EmployeId = employeId;
        Categorie = categorie;
        Description = description.Trim();
        Statut = StatutIncident.Ouvert;
        DateCreation = dateCreation ?? DateTime.Now;
    }

    public void Modifier(CategorieIncident categorie, string description)
    {
        if (Statut == StatutIncident.Resolu)
            throw new InvalidOperationException("Un incident résolu ne peut plus être modifié.");
        if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("La description est obligatoire.", nameof(description));
        Categorie = categorie;
        Description = description.Trim();
    }

    public void MarquerEnCours()
    {
        if (Statut != StatutIncident.Ouvert)
            throw new InvalidOperationException("Seul un incident ouvert peut passer en cours.");
        Statut = StatutIncident.EnCours;
    }

    public void Resoudre(string resolution, DateTime? dateResolution = null)
    {
        if (Statut == StatutIncident.Resolu)
            throw new InvalidOperationException("Cet incident est déjà résolu.");
        if (string.IsNullOrWhiteSpace(resolution)) throw new ArgumentException("La résolution est obligatoire.", nameof(resolution));
        Resolution = resolution.Trim();
        DateResolution = dateResolution ?? DateTime.Now;
        Statut = StatutIncident.Resolu;
    }

    /// <summary>Hydratation des champs contrôlés depuis un dépôt de persistance.</summary>
    public void RestaurerEtat(StatutIncident statut, string? resolution, DateTime? dateResolution)
    {
        if (statut == StatutIncident.Resolu && (string.IsNullOrWhiteSpace(resolution) || !dateResolution.HasValue))
            throw new ArgumentException("Un incident résolu doit contenir sa résolution et sa date.");
        Statut = statut;
        Resolution = resolution;
        DateResolution = dateResolution;
    }
}
