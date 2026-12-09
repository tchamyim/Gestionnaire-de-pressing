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
/// Gère l'essai gratuit minuté (10 min horodaté par le serveur MySQL — RG-16),
/// l'activation commerciale anti-réutilisation (FCARE-XXXX-XXXX-XXXX ou certificat signé FCARE-ENT|...)
/// et le contrôle du quota de postes autorisés par entreprise (RG-17).
/// </summary>
public sealed partial class LicenceService(
    IRepository<Licence> depotLicences,
    AuditService auditService,
    Func<Task<DateTime>> obtenirHeureServeurAsync)
{
    private const string MarqueurDisponible = "DEMO-AVAILABLE";

    [GeneratedRegex(@"^FCARE-[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}$")]
    private static partial Regex RegexCleLicence();

    /// <summary>
    /// Vérifie si le poste est autorisé à utiliser l'application.
    /// - Si une licence commerciale Entreprise est active sur la base centrale, reconnaît automatiquement les postes
    ///   de la même entreprise dans la limite stricte de MaxPostes.
    /// - Sinon, crée/vérifie la session d'essai de 10 min basée sur NOW() du serveur MySQL.
    /// </summary>
    public async Task<EtatLicence> VerifierAccesAsync(string empreinteInstallation)
    {
        var maintenant = await obtenirHeureServeurAsync();
        var toutes = await depotLicences.ListerToutAsync();
        var empreintePropre = empreinteInstallation.Trim();

        // 1. Vérifier d'abord une licence commerciale active sur ce poste OU partagée par la même entreprise
        var licencePro = toutes
            .Where(l => !l.EstEssai && !l.EmpreinteInstallation.Equals(MarqueurDisponible, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(l => l.DateExpiration)
            .FirstOrDefault();

        if (licencePro is not null)
        {
            if (!licencePro.EstValide(maintenant))
            {
                var raison = licencePro.EstRevoquee
                    ? "Licence entreprise révoquée par l'éditeur."
                    : $"Licence entreprise expirée le {licencePro.DateExpiration:dd/MM/yyyy}. Renouvelez votre clé.";
                return new EtatLicence(false, false, TimeSpan.Zero, raison, licencePro);
            }

            // Enregistrer ce poste s'il ne dépasse pas le quota MaxPostes de l'entreprise
            var postesConnus = toutes
                .Where(l => l.EstEssai || !l.EmpreinteInstallation.Equals(MarqueurDisponible, StringComparison.OrdinalIgnoreCase))
                .Select(l => l.EmpreinteInstallation.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var posteDejaAutorise = postesConnus.Contains(empreintePropre, StringComparer.OrdinalIgnoreCase);
            if (!posteDejaAutorise && postesConnus.Count >= licencePro.MaxPostes)
            {
                return new EtatLicence(false, false, TimeSpan.Zero,
                    $"Quota de postes atteint ({postesConnus.Count}/{licencePro.MaxPostes} postes autorisés pour cette entreprise). Contactez votre administrateur.",
                    licencePro);
            }

            var restePro = licencePro.TempsRestant(maintenant);
            var libelleEntreprise = LicenceB2BHelper.EssayerVerifierCertificat(licencePro.CleActivation, out var cert) && cert is not null
                ? $"{cert.Forfait} · {cert.NomEntreprise} ({cert.MaxPostes} postes)"
                : $"Pro · Licence active ({licencePro.MaxPostes} postes)";
            return new EtatLicence(true, false, restePro, $"{libelleEntreprise} · jusqu'au {licencePro.DateExpiration:dd/MM/yyyy}", licencePro);
        }

        // 2. Sinon, vérifier ou créer la session d'essai serveur pour ce poste
        var licence = toutes
            .Where(l => l.EmpreinteInstallation.Equals(empreintePropre, StringComparison.OrdinalIgnoreCase))
            .OrderBy(l => l.EstEssai)
            .ThenByDescending(l => l.DateExpiration)
            .FirstOrDefault();

        if (licence is null)
        {
            var essai = new Licence
            {
                CleActivation = $"ESSAI-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}",
                EmpreinteInstallation = empreintePropre,
                EstEssai = true,
                DateDebut = maintenant,
                DateExpiration = maintenant.AddMinutes(Licence.DureeEssaiMinutesParDefaut),
                MaxPostes = 5
            };
            await depotLicences.AjouterAsync(essai);
            await auditService.EnregistrerAsync(null, "DEBUT_ESSAI",
                $"Session d'essai démarrée ({Licence.DureeEssaiMinutesParDefaut} min) pour '{empreintePropre}'.");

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
                : "Période d'essai ou licence expirée. Saisissez une clé d'activation commerciale.";

            return new EtatLicence(false, licence.EstEssai, TimeSpan.Zero, raison, licence);
        }

        var reste = licence.TempsRestant(maintenant);
        var msg = licence.EstEssai
            ? $"Mode essai : {Math.Ceiling(reste.TotalMinutes)} min restante(s)."
            : $"Licence active jusqu'au {licence.DateExpiration:dd/MM/yyyy}.";

        return new EtatLicence(true, licence.EstEssai, reste, msg, licence);
    }

    /// <summary>
    /// Active soit une clé commerciale pré-enregistrée (FCARE-XXXX-XXXX-XXXX) avec contrôle anti-réutilisation,
    /// soit un certificat B2B signé cryptographiquement (FCARE-ENT|NomEntreprise|NIU|MaxPostes|Date|Signature).
    /// </summary>
    public async Task<Licence> ActiverCleAsync(string cleActivation, string empreinteInstallation, int? employeId = null)
    {
        var cleBrute = (cleActivation ?? string.Empty).Trim();
        var maintenant = await obtenirHeureServeurAsync();
        var toutes = await depotLicences.ListerToutAsync();

        // Cas 1 : Certificat B2B signé cryptographiquement (FCARE-ENT|...)
        if (LicenceB2BHelper.EssayerVerifierCertificat(cleBrute, out var cert) && cert is not null)
        {
            if (cert.DateExpiration <= maintenant)
                throw new CleLicenceInvalideException("Ce certificat de licence entreprise est expiré.");

            var dejaActive = toutes.FirstOrDefault(l => l.CleActivation.Equals(cert.CleComplete, StringComparison.OrdinalIgnoreCase));
            if (dejaActive is not null && !dejaActive.EmpreinteInstallation.Equals(empreinteInstallation, StringComparison.OrdinalIgnoreCase))
                throw new CleLicenceInvalideException("Cette licence est déjà scellée sur une autre entreprise / installation. Réutilisation interdite.");

            var nouvelle = new Licence
            {
                CleActivation = cert.CleComplete,
                EmpreinteInstallation = empreinteInstallation,
                EstEssai = false,
                DateDebut = maintenant,
                DateExpiration = cert.DateExpiration,
                MaxPostes = cert.MaxPostes
            };
            await depotLicences.AjouterAsync(nouvelle);
            await auditService.EnregistrerAsync(employeId, "ACTIVATION_LICENCE",
                $"Licence B2B activée pour '{cert.NomEntreprise}' (NIU {cert.Niu}, {cert.MaxPostes} postes) sur '{empreinteInstallation}'.");
            return nouvelle;
        }

        // Cas 2 : Clé commerciale standard FCARE-XXXX-XXXX-XXXX présente en base
        var clePropre = cleBrute.ToUpperInvariant();
        if (!RegexCleLicence().IsMatch(clePropre))
            throw new CleLicenceInvalideException(clePropre);

        var licence = toutes.FirstOrDefault(l => l.CleActivation.Equals(clePropre, StringComparison.OrdinalIgnoreCase));
        if (licence is null || !licence.EstValide(maintenant))
            throw new CleLicenceInvalideException(clePropre);

        // Anti-réutilisation : si déjà scellée sur une autre installation (autre que DEMO-AVAILABLE)
        if (!licence.EstEssai
            && !licence.EmpreinteInstallation.Equals(MarqueurDisponible, StringComparison.OrdinalIgnoreCase)
            && !licence.EmpreinteInstallation.Equals(empreinteInstallation, StringComparison.OrdinalIgnoreCase))
        {
            throw new CleLicenceInvalideException(
                $"La clé '{clePropre}' est déjà activée sur une autre installation ({licence.EmpreinteInstallation}). Réutilisation impossible.");
        }

        licence.EmpreinteInstallation = empreinteInstallation;
        licence.EstEssai = false;
        await depotLicences.MettreAJourAsync(licence);

        await auditService.EnregistrerAsync(employeId, "ACTIVATION_LICENCE",
            $"Clé '{clePropre}' activée pour le poste '{empreinteInstallation}'.");

        return licence;
    }

    public async Task<List<string>> ListerPostesEnregistresAsync()
    {
        var toutes = await depotLicences.ListerToutAsync();
        return toutes
            .Where(l => !l.EmpreinteInstallation.Equals(MarqueurDisponible, StringComparison.OrdinalIgnoreCase))
            .Select(l => l.EmpreinteInstallation.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToList();
    }
}
