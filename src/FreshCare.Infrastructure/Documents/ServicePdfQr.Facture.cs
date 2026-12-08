// [T4.4] Junior — Module 4 : mise en page de la FACTURE (A4)
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Clients;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FreshCare.Infrastructure.Documents;

public sealed partial class ServicePdfQr
{
    private void ComposerFacture(IDocumentContainer document, Commande commande, Client client,
        IReadOnlyList<Paiement> paiements, string texteQr)
    {
        decimal dejaPaye = paiements.Sum(p => p.Montant);
        decimal reste = Math.Max(0m, commande.MontantTotal - dejaPaye);

        document.Page(page =>
        {
            ConfigurerPage(page, PageSizes.A4, 1.3f);
            page.Header().Element(c => EnTete(c, "FACTURE", commande.Numero,
                $"Émise le {DateTime.Now.ToString("dd/MM/yyyy", Francais)}"));

            page.Content().PaddingTop(14).Column(colonne =>
            {
                colonne.Spacing(14);

                colonne.Item().Row(ligne =>
                {
                    ligne.Spacing(12);
                    ligne.RelativeItem().Element(c => Carte(c, "FACTURÉ À", corps => BlocClient(corps, client)));
                    ligne.RelativeItem().Element(c => Carte(c, "COMMANDE", corps => BlocCommande(corps, commande)));
                });

                colonne.Item().Element(c => TableauArticles(c, commande.Articles));

                colonne.Item().ShowEntire().Row(ligne =>
                {
                    ligne.Spacing(16);
                    ligne.RelativeItem().Column(gauche =>
                    {
                        gauche.Spacing(12);
                        gauche.Item().Element(c => TableauPaiements(c, paiements, enAvant: null));
                        gauche.Item().Element(c => BlocQr(c, texteQr, 78,
                            "Scannez ce QR code en boutique : le vérificateur Fresh & Care confirme que la facture est authentique et affiche son statut réel."));
                    });
                    // AlignTop : l'encadré des totaux garde sa hauteur naturelle (sinon il s'étire comme la colonne de gauche).
                    ligne.ConstantItem(220).AlignTop().Element(c => BlocTotaux(c, commande, dejaPaye, reste));
                });
            });

            page.Footer().Element(PiedDePage);
        });
    }

    private static void BlocClient(IContainer conteneur, Client client) => conteneur.Column(colonne =>
    {
        colonne.Item().Text(client.ObtenirNomComplet()).FontSize(11.5f).Bold().FontColor(Marine);

        // Polymorphisme : un client professionnel a un NIU à faire figurer sur la facture.
        if (client is ClientProfessionnel { NumeroContribuable: { Length: > 0 } niu })
        {
            colonne.Item().Text($"NIU : {niu}").FontSize(8.5f).FontColor(Gris);
        }

        if (!string.IsNullOrWhiteSpace(client.Telephone))
        {
            colonne.Item().PaddingTop(3).Text($"Tél. : {client.Telephone}");
        }

        if (!string.IsNullOrWhiteSpace(client.Email))
        {
            colonne.Item().Text(client.Email);
        }

        if (client.Adresse is { } adresse)
        {
            colonne.Item().Text(FormaterAdresse(adresse)).FontColor(Gris);
        }
    });

    private static void BlocCommande(IContainer conteneur, Commande commande) => conteneur.Column(colonne =>
    {
        colonne.Item().Row(ligne =>
        {
            ligne.RelativeItem().Text(commande.Numero).FontSize(11.5f).Bold().FontColor(Marine);
            if (commande.EstExpress)
            {
                ligne.AutoItem().Background(Or).CornerRadius(3).PaddingHorizontal(6).PaddingVertical(1)
                    .Text("EXPRESS 24 H").FontSize(7).Bold().FontColor(Marine);
            }
        });

        LigneInfo(colonne, "Déposée le", commande.DateDepot.ToString("dd/MM/yyyy à HH:mm", Francais));
        LigneInfo(colonne, "Retrait prévu", DateLongue(commande.DateRetraitPrevue), grasValeur: true);
        LigneInfo(colonne, "Restitution", commande.ModeRestitution == ModeRestitution.Livraison ? "Livraison" : "Au comptoir");
        LigneInfo(colonne, "Statut", commande.Statut.Libelle);
    });

    private static void TableauArticles(IContainer conteneur, IEnumerable<ArticlePressing> lesArticles)
    {
        List<ArticlePressing> articles = lesArticles.ToList();

        conteneur.Table(table =>
        {
            table.ColumnsDefinition(colonnes =>
            {
                colonnes.ConstantColumn(24);
                colonnes.RelativeColumn(2.6f);
                colonnes.RelativeColumn(1.4f);
                colonnes.RelativeColumn(2.6f);
                colonnes.ConstantColumn(82);
            });

            table.Header(entete =>
            {
                entete.Cell().Element(CelluleEntete).Text("#");
                entete.Cell().Element(CelluleEntete).Text("Article");
                entete.Cell().Element(CelluleEntete).Text("Traitement");
                entete.Cell().Element(CelluleEntete).Text("Observations / réserves");
                entete.Cell().Element(CelluleEntete).AlignRight().Text("Montant");
            });

            if (articles.Count == 0)
            {
                table.Cell().ColumnSpan(5).Element(c => CelluleCorps(c, Blanc)).Text("Aucun article.").Italic().FontColor(Gris);
                return;
            }

            for (int i = 0; i < articles.Count; i++)
            {
                ArticlePressing article = articles[i];
                string fond = i % 2 == 0 ? Blanc : Fond;
                bool aDesReserves = !string.IsNullOrWhiteSpace(article.Observations);

                table.Cell().Element(c => CelluleCorps(c, fond)).Text($"{i + 1}").FontColor(Gris);
                table.Cell().Element(c => CelluleCorps(c, fond)).Column(cellule =>
                {
                    cellule.Item().Text(article.Designation).SemiBold();
                    string detail = string.Join(" · ", new[] { article.Code, article.Couleur }
                        .Where(s => !string.IsNullOrWhiteSpace(s)));
                    if (detail.Length > 0)
                    {
                        cellule.Item().Text(detail).FontSize(7.5f).FontColor(Gris);
                    }
                });
                table.Cell().Element(c => CelluleCorps(c, fond)).Text(article.Traitement.Libelle);
                table.Cell().Element(c => CelluleCorps(c, fond))
                    .Text(aDesReserves ? article.Observations! : "—")
                    .FontColor(aDesReserves ? "#8A5A00" : Gris);
                table.Cell().Element(c => CelluleCorps(c, fond)).AlignRight().Text(article.CalculerMontant().EnFcfa).SemiBold();
            }
        });
    }

    private static void BlocTotaux(IContainer conteneur, Commande commande, decimal dejaPaye, decimal reste)
    {
        conteneur.Border(0.75f).BorderColor(Bordure).CornerRadius(6).Column(colonne =>
        {
            colonne.Item().Padding(10).Column(lignes =>
            {
                LigneInfo(lignes, "Sous-total", commande.SousTotal.EnFcfa);
                if (commande.MajorationExpress > 0)
                {
                    LigneInfo(lignes, "Majoration Express (+30 %)", commande.MajorationExpress.EnFcfa);
                }

                if (commande.MontantRemise > 0)
                {
                    LigneInfo(lignes, "Remise", "- " + commande.MontantRemise.EnFcfa);
                }

                if (commande.FraisLivraison > 0)
                {
                    LigneInfo(lignes, "Frais de livraison", commande.FraisLivraison.EnFcfa);
                }
            });

            colonne.Item().Background(Marine).PaddingVertical(8).PaddingHorizontal(10).Row(ligne =>
            {
                ligne.RelativeItem().Text("TOTAL").FontSize(10).Bold().FontColor(Blanc).LetterSpacing(0.08f);
                ligne.AutoItem().Text(commande.MontantTotal.EnFcfa).FontSize(12).Bold().FontColor(Or);
            });

            colonne.Item().Padding(10).Column(lignes =>
            {
                LigneInfo(lignes, "Déjà payé", dejaPaye.EnFcfa);
            });

            if (reste > 0)
            {
                colonne.Item().Background("#FBF3E1").PaddingVertical(8).PaddingHorizontal(10).Row(ligne =>
                {
                    ligne.RelativeItem().Text("RESTE À PAYER").FontSize(9.5f).Bold().FontColor(Marine);
                    ligne.AutoItem().Text(reste.EnFcfa).FontSize(12).Bold().FontColor("#8A5A00");
                });
            }
            else
            {
                colonne.Item().Background("#E7F5EC").PaddingVertical(8).PaddingHorizontal(10).AlignCenter()
                    .Text("COMMANDE SOLDÉE").FontSize(9.5f).Bold().FontColor(Vert).LetterSpacing(0.08f);
            }
        });
    }
}
