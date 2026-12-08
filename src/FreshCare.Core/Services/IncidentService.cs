using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>Création, modification, suivi et résolution des réclamations.</summary>
public sealed class IncidentService(IRepository<Incident> depot, AuditService audit)
{
    public async Task<List<Incident>> ListerAsync(StatutIncident? statut = null)
    {
        var liste = await depot.ListerToutAsync();
        return liste.Where(i => !statut.HasValue || i.Statut == statut.Value)
            .OrderByDescending(i => i.DateCreation).ToList();
    }

    public Task<Incident?> ObtenirParIdAsync(int id) => depot.ObtenirParIdAsync(id);

    public async Task<Incident> CreerAsync(int commandeId, int? articleId, Employe employe,
        CategorieIncident categorie, string description)
    {
        var incident = new Incident(commandeId, articleId, employe.Id, categorie, description);
        var id = await depot.AjouterAsync(incident);
        if (incident.Id == 0) incident.Id = id;
        await audit.EnregistrerAsync(employe.Id > 0 ? employe.Id : null, "INCIDENT_CREE",
            $"Incident #{incident.Id} créé pour la commande #{commandeId} ({categorie}).");
        return incident;
    }

    public async Task ModifierAsync(Incident incident, CategorieIncident categorie, string description, Employe employe)
    {
        incident.Modifier(categorie, description);
        await depot.MettreAJourAsync(incident);
        await audit.EnregistrerAsync(employe.Id > 0 ? employe.Id : null, "INCIDENT_MODIFIE", $"Incident #{incident.Id} modifié.");
    }

    public async Task MarquerEnCoursAsync(int id, Employe employe)
    {
        var incident = await ObtenirObligatoireAsync(id);
        incident.MarquerEnCours();
        await depot.MettreAJourAsync(incident);
        await audit.EnregistrerAsync(employe.Id > 0 ? employe.Id : null, "INCIDENT_EN_COURS", $"Incident #{id} pris en charge.");
    }

    public async Task ResoudreAsync(int id, string resolution, Employe employe)
    {
        var incident = await ObtenirObligatoireAsync(id);
        incident.Resoudre(resolution);
        await depot.MettreAJourAsync(incident);
        await audit.EnregistrerAsync(employe.Id > 0 ? employe.Id : null, "INCIDENT_RESOLU", $"Incident #{id} résolu : {incident.Resolution}");
    }

    private async Task<Incident> ObtenirObligatoireAsync(int id)
        => await depot.ObtenirParIdAsync(id) ?? throw new KeyNotFoundException($"Incident #{id} introuvable.");
}
