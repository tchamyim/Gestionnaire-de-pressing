using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.Tests;

public class SecuriteEtLicenceTests
{
    private static (AuthService Auth, AuditService Audit, RepositoryMemoire<JournalAudit> RepoAudit) CreerAuth(Func<DateTime>? horloge = null)
    {
        var repoEmp = new RepositoryMemoire<Employe>(e => e.Id, (e, id) => e.Id = id);
        var repoAudit = new RepositoryMemoire<JournalAudit>(a => (int)a.Id, (_, _) => { });
        var audit = new AuditService(repoAudit);
        var auth = new AuthService(repoEmp, audit, horloge);
        return (auth, audit, repoAudit);
    }

    [Fact]
    public async Task Connecter_MotDePasseValide_ReussitEtTraceAudit()
    {
        // Arrange
        var (auth, audit, _) = CreerAuth();
        await auth.CreerEmployeAsync("EMP-01", "Bouguia", "Josiane", "699112233", "j@fc.cm", "josiane", "Secret123!", RoleEmploye.Admin);

        // Act
        var connecte = await auth.ConnecterAsync("josiane", "Secret123!");
        var logs = await audit.RechercherLogsAsync(typeAction: "LOGIN_OK");

        // Assert
        Assert.Equal("Josiane BOUGUIA", connecte.ObtenirNomComplet());
        Assert.Single(logs);
    }

    [Fact]
    public async Task Connecter_CinqEchecsConsecutifs_VerrouilleLeCompte()
    {
        // Arrange
        var dateFixe = new DateTime(2026, 12, 8, 9, 0, 0);
        var (auth, _, _) = CreerAuth(() => dateFixe);
        await auth.CreerEmployeAsync("EMP-02", "Ndiaye", "Awa", "677001122", null, "awa", "BonMdp2026", RoleEmploye.Reception);

        // Act : 5 mauvais mots de passe
        for (int i = 0; i < 5; i++)
        {
            await Assert.ThrowsAsync<AuthentificationException>(() => auth.ConnecterAsync("awa", "MauvaisMdp"));
        }

        // Assert : même avec le BON mot de passe, le compte reste verrouillé 15 min
        var ex = await Assert.ThrowsAsync<AuthentificationException>(() => auth.ConnecterAsync("awa", "BonMdp2026"));
        Assert.Contains("verrouillé", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AuthService_PermissionRefuseePourLivreur_LeveAccesRefuseException()
    {
        var (auth, _, _) = CreerAuth();
        await auth.CreerEmployeAsync("EMP-03", "Mbarga", "Paul", "655001122", null, "paul", "Livreur123", RoleEmploye.Livreur);
        await auth.ConnecterAsync("paul", "Livreur123");

        Assert.Throws<AccesRefuseException>(() => auth.ExigerPermission("TARIFS_MODIFIER"));
    }

    [Fact]
    public async Task Licence_PremierLancement_CreeEssaiDixMinutesValide()
    {
        var maintenant = new DateTime(2026, 12, 8, 10, 0, 0);
        var repoLic = new RepositoryMemoire<Licence>(l => l.Id, (l, id) => l.Id = id);
        var audit = new AuditService(new RepositoryMemoire<JournalAudit>(a => (int)a.Id, (_, _) => { }));
        var service = new LicenceService(repoLic, audit, () => Task.FromResult(maintenant));

        var etat = await service.VerifierAccesAsync("POSTE-JOSIANE");

        Assert.True(etat.EstAutorise);
        Assert.True(etat.EstEssai);
        Assert.Equal(10, (int)etat.TempsRestant.TotalMinutes);
    }

    [Fact]
    public async Task Licence_EssaiExpireApresOnzeMinutes_RefuseAcces()
    {
        var horlogeServeur = new DateTime(2026, 12, 8, 10, 0, 0);
        var repoLic = new RepositoryMemoire<Licence>(l => l.Id, (l, id) => l.Id = id);
        var audit = new AuditService(new RepositoryMemoire<JournalAudit>(a => (int)a.Id, (_, _) => { }));
        var service = new LicenceService(repoLic, audit, () => Task.FromResult(horlogeServeur));

        await service.VerifierAccesAsync("POSTE-JOSIANE"); // démarre l'essai à 10:00
        horlogeServeur = horlogeServeur.AddMinutes(11);    // serveur avance à 10:11

        var etat = await service.VerifierAccesAsync("POSTE-JOSIANE");

        Assert.False(etat.EstAutorise);
        Assert.Equal(TimeSpan.Zero, etat.TempsRestant);
    }

    [Fact]
    public async Task Licence_ActivationCleValidePuisRevocation_Fonctionne()
    {
        var maintenant = new DateTime(2026, 12, 8, 10, 0, 0);
        var repoLic = new RepositoryMemoire<Licence>(l => l.Id, (l, id) => l.Id = id);
        await repoLic.AjouterAsync(new Licence
        {
            CleActivation = "FCARE-2026-KEYC-B2OK",
            EmpreinteInstallation = "DEMO-AVAILABLE",
            EstEssai = false,
            DateDebut = maintenant,
            DateExpiration = maintenant.AddDays(365)
        });
        var audit = new AuditService(new RepositoryMemoire<JournalAudit>(a => (int)a.Id, (_, _) => { }));
        var service = new LicenceService(repoLic, audit, () => Task.FromResult(maintenant));

        var activee = await service.ActiverCleAsync("FCARE-2026-KEYC-B2OK", "POSTE-JOSIANE");
        var etatAvant = await service.VerifierAccesAsync("POSTE-JOSIANE");
        activee.Revoquer();
        await repoLic.MettreAJourAsync(activee);
        var etatApres = await service.VerifierAccesAsync("POSTE-JOSIANE");

        Assert.True(etatAvant.EstAutorise);
        Assert.False(etatAvant.EstEssai);
        Assert.False(etatApres.EstAutorise);
    }

    [Fact]
    public async Task LicenceB2B_Signee_EstValidee_MaisAltereeOuReutiliseeParAutreEntrepriseEstRefusee()
    {
        var maintenant = new DateTime(2026, 12, 8, 12, 0, 0);
        var cleSignee = LicenceB2BHelper.GenererCertificatSigne("Fresh & Care Yaounde", "M012600009999F", 5, maintenant.AddDays(365));

        Assert.True(cleSignee.Length <= 64);
        Assert.True(LicenceB2BHelper.EssayerVerifierCertificat(cleSignee, out var cert));
        Assert.Equal(5, cert!.MaxPostes);

        // Falsification du nombre de postes (5 -> 99) : rejetée immédiatement
        var cleFalsifiee = cleSignee.Replace("|5|", "|99|");
        Assert.False(LicenceB2BHelper.EssayerVerifierCertificat(cleFalsifiee, out _));

        // Activation sur Entreprise 1 OK, mais réutilisation sur Entreprise 2 refusée !
        var repoLic = new RepositoryMemoire<Licence>(l => l.Id, (l, id) => l.Id = id);
        var audit = new AuditService(new RepositoryMemoire<JournalAudit>(a => (int)a.Id, (_, _) => { }));
        var service = new LicenceService(repoLic, audit, () => Task.FromResult(maintenant));

        await service.ActiverCleAsync(cleSignee, "POSTE-ENTREPRISE-1");
        await Assert.ThrowsAsync<CleLicenceInvalideException>(() => service.ActiverCleAsync(cleSignee, "POSTE-ENTREPRISE-2"));
    }

    [Fact]
    public void Forfaits_StarterBloqueModulesAvances_ProEtEntrepriseDebloquentTout()
    {
        var cleStarter = LicenceB2BHelper.GenererCertificatSigne("Pressing Lite", "M0126000111A", 2, DateTime.Today.AddDays(365), ForfaitLicence.Starter);
        var clePro = LicenceB2BHelper.GenererCertificatSigne("Pressing Pro", "M0126000222B", 5, DateTime.Today.AddDays(365), ForfaitLicence.Pro);

        Assert.Equal(ForfaitLicence.Starter, LicenceB2BHelper.DeterminerForfait(cleStarter, estEssai: false));
        Assert.Equal(ForfaitLicence.Pro, LicenceB2BHelper.DeterminerForfait(clePro, estEssai: false));

        // Starter autorise Clients/Atelier/Caisse mais refuse PhotoSearch, Livraisons, Stocks et Naya
        Assert.True(LicenceB2BHelper.AutoriseModule(ForfaitLicence.Starter, "Clients"));
        Assert.True(LicenceB2BHelper.AutoriseModule(ForfaitLicence.Starter, "Atelier"));
        Assert.False(LicenceB2BHelper.AutoriseModule(ForfaitLicence.Starter, "PhotoSearch"));
        Assert.False(LicenceB2BHelper.AutoriseModule(ForfaitLicence.Starter, "Livraisons"));
        Assert.False(LicenceB2BHelper.AutoriseModule(ForfaitLicence.Starter, "Stocks"));
        Assert.False(LicenceB2BHelper.AutoriseModule(ForfaitLicence.Starter, "Naya"));

        // Pro débloque tout
        Assert.True(LicenceB2BHelper.AutoriseModule(ForfaitLicence.Pro, "PhotoSearch"));
        Assert.True(LicenceB2BHelper.AutoriseModule(ForfaitLicence.Pro, "Livraisons"));
        Assert.True(LicenceB2BHelper.AutoriseModule(ForfaitLicence.Pro, "Stocks"));
        Assert.True(LicenceB2BHelper.AutoriseModule(ForfaitLicence.Pro, "Naya"));
    }
}