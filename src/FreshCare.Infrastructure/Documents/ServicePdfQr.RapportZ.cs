// [T4.4] Junior — Module 4 : mise en page du RAPPORT Z (clôture de caisse, A4)
using FreshCare.Core.Modele;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FreshCare.Infrastructure.Documents;

public sealed partial class ServicePdfQr
{
    private void ComposerRapportZ(IDocumentContainer document, RapportCaisseZ rapport)
    {
        DateTime jour = rapport.Jour.ToDateTime(TimeOnly.MinValue);

        document.Page(page =>
        {
            ConfigurerPage(page, PageSizes.A4, 1.3f);
            page.Header().Element(c => EnTete(c, "RAPPORT Z", jour.ToString("dd/MM/yyyy", Francais),
                $"Clôture de caisse · généré le {rapport.DateGeneration.ToString("dd/MM/yyyy à HH:mm", Francais)}"));

            page.Content().PaddingTop(14).Column(colonne =>
            {
                colonne.Spacing(14);

                colonne.Item().Text(DateTitre(jour)).FontSize(12).SemiBold().FontColor(Marine);

                // 4 indicateurs clés
                colonne.Item().Row(ligne =>
                {
                    ligne.Spacing(10);
                    ligne.RelativeItem().Element(c => Indicateur(c, "TOTAL ENCAISSÉ", rapport.TotalEncaisse.EnFcfa, Marine, Or));
                    ligne.RelativeItem().Element(c => Indicateur(c, "ESPÈCES", rapport.TotalEspeces.EnFcfa, BleuPale, Marine));
                    ligne.RelativeItem().Element(c => Indicateur(c, "ÉLECTRONIQUE", rapport.TotalElectronique.EnFcfa, BleuPale, Marine));
                    ligne.RelativeItem().Element(c => Indicateur(c, "PAIEMENTS", rapport.NombrePaiements.ToString(), BleuPale, Marine));
                });

                colonne.Item().Row(ligne =>
                {
                    ligne.Spacing(14);
                    ligne.RelativeItem(1.25f).Element(c => TableauParMode(c, rapport));
                    ligne.RelativeItem().Element(c => Carte(c, "TIROIR-CAISSE (ESPÈCES)", corps => corps.Column(tiroir =>
                    {
                        LigneInfo(tiroir, "Solde d'ouverture", rapport.SoldeOuvertureEspeces.EnFcfa);
                        LigneInfo(tiroir, "+ Paiements en espèces", rapport.TotalEspeces.EnFcfa);
                        LigneInfo(tiroir, "+ Entrées manuelles", rapport.TotalEntrees.EnFcfa);
                        LigneInfo(tiroir, "- Sorties manuelles", rapport.TotalSorties.EnFcfa);
                        tiroir.Item().PaddingTop(5).Background(Marine).CornerRadius(4).Padding(7).Row(solde =>
                        {
                            solde.RelativeItem().Text("SOLDE THÉORIQUE").FontSize(8.5f).Bold().FontColor(Blanc);
                            solde.AutoItem().Text(rapport.SoldeClotureEspeces.EnFcfa).Bold().FontColor(Or);
                        });
                        tiroir.Item().PaddingTop(4).Text("Mobile Money, carte et virement ne passent pas par le tiroir.")
                            .FontSize(7).Italic().FontColor(Gris);
                    })));
                });

                colonne.Item().Element(c => TableauMouvements(c, rapport.Mouvements));

                // Zone de contrôle manuscrite (comptage réel du tiroir).
                colonne.Item().ShowEntire().Border(0.75f).BorderColor(Bordure).CornerRadius(6).Padding(12).Column(controle =>
                {
                    controle.Item().PaddingBottom(8).Text("CONTRÔLE DE CAISSE").FontSize(7).Bold().FontColor(BleuClair).LetterSpacing(0.1f);
                    controle.Item().Row(ligne =>
                    {
                        ligne.Spacing(20);
                        ligne.RelativeItem().Text("Montant compté : ......................... FCFA");
                        ligne.RelativeItem().Text("Écart : ......................... FCFA");
                    });
                    controle.Item().PaddingTop(16).Row(ligne =>
                    {
                        ligne.Spacing(20);
                        ligne.RelativeItem().Text("Signature caissier :").FontColor(Gris);
                        ligne.RelativeItem().Text("Visa responsable :").FontColor(Gris);
                    });
                    controle.Item().Height(30);
                });
            });

            page.Footer().Element(PiedDePage);
        });
    }

    private static void Indicateur(IContainer conteneur, string titre, string valeur, string fond, string couleurValeur)
    {
        conteneur.Background(fond).CornerRadius(6).Padding(10).Column(colonne =>
        {
            colonne.Item().Text(titre).FontSize(7).Bold().LetterSpacing(0.1f)
                .FontColor(fond == Marine ? GrisClair : BleuClair);
            colonne.Item().PaddingTop(3).Text(valeur).FontSize(13).Bold().FontColor(couleurValeur);
        });
    }

    private static void TableauParMode(IContainer conteneur, RapportCaisseZ rapport)
    {
        conteneur.Column(colonne =>
        {
            colonne.Item().PaddingBottom(4).Text("ENCAISSEMENTS PAR MODE DE PAIEMENT").FontSize(7).Bold().FontColor(BleuClair).LetterSpacing(0.1f);
            colonne.Item().Table(table =>
            {
                table.ColumnsDefinition(colonnes =>
                {
                    colonnes.RelativeColumn(1.6f);
                    colonnes.ConstantColumn(40);
                    colonnes.RelativeColumn(1.3f);
                    colonnes.ConstantColumn(42);
                });

                table.Header(entete =>
                {
                    entete.Cell().Element(CelluleEntete).Text("Mode");
                    entete.Cell().Element(CelluleEntete).AlignRight().Text("Nb");
                    entete.Cell().Element(CelluleEntete).AlignRight().Text("Montant");
                    entete.Cell().Element(CelluleEntete).AlignRight().Text("Part");
                });

                foreach (LigneRapportZ ligne in rapport.DetailParMode)
                {
                    string part = rapport.TotalEncaisse == 0 ? "—" : $"{100m * ligne.Montant / rapport.TotalEncaisse:0} %";
                    table.Cell().Element(c => CelluleCorps(c, Blanc)).Text(ligne.Mode.Libelle);
                    table.Cell().Element(c => CelluleCorps(c, Blanc)).AlignRight().Text(ligne.NombrePaiements.ToString());
                    table.Cell().Element(c => CelluleCorps(c, Blanc)).AlignRight().Text(ligne.Montant.EnFcfa).SemiBold();
                    table.Cell().Element(c => CelluleCorps(c, Blanc)).AlignRight().Text(part).FontColor(Gris);
                }

                table.Cell().Element(c => CelluleCorps(c, Fond)).Text("Total").Bold();
                table.Cell().Element(c => CelluleCorps(c, Fond)).AlignRight().Text(rapport.NombrePaiements.ToString()).Bold();
                table.Cell().Element(c => CelluleCorps(c, Fond)).AlignRight().Text(rapport.TotalEncaisse.EnFcfa).Bold();
                table.Cell().Element(c => CelluleCorps(c, Fond)).AlignRight().Text(rapport.TotalEncaisse == 0 ? "—" : "100 %").Bold();
            });
        });
    }

    private static void TableauMouvements(IContainer conteneur, IReadOnlyList<MouvementCaisse> mouvements)
    {
        conteneur.Column(colonne =>
        {
            colonne.Item().PaddingBottom(4).Text("ENTRÉES ET SORTIES MANUELLES D'ESPÈCES").FontSize(7).Bold().FontColor(BleuClair).LetterSpacing(0.1f);

            if (mouvements.Count == 0)
            {
                colonne.Item().Text("Aucun mouvement manuel ce jour.").Italic().FontColor(Gris);
                return;
            }

            colonne.Item().Table(table =>
            {
                table.ColumnsDefinition(colonnes =>
                {
                    colonnes.ConstantColumn(50);
                    colonnes.ConstantColumn(55);
                    colonnes.RelativeColumn();
                    colonnes.ConstantColumn(45);
                    colonnes.ConstantColumn(90);
                });

                table.Header(entete =>
                {
                    entete.Cell().Element(CelluleEntete).Text("Heure");
                    entete.Cell().Element(CelluleEntete).Text("Type");
                    entete.Cell().Element(CelluleEntete).Text("Motif");
                    entete.Cell().Element(CelluleEntete).Text("Agent");
                    entete.Cell().Element(CelluleEntete).AlignRight().Text("Montant");
                });

                foreach (MouvementCaisse mouvement in mouvements)
                {
                    bool entree = mouvement.Type == TypeMouvementCaisse.Entree;
                    table.Cell().Element(c => CelluleCorps(c, Blanc)).Text(mouvement.DateMouvement.ToString("HH:mm", Francais));
                    table.Cell().Element(c => CelluleCorps(c, Blanc)).Text(mouvement.Type.Libelle).FontColor(entree ? Vert : "#B23B3B");
                    table.Cell().Element(c => CelluleCorps(c, Blanc)).Text(mouvement.Motif);
                    table.Cell().Element(c => CelluleCorps(c, Blanc)).Text($"n° {mouvement.EmployeId}").FontColor(Gris);
                    table.Cell().Element(c => CelluleCorps(c, Blanc)).AlignRight()
                        .Text((entree ? "+ " : "- ") + mouvement.Montant.EnFcfa).SemiBold();
                }
            });
        });
    }
}
