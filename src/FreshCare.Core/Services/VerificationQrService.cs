// [T4.9] Junior — Module 4 : logique du vérificateur d'authenticité (utilisée par QrVerifyViewModel)
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>
/// Vérifie un QR code de facture ou de reçu en 3 étapes :
/// 1) format Fresh &amp; Care, 2) signature HMAC-SHA256 recalculée avec la clé secrète,
/// 3) présence et cohérence du document dans MySQL. Chaque vérification est tracée (VERIF_QRCODE).
/// </summary>
public sealed class VerificationQrService(
    ISignatureHmac signature,
    IRepository<Commande> commandes,
    IRepository<Paiement> paiements,
    IRepository<Client> clients,
    AuditService audit)
{
    public const string ActionAudit = "VERIF_QRCODE";

    /// <summary>Renvoie le document authentique avec son statut réel.</summary>
    /// <exception cref="QrCodeFalsifieException">QR illisible, signature fausse ou document absent/modifié en base.</exception>
    public async Task<DocumentVerifie> VerifierAsync(string? texteQr, int employeId)
    {
        // 1) Format : est-ce bien un QR Fresh & Care ?
        if (!ContenuQr.TryLire(texteQr, out ContenuQr? contenu, out string payload, out string signatureLue))
        {
            throw await RejeterAsync(employeId, Abreger(texteQr), "QR code illisible ou étranger à Fresh & Care.");
        }

        string numero = contenu.NumeroCommande;

        // 2) Cryptographie : sans la clé secrète, impossible de produire une signature valide.
        if (!signature.VerifierSignatureHmac(payload, signatureLue))
        {
            throw await RejeterAsync(employeId, numero,
                "La signature HMAC ne correspond pas : le contenu du QR code a été modifié.");
        }

        // 3) Base MySQL : le document doit exister et correspondre à ce qui est imprimé.
        Commande commande = (await commandes.RechercherAsync(c => c.Numero == numero)).FirstOrDefault()
            ?? throw await RejeterAsync(employeId, numero, $"La commande {numero} n'existe pas dans la base.");

        var paiementsCommande = await paiements.RechercherAsync(p => p.CommandeId == commande.Id);

        string? modePaiement = null;
        if (contenu.Type == TypeDocumentQr.Recu)
        {
            Paiement? paiement = paiementsCommande.FirstOrDefault(p => p.SignatureQrHmac == signatureLue);
            if (paiement is null || paiement.Montant != contenu.Montant)
            {
                throw await RejeterAsync(employeId, numero,
                    "Ce reçu ne correspond à aucun paiement enregistré (supprimé ou modifié).");
            }

            modePaiement = paiement.Mode.Libelle;
        }
        else if (commande.MontantTotal != contenu.Montant)
        {
            throw await RejeterAsync(employeId, numero,
                $"Montant imprimé {contenu.Montant.EnFcfa} ≠ montant réel {commande.MontantTotal.EnFcfa} : facture modifiée.");
        }

        decimal reste = Math.Max(0m, commande.MontantTotal - paiementsCommande.Sum(p => p.Montant));
        Client? client = await clients.ObtenirParIdAsync(commande.ClientId);

        var document = new DocumentVerifie(contenu.Type, numero, client?.ObtenirNomComplet() ?? "Client inconnu",
            contenu.Montant, contenu.Date, modePaiement, commande.Statut, reste);

        await audit.EnregistrerAsync(employeId, ActionAudit,
            $"AUTHENTIQUE — {(contenu.Type == TypeDocumentQr.Recu ? "reçu" : "facture")} {numero} ({contenu.Montant.EnFcfa})");

        return document;
    }

    /// <summary>Trace le refus dans l'audit puis fabrique l'exception à lever.</summary>
    private async Task<QrCodeFalsifieException> RejeterAsync(int employeId, string reference, string raison)
    {
        await audit.EnregistrerAsync(employeId, ActionAudit, $"FALSIFIÉ — {reference} : {raison}");
        return new QrCodeFalsifieException(raison);
    }

    private static string Abreger(string? texte)
    {
        string propre = (texte ?? "").Trim();
        return propre.Length == 0 ? "(vide)" : propre.Length <= 60 ? propre : propre[..60] + "…";
    }
}
