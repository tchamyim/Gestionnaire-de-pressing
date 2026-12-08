using System.Text.RegularExpressions;
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

public record EtatLicence(
    bool EstAutorise,
    bool EstEssai,
    TimeSpan TempsRestant,
    string Message,
    Licence? LicenceActive);

/// <summary>
/// Gère l'essai gratuit minuté (10 min horodaté par le serveur MySQL — RG-16)
/// et l'activation par clé commerciale FCARE-XXXX-XXXX-XXXX (RG-17).
/// </summary>
public sealed partial class LicenceService(
    IRepository<Licence> depotLicences,
    AuditService auditService,
    Func<Task<DateTime>> obtenirHeureServeurAsync)
{
    [GeneratedRegex(@"^FCARE-[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}$")]
    private static partial Regex RegexCleLicence();

    /// <summary>
    /// Vérifie si le poste est autorisé à utiliser l'application.
    /// Au 1er lancement, crée automatiquement une session d'essai de 10 min basée sur NOW() du serveur.
    /// </summary>
    public async Task<EtatLicence> VerifierAccesAsync(string empreinteInstallation)
    {
        var maintenant = await obtenirHeureServeurAsync();
        var toutes = await depotLicences.ListerToutAsync();

        // Priorité à une licence commerciale (non essai) liée à ce poste
        var licence = toutes
            .Where(l => l.EmpreinteInstallation.Equals(empreinteInstallation.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(l => l.EstEssai)
            .ThenByDescending(l => l.DateExpiration)
            .FirstOrDefault();

        if (licence is null)
        {
            var essai = new Licence
            {
                CleActivation = $"ESSAI-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}",
                EmpreinteInstallation = empreinteInstallation,
                EstEssai = true,
                DateDebut = maintenant,
                DateExpiration = maintenant.AddMinutes(Licence.DureeEssaiMinutesParDefaut),
                MaxPostes = 5
            };
            await depotLicences.AjouterAsync(essai);
            await auditService.EnregistrerAsync(null, "DEBUT_ESSAI",
                $"Session d'essai démarrée ({Licence.DureeEssaiMinutesParDefaut} min) pour '{empreinteInstallation}'.");

            return new EtatLicence(
                EstAutorise: true,
                EstEssai: true,
                TempsRestant: essai.TempsRestant(maintenant),
                Message: $"Mode essai actif ({Licence.DureeEssaiMinutesParDefaut} min restantes).",
                LicenceActive: essai);
        }

        if (!licence.EstValide(maintenant))
        {
            var raison = licence.EstRevoquee
                ? "Licence révoquée par l'administrateur."
                : "Période d'essai ou licence expirée. Saisissez une clé d'activation.";

            return new EtatLicence(false, licence.EstEssai, TimeSpan.Zero, raison, licence);
        }

        var reste = licence.TempsRestant(maintenant);
        var msg = licence.EstEssai
            ? $"Mode essai : {Math.Ceiling(reste.TotalMinutes)} min restante(s)."
            : $"Licence active jusqu'au {licence.DateExpiration:dd/MM/yyyy}.";

        return new EtatLicence(true, licence.EstEssai, reste, msg, licence);
    }

    /// <summary>
    /// Active une clé commerciale présente en base (ex. FCARE-2026-KEYC-B2OK).
    /// </summary>
    public async Task<Licence> ActiverCleAsync(string cleActivation, string empreinteInstallation, int? employeId = null)
    {
        var clePropre = cleActivation.Trim().ToUpperInvariant();
        if (!RegexCleLicence().IsMatch(clePropre))
            throw new CleLicenceInvalideException(clePropre);

        var maintenant = await obtenirHeureServeurAsync();
        var toutes = await depotLicences.ListerToutAsync();
        var licence = toutes.FirstOrDefault(l => l.CleActivation.Equals(clePropre, StringComparison.OrdinalIgnoreCase));

        if (licence is null || !licence.EstValide(maintenant))
            throw new CleLicenceInvalideException(clePropre);

        licence.EmpreinteInstallation = empreinteInstallation;
        licence.EstEssai = false;
        await depotLicences.MettreAJourAsync(licence);

        await auditService.EnregistrerAsync(employeId, "ACTIVATION_LICENCE",
            $"Clé '{clePropre}' activée pour le poste '{empreinteInstallation}'.");

        return licence;
    }
}