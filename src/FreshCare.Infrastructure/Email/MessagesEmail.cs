// [T4.5] Junior + enrichissement professionnel — Texte brut structuré (règle n°1 : zéro HTML)
using System.Globalization;
using System.Text;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;

namespace FreshCare.Infrastructure.Email;

internal static class MessagesEmail
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public static string SujetFacture(Commande commande)
        => $"Fresh & Care — Confirmation de dépôt & Facture sécurisée {commande.Numero}";

    public static string SujetCommandePrete(Commande commande)
        => $"Fresh & Care — Votre commande {commande.Numero} est prête au retrait !";

    public static string CorpsFacture(Client client, Commande commande)
    {
        var sb = new StringBuilder();
        sb.AppendLine("══════════════════════════════════════════════════════════════");
        sb.AppendLine("                    FRESH & CARE — PRESSING                   ");
        sb.AppendLine("          « Le soin du linge, en toute simplicité. »          ");
        sb.AppendLine("                     Yaoundé · Cameroun                       ");
        sb.AppendLine("══════════════════════════════════════════════════════════════");
        sb.AppendLine();
        sb.AppendLine($"Bonjour {client.ObtenirNomComplet()},");
        sb.AppendLine();
        sb.AppendLine("Nous vous remercions pour votre confiance. Votre dépôt a bien été");
        sb.AppendLine("enregistré par notre équipe. Vous trouverez en pièce jointe votre");
        sb.AppendLine("facture / ticket officiel au format PDF muni de son QR Code");
        sb.AppendLine("cryptographique anti-falsification (HMAC-SHA256).");
        sb.AppendLine();
        sb.AppendLine("── RÉCAPITULATIF DE VOTRE COMMANDE ───────────────────────────");
        sb.AppendLine($"  • N° de ticket      : {commande.Numero}");
        sb.AppendLine($"  • Date de dépôt     : {commande.DateDepot.ToString("dddd d MMMM yyyy 'à' HH:mm", Francais)}");
        sb.AppendLine($"  • Retrait prévu     : {commande.DateRetraitPrevue.ToString("dddd d MMMM yyyy 'à' HH:mm", Francais)}");
        sb.AppendLine($"  • Formule           : {(commande.EstExpress ? "EXPRESS (24 h)" : "Standard (48 h)")}");
        sb.AppendLine($"  • Mode restitution  : {(commande.ModeRestitution == ModeRestitution.Livraison ? "Livraison à domicile" : "Retrait au comptoir")}");
        sb.AppendLine();

        if (commande.Articles.Count > 0)
        {
            sb.AppendLine("── ARTICLES DÉPOSÉS ──────────────────────────────────────────");
            foreach (var art in commande.Articles)
            {
                sb.AppendLine($"  • {art.Designation} ({art.Traitement.Libelle})");
                sb.AppendLine($"      Calcul : {art.ObtenirDetailTarification()}  =>  {art.CalculerMontant().EnFcfa}");
                if (!string.IsNullOrWhiteSpace(art.Observations))
                    sb.AppendLine($"      Réserves constatées : {art.Observations}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("── DÉTAIL FINANCIER ──────────────────────────────────────────");
        sb.AppendLine($"  • Montant total     : {commande.MontantTotal.EnFcfa}");
        sb.AppendLine($"  • Déjà réglé        : {commande.MontantPaye.EnFcfa}");
        sb.AppendLine($"  • Reste à payer     : {commande.ResteAPayer.EnFcfa}");
        sb.AppendLine();
        sb.AppendLine("── SÉCURITÉ & AUTHENTICITÉ ───────────────────────────────────");
        sb.AppendLine("Conservez précieusement le PDF joint : présentez son QR Code lors");
        sb.AppendLine("du retrait de vos articles au comptoir ou devant notre livreur.");
        sb.AppendLine();
        sb.AppendLine("Bien cordialement,");
        sb.AppendLine("L'équipe Fresh & Care — Service Client");
        sb.AppendLine("Bastos / Centre-ville, Yaoundé · Lun–Sam : 07h30 – 19h30");
        sb.AppendLine("══════════════════════════════════════════════════════════════");
        return sb.ToString();
    }

    public static string CorpsCommandePrete(Client client, Commande commande)
    {
        string retrait = commande.ModeRestitution == ModeRestitution.Livraison
            ? "Notre livreur vous contactera très prochainement pour convenir du créneau exact de livraison."
            : "Vous pouvez retirer vos vêtements dès maintenant au comptoir en présentant votre ticket PDF / QR Code.";

        string cintre = string.IsNullOrWhiteSpace(commande.EmplacementCintre)
            ? ""
            : $"\n  • Emplacement cintre : {commande.EmplacementCintre}";

        return $"""
            ══════════════════════════════════════════════════════════════
                                FRESH & CARE — PRESSING
                      « Le soin du linge, en toute simplicité. »
            ══════════════════════════════════════════════════════════════

            Bonjour {client.ObtenirNomComplet()},

            Bonne nouvelle ! Votre linge a passé avec succès notre contrôle
            qualité et est désormais prêt :

              • N° de ticket       : {commande.Numero}{cintre}
              • Nombre d'articles  : {commande.Articles.Count}
              • Reste à régler     : {commande.ResteAPayer.EnFcfa}

            {retrait}

            Merci de votre fidélité,
            L'équipe Fresh & Care — Yaoundé
            Lun–Sam : 07h30 – 19h30
            ══════════════════════════════════════════════════════════════
            """;
    }
}
