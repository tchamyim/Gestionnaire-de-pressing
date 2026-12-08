using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>
/// Service de gestion de la grille tarifaire FCFA (modifications réservées à l'Administrateur).
/// </summary>
public class TarifService(
    IRepository<TarifReference> tarifRepository,
    Func<int?, string, string, Task>? auditCallback = null)
{
    public async Task<List<TarifReference>> ListerTarifsAsync()
    {
        var tarifs = await tarifRepository.ListerToutAsync();
        return tarifs
            .OrderBy(t => t.Categorie)
            .ThenBy(t => t.Designation, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<List<TarifReference>> ListerParCategorieAsync(CategorieArticle categorie)
    {
        var tarifs = await ListerTarifsAsync();
        return tarifs.Where(t => t.Categorie == categorie).ToList();
    }

    public async Task<TarifReference?> ObtenirParCodeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        var codeNormalise = code.Trim().ToUpperInvariant();
        var tarifs = await tarifRepository.ListerToutAsync();
        return tarifs.FirstOrDefault(t => string.Equals(t.Code, codeNormalise, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<int> AjouterTarifAsync(
        TarifReference tarif,
        RoleEmploye roleEmploye,
        int? employeId = null)
    {
        ArgumentNullException.ThrowIfNull(tarif);
        VerifierDroitAdmin(roleEmploye, "Ajout d'un tarif");

        var existant = await ObtenirParCodeAsync(tarif.Code);
        if (existant is not null)
            throw new CommandeInvalideException($"Un tarif avec le code '{tarif.Code}' existe déjà.");

        var id = await tarifRepository.AjouterAsync(tarif);
        if (auditCallback is not null)
        {
            await auditCallback(
                employeId,
                "MODIF_TARIF",
                $"Ajout tarif {tarif.Code} ({tarif.Designation}) : {tarif.PrixBase:N0} FCFA (coeff {tarif.CoefficientDefaut:0.##})");
        }

        return id;
    }

    public async Task MettreAJourTarifAsync(
        TarifReference tarif,
        RoleEmploye roleEmploye,
        int? employeId = null)
    {
        ArgumentNullException.ThrowIfNull(tarif);
        VerifierDroitAdmin(roleEmploye, "Modification de la grille tarifaire");

        var existant = await tarifRepository.ObtenirParIdAsync(tarif.Id);
        if (existant is null)
            throw new CommandeInvalideException($"Tarif #{tarif.Id} introuvable.");

        await tarifRepository.MettreAJourAsync(tarif);
        if (auditCallback is not null)
        {
            await auditCallback(
                employeId,
                "MODIF_TARIF",
                $"Modification tarif {tarif.Code} ({tarif.Designation}) : {tarif.PrixBase:N0} FCFA (coeff {tarif.CoefficientDefaut:0.##})");
        }
    }

    public async Task SupprimerTarifAsync(
        int tarifId,
        RoleEmploye roleEmploye,
        int? employeId = null)
    {
        VerifierDroitAdmin(roleEmploye, "Suppression d'un tarif");

        var existant = await tarifRepository.ObtenirParIdAsync(tarifId);
        if (existant is null)
            throw new CommandeInvalideException($"Tarif #{tarifId} introuvable.");

        await tarifRepository.SupprimerAsync(tarifId);
        if (auditCallback is not null)
        {
            await auditCallback(employeId, "MODIF_TARIF", $"Suppression tarif {existant.Code} ({existant.Designation})");
        }
    }

    private static void VerifierDroitAdmin(RoleEmploye roleEmploye, string action)
    {
        if (roleEmploye != RoleEmploye.Admin)
            throw new AccesRefuseException(roleEmploye, action);
    }
}
