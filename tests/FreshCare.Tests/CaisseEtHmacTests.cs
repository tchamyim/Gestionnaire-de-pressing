// [T4.10] Junior — Module 4 : tests xUnit de la caisse et de la signature HMAC des QR codes
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Services;
using FreshCare.Infrastructure.Documents;

namespace FreshCare.Tests;

public sealed class CaisseEtHmacTests
{
    private const string CleDeTest = "cle-de-test-xunit-fresh-and-care-2026-0123456789";

    private readonly HorlogeFixe _horloge = new(new DateTime(2026, 12, 8, 10, 0, 0));
    private readonly RepositoryMemoire<Client> _clients = new();
    private readonly RepositoryMemoire<Commande> _commandes = new();
    private readonly RepositoryMemoire<Paiement> _paiements = new();
    private readonly RepositoryMemoire<MouvementCaisse> _mouvements = new();
    private readonly RepositoryMemoire<JournalAudit> _journal = new();
    private readonly HmacQrHelper _hmac = new(CleDeTest);
    private readonly CaisseService _caisse;
    private int _numeroCommande;

    // xUnit crée une nouvelle instance de la classe pour CHAQUE test : les données ne se mélangent pas.
    public CaisseEtHmacTests()
    {
        _caisse = new CaisseService(_commandes, _paiements, _mouvements, new AuditService(_journal), _hmac, _horloge);
    }

    // ───────────── Test 1 : solde espèces vs Mobile Money ─────────────
    [Fact]
    public async Task SoldeEspeces_IgnoreLeMobileMoney_MaisLaCommandeEstSoldee()
    {
        Commande commande = await CreerCommandeAsync(20_000m);

        await _caisse.EnregistrerPaiementAsync(commande.Id, 8_000m, ModePaiement.Especes, employeId: 1);
        await _caisse.EnregistrerPaiementAsync(commande.Id, 12_000m, ModePaiement.MobileMoney, employeId: 1);
        await _caisse.EnregistrerMouvementCaisseAsync(TypeMouvementCaisse.Entree, 5_000m, "Fond de caisse", employeId: 1);
        await _caisse.EnregistrerMouvementCaisseAsync(TypeMouvementCaisse.Sortie, 1_500m, "Achat lessive", employeId: 1);

        decimal soldeTiroir = await _caisse.CalculerSoldeEspecesAsync();
        decimal reste = await _caisse.CalculerResteAPayerAsync(commande.Id);

        Assert.Equal(11_500m, soldeTiroir); // 8 000 + 5 000 − 1 500 : le Mobile Money n'entre pas dans le tiroir…
        Assert.Equal(0m, reste);            // … mais il solde bien l'impayé du client.
    }

    // ───────────── Test 2 : paiement > reste à payer ─────────────
    [Fact]
    public async Task Paiement_SuperieurAuReste_LevePaiementInvalideException()
    {
        Commande commande = await CreerCommandeAsync(10_000m);
        await _caisse.EnregistrerPaiementAsync(commande.Id, 6_000m, ModePaiement.Especes, employeId: 1);

        var erreur = await Assert.ThrowsAsync<PaiementInvalideException>(
            () => _caisse.EnregistrerPaiementAsync(commande.Id, 5_000m, ModePaiement.CarteBancaire, employeId: 1));

        Assert.Contains("dépasse le reste à payer", erreur.Message);
        Assert.Single(await _paiements.ObtenirTousAsync());                                  // refusé = pas enregistré
        Assert.Contains(await _journal.ObtenirTousAsync(), l => l.TypeAction == "PAIEMENT_REFUSE"); // mais tracé dans l'audit
    }

    // ───────────── Test 3 : signature HMAC valide acceptée ─────────────
    [Fact]
    public async Task SignatureHmac_Valide_EstAcceptee()
    {
        Commande commande = await CreerCommandeAsync(15_000m);
        Paiement paiement = await _caisse.EnregistrerPaiementAsync(commande.Id, 15_000m, ModePaiement.Especes, employeId: 1);
        ContenuQr contenu = ContenuQr.PourRecu(paiement, commande.Numero);

        bool signatureValide = _hmac.VerifierSignatureHmac(contenu.Payload, paiement.SignatureQrHmac);
        DocumentVerifie document = await CreerVerificateur().VerifierAsync(contenu.AvecSignature(paiement.SignatureQrHmac), employeId: 1);

        Assert.True(signatureValide);
        Assert.Equal(commande.Numero, document.NumeroCommande);
        Assert.Equal(15_000m, document.Montant);
        Assert.Equal(0m, document.ResteAPayer);
        Assert.Contains(await _journal.ObtenirTousAsync(),
            l => l.TypeAction == VerificationQrService.ActionAudit && l.Details.StartsWith("AUTHENTIQUE"));
    }

    // ───────────── Test 4 : payload altéré rejeté ─────────────
    [Fact]
    public async Task PayloadAltere_EstRejete_QrCodeFalsifieException()
    {
        Commande commande = await CreerCommandeAsync(15_000m);
        Paiement paiement = await _caisse.EnregistrerPaiementAsync(commande.Id, 1_500m, ModePaiement.Especes, employeId: 1);
        string texteQr = ContenuQr.PourRecu(paiement, commande.Numero).AvecSignature(paiement.SignatureQrHmac);

        // Le fraudeur transforme « 1 500 FCFA » en « 15 000 FCFA » dans le contenu du QR code.
        string texteFalsifie = texteQr.Replace("|1500|", "|15000|");

        Assert.NotEqual(texteQr, texteFalsifie);
        await Assert.ThrowsAsync<QrCodeFalsifieException>(() => CreerVerificateur().VerifierAsync(texteFalsifie, employeId: 1));
        Assert.Contains(await _journal.ObtenirTousAsync(),
            l => l.TypeAction == VerificationQrService.ActionAudit && l.Details.StartsWith("FALSIFIÉ"));
    }

    // ───────────── Tests bonus ─────────────
    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    public async Task Paiement_MontantNulOuNegatif_EstRefuse(int montant)
    {
        Commande commande = await CreerCommandeAsync(5_000m);

        await Assert.ThrowsAsync<PaiementInvalideException>(
            () => _caisse.EnregistrerPaiementAsync(commande.Id, montant, ModePaiement.Especes, employeId: 1));
        Assert.Empty(await _paiements.ObtenirTousAsync());
    }

    [Fact]
    public async Task SortieDeCaisse_SuperieureAuTiroir_EstRefusee()
    {
        await _caisse.EnregistrerMouvementCaisseAsync(TypeMouvementCaisse.Entree, 2_000m, "Fond de caisse", employeId: 1);

        await Assert.ThrowsAsync<MouvementCaisseInvalideException>(
            () => _caisse.EnregistrerMouvementCaisseAsync(TypeMouvementCaisse.Sortie, 5_000m, "Versement banque", employeId: 1));
        Assert.Equal(2_000m, await _caisse.CalculerSoldeEspecesAsync());
    }

    [Fact]
    public void QrCode_EstUneImagePng()
    {
        byte[] png = HmacQrHelper.GenererQrCodePng("FC1|REC|CMD-2026-0001|1500|Especes|20261208100000|signature");

        Assert.True(png.Length > 100);
        Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }, png[..4]); // signature d'un fichier PNG
    }

    // ───────────── Outils ─────────────
    private async Task<Commande> CreerCommandeAsync(decimal prix)
    {
        var client = new ClientParticulier { Nom = "MBALLA", Prenom = "Aïcha", Telephone = "699 00 00 00" };
        client.Id = await _clients.AjouterAsync(client);

        var commande = new Commande
        {
            Numero = $"CMD-2026-{++_numeroCommande:D4}",
            ClientId = client.Id,
            DateDepot = _horloge.Maintenant,
            DateRetraitPrevue = _horloge.Maintenant.AddDays(2),
            Articles = [new VetementCourant { Code = "A1", Designation = "Costume", Quantite = 1, PrixUnitaire = prix }]
        };
        commande.Id = await _commandes.AjouterAsync(commande);
        return commande;
    }

    private VerificationQrService CreerVerificateur() =>
        new(_hmac, _commandes, _paiements, _clients, new AuditService(_journal));
}
