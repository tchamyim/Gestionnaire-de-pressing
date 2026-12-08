// [T4.4] Junior — Module 4 : mise en page du REÇU DE PAIEMENT (A5) avec QR code signé
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Clients;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FreshCare.Infrastructure.Documents;

public sealed partial class ServicePdfQr
{
    private void ComposerRecu(IDocumentContainer document, Commande commande, Client client, Paiement paiement,
        IReadOnlyList<Paiement> tousLesPaiements, string texteQr)
    {
        // Le paiement imprimé fait forcément partie de l'historique (même si l'appelant l'a oublié).
        List<Paiement> historique = tousLesPaiements.Contains(paiement)
            ? tousLesPaiements.ToList()
            : [.. tousLesPaiements, paiement];

        decimal totalPaye = historique.Sum(p => p.Montant);
        decimal reste = Math.Max(0m, commande.MontantTotal - totalPaye);

        document.Page(page =>
        {
            ConfigurerPage(page, PageSizes.A5, 0.9f);
            page.Header().Element(c => EnTete(c, "REÇU DE PAIEMENT", commande.Numero,
                paiement.Id > 0 ? $"Reçu n° REC-{paiement.Id:D6}" : null, compact: true));

            page.Content().PaddingTop(9).Column(colonne =>
            {
                colonne.Spacing(9);

                // 1) Montant encaissé + QR code signé, en haut : c'est l'essentiel du reçu.
                colonne.Item().Background(BleuPale).CornerRadius(6).Padding(10).Row(ligne =>
                {
                    ligne.Spacing(10);
                    ligne.RelativeItem().AlignMiddle().Column(montant =>
                    {
                        montant.Item().Text("MONTANT ENCAISSÉ").FontSize(7).Bold().FontColor(BleuClair).LetterSpacing(0.1f);
                        montant.Item().Text(paiement.Montant.EnFcfa).FontSize(21).Bold().FontColor(Marine);
                        montant.Item().Text(DateTitre(paiement.DatePaiement) + paiement.DatePaiement.ToString(" 'à' HH:mm", Francais))
                            .FontSize(8).FontColor(Gris);
                        montant.Item().PaddingTop(6).AlignLeft()
                            .Background(paiement.EstEnEspeces ? Marine : BleuClair).CornerRadius(4)
                            .PaddingHorizontal(8).PaddingVertical(3)
                            .Text(paiement.Mode.Libelle.ToUpperInvariant()).FontSize(7.5f).Bold().FontColor(Blanc);
                        montant.Item().PaddingTop(6).Text("Scannez le QR code en boutique pour vérifier ce reçu (signature HMAC-SHA256).")
                            .FontSize(6.5f).Italic().FontColor(Gris);
                    });
                    ligne.AutoItem().Background(Blanc).CornerRadius(4).Padding(4).Element(c => ImageQr(c, texteQr, 88));
                });

                // 2) Client et commande sur deux colonnes.
                colonne.Item().Border(0.75f).BorderColor(Bordure).CornerRadius(6).Padding(9).Row(ligne =>
                {
                    ligne.Spacing(14);
                    ligne.RelativeItem().Column(gauche =>
                    {
                        gauche.Item().Text("CLIENT").FontSize(7).Bold().FontColor(BleuClair).LetterSpacing(0.1f);
                        gauche.Item().PaddingTop(2).Text(client.ObtenirNomComplet()).SemiBold().FontColor(Marine);
                        if (!string.IsNullOrWhiteSpace(client.Telephone))
                        {
                            gauche.Item().Text(client.Telephone).FontSize(8.5f);
                        }

                        gauche.Item().Text($"Agent caisse n° {paiement.EmployeId}").FontSize(8).FontColor(Gris);
                    });
                    ligne.RelativeItem().Column(droite =>
                    {
                        droite.Item().Text("COMMANDE").FontSize(7).Bold().FontColor(BleuClair).LetterSpacing(0.1f);
                        LigneInfo(droite, "Déposée", commande.DateDepot.ToString("dd/MM/yyyy", Francais));
                        LigneInfo(droite, "Retrait prévu", commande.DateRetraitPrevue.ToString("ddd dd/MM", Francais), grasValeur: true);
                        LigneInfo(droite, "Statut", commande.Statut.Libelle);
                    });
                });

                // 3) Articles et réserves, puis historique des paiements (acomptes).
                colonne.Item().Element(c => DetailArticlesCompact(c, commande.Articles));
                colonne.Item().Element(c => TableauPaiements(c, historique, enAvant: paiement));

                // 4) Soldes.
                colonne.Item().ShowEntire().Row(ligne =>
                {
                    ligne.Spacing(8);
                    ligne.RelativeItem().Element(c => Solde(c, "TOTAL COMMANDE", commande.MontantTotal.EnFcfa, Fond, Marine));
                    ligne.RelativeItem().Element(c => Solde(c, "TOTAL PAYÉ", totalPaye.EnFcfa, Fond, Marine));
                    if (reste > 0)
                    {
                        ligne.RelativeItem().Element(c => Solde(c, "RESTE À PAYER", reste.EnFcfa, "#FBF3E1", "#8A5A00"));
                    }
                    else
                    {
                        ligne.RelativeItem().Element(c => Solde(c, "COMMANDE", "SOLDÉE", "#E7F5EC", Vert));
                    }
                });
            });

            page.Footer().Element(PiedDePage);
        });
    }

    private static void Solde(IContainer conteneur, string titre, string valeur, string fond, string couleur)
    {
        conteneur.Background(fond).CornerRadius(5).PaddingVertical(6).PaddingHorizontal(8).Column(colonne =>
        {
            colonne.Item().Text(titre).FontSize(6.5f).Bold().FontColor(Gris).LetterSpacing(0.08f);
            colonne.Item().Text(valeur).FontSize(10.5f).Bold().FontColor(couleur);
        });
    }

    /// <summary>Liste courte des articles avec leurs réserves (place limitée sur un A5).</summary>
    private static void DetailArticlesCompact(IContainer conteneur, IEnumerable<ArticlePressing> articles)
    {
        conteneur.Column(colonne =>
        {
            colonne.Item().PaddingBottom(2).Text("DÉTAIL DE LA COMMANDE").FontSize(7).Bold().FontColor(BleuClair).LetterSpacing(0.1f);

            foreach (ArticlePressing article in articles)
            {
                colonne.Item().BorderBottom(0.5f).BorderColor(Bordure).PaddingVertical(2.5f).Row(ligne =>
                {
                    ligne.RelativeItem().Column(texte =>
                    {
                        texte.Item().Text(t =>
                        {
                            t.Span(article.Designation).SemiBold();
                            t.Span($"  ·  {article.Traitement.Libelle}").FontSize(8).FontColor(Gris);
                        });
                        if (!string.IsNullOrWhiteSpace(article.Observations))
                        {
                            texte.Item().Text($"Réserve : {article.Observations}").FontSize(7.5f).FontColor("#8A5A00");
                        }
                    });
                    ligne.AutoItem().AlignMiddle().Text(article.CalculerMontant().EnFcfa);
                });
            }
        });
    }
}
