// ⚠ Fichier de la liste de Josiane (T0.3) — CONTENU PROPOSÉ PAR JUNIOR (module 4).
// Si Josiane a déjà créé cette interface avec d'autres paramètres, garder la sienne et
// adapter les 3 signatures de ServicePdfQr.cs. Sinon, lui transmettre cette version.
using FreshCare.Core.Modele.Clients;

namespace FreshCare.Core.Modele.Interfaces;

/// <summary>Génération des documents PDF Fresh &amp; Care (QuestPDF + QR code signé HMAC).</summary>
public interface IServicePdfQr
{
    /// <summary>Facture complète de la commande (articles, réserves, remises, acomptes, solde, QR).</summary>
    Task<byte[]> GenererFacturePdfAsync(Commande commande, Client client, IReadOnlyList<Paiement> paiements);

    /// <summary>Reçu d'un paiement avec QR code signé (anti-falsification).</summary>
    Task<byte[]> GenererRecuPaiementPdfAsync(Commande commande, Client client, Paiement paiement,
        IReadOnlyList<Paiement> tousLesPaiements);

    /// <summary>Rapport Z (clôture de caisse) d'une journée.</summary>
    Task<byte[]> GenererRapportZPdfAsync(RapportCaisseZ rapport);
}
