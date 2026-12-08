using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>
/// Service de traçabilité (Journal d'audit en ajout seul — RG-19).
/// Dépend uniquement de IRepository&lt;JournalAudit&gt; (testable en mémoire avec xUnit).
/// </summary>
public sealed class AuditService(IRepository<JournalAudit> depotAudit)
{
    public async Task EnregistrerAsync(int? employeId, string typeAction, string details, string? nomPoste = null)
    {
        if (string.IsNullOrWhiteSpace(typeAction))
            throw new ArgumentException("Le type d'action d'audit est obligatoire.", nameof(typeAction));

        var entree = new JournalAudit(
            Id: 0,
            DateAction: DateTime.Now,
            EmployeId: employeId,
            NomPoste: string.IsNullOrWhiteSpace(nomPoste) ? Environment.MachineName : nomPoste.Trim(),
            TypeAction: typeAction.Trim().ToUpperInvariant(),
            Details: details.Trim()
        );

        await depotAudit.AjouterAsync(entree);
    }

    /// <summary>
    /// Recherche et filtre les logs d'audit grâce à LINQ (réservé à l'Administrateur).
    /// </summary>
    public async Task<List<JournalAudit>> RechercherLogsAsync(
        DateTime? debut = null,
        DateTime? fin = null,
        int? employeId = null,
        string? typeAction = null)
    {
        var tous = await depotAudit.ListerToutAsync();

        return tous
            .Where(l => !debut.HasValue || l.DateAction >= debut.Value)
            .Where(l => !fin.HasValue || l.DateAction <= fin.Value)
            .Where(l => !employeId.HasValue || l.EmployeId == employeId.Value)
            .Where(l => string.IsNullOrWhiteSpace(typeAction)
                        || l.TypeAction.Contains(typeAction.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(l => l.DateAction)
            .ToList();
    }
}