// [T4.5] Junior — Module 4 : textes des e-mails envoyés aux clients
// Texte brut uniquement (règle n°1 du professeur : zéro HTML dans le projet).
using System.Globalization;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;

namespace FreshCare.Infrastructure.Email;

internal static class MessagesEmail
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public static string SujetFacture(Commande commande) => $"Fresh & Care — Votre facture {commande.Numero}";

    public static string SujetCommandePrete(Commande commande) => $"Fresh & Care — Votre commande {commande.Numero} est prête";

    public static string CorpsFacture(Client client, Commande commande) => $"""
        Bonjour {client.ObtenirNomComplet()},

        Merci d'avoir confié votre linge à Fresh & Care.
        Vous trouverez ci-joint la facture de votre commande {commande.Numero}.

          • Déposée le    : {commande.DateDepot.ToString("dddd d MMMM yyyy 'à' HH:mm", Francais)}
          • Retrait prévu : {commande.DateRetraitPrevue.ToString("dddd d MMMM yyyy", Francais)}
          • Articles      : {commande.Articles.Count}
          • Montant total : {commande.MontantTotal.EnFcfa}

        Le QR code imprimé sur la facture permet de vérifier son authenticité en boutique.

        À très bientôt,
        L'équipe Fresh & Care
        « Le soin du linge, en toute simplicité. »
        """;

    public static string CorpsCommandePrete(Client client, Commande commande)
    {
        string retrait = commande.ModeRestitution == ModeRestitution.Livraison
            ? "Notre livreur vous contactera très bientôt pour convenir de l'heure de livraison."
            : "Vous pouvez la retirer au comptoir aux heures d'ouverture, en présentant votre ticket de dépôt.";

        string cintre = string.IsNullOrWhiteSpace(commande.EmplacementCintre)
            ? ""
            : $"\n  • Emplacement   : cintre {commande.EmplacementCintre}";

        return $"""
            Bonjour {client.ObtenirNomComplet()},

            Bonne nouvelle : votre commande est prête !

              • N° de ticket  : {commande.Numero}{cintre}
              • Articles      : {commande.Articles.Count}

            {retrait}

            Merci de votre confiance,
            L'équipe Fresh & Care
            « Le soin du linge, en toute simplicité. »
            """;
    }
}
