// [T4.4] Junior — Module 4 : Générateur Factures, Reçus & Rapport Z (QuestPDF)
// Ce fichier contient l'API publique et les éléments communs (en-tête, pied de page, cartes, QR).
// Chaque document est dans son propre fichier « partial » : .Facture.cs, .Recu.cs, .RapportZ.cs.
using System.Globalization;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FreshCare.Infrastructure.Documents;

/// <summary>Génère les PDF aux couleurs Fresh &amp; Care (bleu marine #09283C, or #D6AA50).</summary>
public sealed partial class ServicePdfQr : IServicePdfQr
{
    // ── Charte graphique Fresh & Care ──
    private const string Marine = "#09283C";
    private const string Marine2 = "#10344B";
    private const string Or = "#D6AA50";
    private const string BleuClair = "#2F78A8";
    private const string BleuPale = "#EAF4FB";
    private const string Fond = "#F4F7FA";
    private const string Texte = "#1E2A35";
    private const string Gris = "#6B7A89";
    private const string GrisClair = "#C9D6E2";
    private const string Bordure = "#DDE5EC";
    private const string Vert = "#2E9E5B";
    private const string Blanc = "#FFFFFF";

    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    private readonly ISignatureHmac _signature;
    private readonly IdentitePressing _identite;

    static ServicePdfQr()
    {
        // Licence Community : gratuite pour un projet étudiant (et les entreprises < 1 M$ de CA).
        QuestPDF.Settings.License = LicenseType.Community;
        // Zéro crash : un caractère exotique dans un nom de client ne bloque pas l'impression.
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
    }

    public ServicePdfQr(ISignatureHmac signature, IdentitePressing? identite = null)
    {
        _signature = signature;
        _identite = identite ?? IdentitePressing.ParDefaut;
    }

    // ─────────────────────────── API publique (IServicePdfQr) ───────────────────────────

    public Task<byte[]> GenererFacturePdfAsync(Commande commande, Client client, IReadOnlyList<Paiement> paiements)
    {
        // Facture : on scelle le numéro et le montant total dans un QR signé à la volée.
        var contenuQr = ContenuQr.PourFacture(commande);
        string texteQr = contenuQr.AvecSignature(_signature.GenererSignatureHmac(contenuQr.Payload));

        return GenererAsync($"Facture {commande.Numero}",
            document => ComposerFacture(document, commande, client, paiements, texteQr));
    }

    public Task<byte[]> GenererRecuPaiementPdfAsync(Commande commande, Client client, Paiement paiement,
        IReadOnlyList<Paiement> tousLesPaiements)
    {
        // Reçu : on réutilise la signature calculée au moment de l'encaissement (enregistrée en base),
        // ce qui permet au vérificateur de retrouver le paiement dans MySQL.
        string texteQr = ContenuQr.PourRecu(paiement, commande.Numero).AvecSignature(paiement.SignatureQrHmac);

        return GenererAsync($"Reçu {commande.Numero}",
            document => ComposerRecu(document, commande, client, paiement, tousLesPaiements, texteQr));
    }

    public Task<byte[]> GenererRapportZPdfAsync(RapportCaisseZ rapport) =>
        GenererAsync($"Rapport Z du {rapport.Jour:dd/MM/yyyy}", document => ComposerRapportZ(document, rapport));

    /// <summary>QuestPDF calcule la mise en page de façon synchrone : Task.Run évite de figer l'écran WPF.</summary>
    private Task<byte[]> GenererAsync(string titre, Action<IDocumentContainer> composer) =>
        Task.Run(() => Document
            .Create(composer)
            .WithMetadata(new DocumentMetadata { Title = titre, Author = _identite.Nom, Creator = "Fresh & Care" })
            .GeneratePdf());

    // ─────────────────────────── Éléments communs ───────────────────────────

    private static void ConfigurerPage(PageDescriptor page, PageSize format, float margeCm)
    {
        page.Size(format);
        page.Margin(margeCm, Unit.Centimetre);
        page.PageColor(Blanc);
        page.DefaultTextStyle(style => style.FontSize(9.5f).FontColor(Texte));
    }

    /// <summary>Bandeau bleu marine : marque à gauche, titre et référence du document à droite.</summary>
    /// <param name="compact">Version réduite pour le reçu au format A5.</param>
    private void EnTete(IContainer conteneur, string titreDocument, string reference, string? precision = null,
        bool compact = false)
    {
        float tailleMarque = compact ? 15 : 19;

        conteneur.Background(Marine).CornerRadius(8).Padding(compact ? 11 : 16).Row(ligne =>
        {
            ligne.RelativeItem().Column(marque =>
            {
                if (_identite.LogoPng is { Length: > 0 } logo)
                {
                    marque.Item().Height(compact ? 26 : 34).AlignLeft().Image(logo).FitArea();
                }
                else
                {
                    marque.Item().Text(texte =>
                    {
                        texte.Span("FRESH ").FontSize(tailleMarque).Bold().FontColor(Blanc).LetterSpacing(0.06f);
                        texte.Span("&").FontSize(tailleMarque).Bold().FontColor(Or);
                        texte.Span(" CARE").FontSize(tailleMarque).Bold().FontColor(Blanc).LetterSpacing(0.06f);
                    });
                }

                marque.Item().PaddingTop(2).Text(_identite.Slogan).FontSize(compact ? 7.5f : 8.5f).Italic().FontColor(Or);
                if (!compact && _identite.Coordonnees.Length > 0)
                {
                    marque.Item().PaddingTop(5).Text(_identite.Coordonnees).FontSize(7.5f).FontColor(GrisClair);
                }
            });

            ligne.AutoItem().AlignMiddle().Column(document =>
            {
                document.Item().AlignRight().Text(titreDocument).FontSize(compact ? 13 : 15).Bold().FontColor(Blanc).LetterSpacing(0.04f);
                document.Item().AlignRight().Text(reference).FontSize(compact ? 10 : 11).SemiBold().FontColor(Or);
                if (precision is not null)
                {
                    document.Item().AlignRight().Text(precision).FontSize(compact ? 7 : 8).FontColor(GrisClair);
                }
            });
        });
    }

    private void PiedDePage(IContainer conteneur)
    {
        conteneur.BorderTop(0.6f).BorderColor(Bordure).PaddingTop(5).Row(ligne =>
        {
            ligne.RelativeItem().Text($"{_identite.Nom} — {_identite.Slogan}").FontSize(7).FontColor(Gris);
            ligne.AutoItem().Text(texte =>
            {
                texte.DefaultTextStyle(style => style.FontSize(7).FontColor(Gris));
                texte.Span("Page ");
                texte.CurrentPageNumber();
                texte.Span(" / ");
                texte.TotalPages();
            });
        });
    }

    /// <summary>Encadré blanc à coins arrondis avec un petit titre bleu en capitales.</summary>
    private static void Carte(IContainer conteneur, string titre, Action<IContainer> contenu)
    {
        conteneur.Border(0.75f).BorderColor(Bordure).CornerRadius(6).Padding(10).Column(colonne =>
        {
            colonne.Item().PaddingBottom(5).Text(titre).FontSize(7).Bold().FontColor(BleuClair).LetterSpacing(0.1f);
            colonne.Item().Element(contenu);
        });
    }

    /// <summary>Ligne « libellé ............ valeur ».</summary>
    private static void LigneInfo(ColumnDescriptor colonne, string libelle, string valeur, bool grasValeur = false)
    {
        colonne.Item().PaddingVertical(1.5f).Row(ligne =>
        {
            ligne.RelativeItem().Text(libelle).FontColor(Gris);
            var texte = ligne.AutoItem().Text(valeur);
            if (grasValeur)
            {
                texte.SemiBold();
            }
        });
    }

    /// <summary>Image du QR code signé, carrée.</summary>
    private static void ImageQr(IContainer conteneur, string texteQr, float taille)
    {
        byte[] png = HmacQrHelper.GenererQrCodePng(texteQr, 8);
        conteneur.Width(taille).Height(taille).Image(png).FitArea();
    }

    /// <summary>QR code signé à gauche, explication de la vérification à droite.</summary>
    private static void BlocQr(IContainer conteneur, string texteQr, float taille, string explication)
    {
        conteneur.Border(0.75f).BorderColor(Bordure).CornerRadius(6).Padding(8).Row(ligne =>
        {
            ligne.Spacing(10);
            ligne.AutoItem().Element(c => ImageQr(c, texteQr, taille));
            ligne.RelativeItem().AlignMiddle().Column(texte =>
            {
                texte.Item().Text("VÉRIFICATION D'AUTHENTICITÉ").FontSize(7).Bold().FontColor(BleuClair).LetterSpacing(0.1f);
                texte.Item().PaddingTop(3).Text(explication).FontSize(8).FontColor(Texte);
                texte.Item().PaddingTop(4).Text("Signature numérique HMAC-SHA256 : toute modification du document est détectée.")
                    .FontSize(7).Italic().FontColor(Gris);
            });
        });
    }

    /// <summary>Tableau des paiements (acomptes + solde). Le paiement mis en avant est surligné en or.</summary>
    private static void TableauPaiements(IContainer conteneur, IReadOnlyList<Paiement> paiements, Paiement? enAvant)
    {
        conteneur.Column(colonne =>
        {
            colonne.Item().PaddingBottom(4).Text("PAIEMENTS REÇUS").FontSize(7).Bold().FontColor(BleuClair).LetterSpacing(0.1f);

            if (paiements.Count == 0)
            {
                colonne.Item().Text("Aucun paiement enregistré pour le moment.").FontColor(Gris).Italic();
                return;
            }

            colonne.Item().Table(table =>
            {
                table.ColumnsDefinition(colonnes =>
                {
                    colonnes.RelativeColumn(1.4f);
                    colonnes.RelativeColumn(1.2f);
                    colonnes.RelativeColumn(1.1f);
                });

                table.Header(entete =>
                {
                    entete.Cell().Element(CelluleEntete).Text("Date");
                    entete.Cell().Element(CelluleEntete).Text("Mode");
                    entete.Cell().Element(CelluleEntete).AlignRight().Text("Montant");
                });

                foreach (Paiement paiement in paiements.OrderBy(p => p.DatePaiement))
                {
                    string fond = paiement == enAvant ? "#FBF3E1" : Blanc;
                    table.Cell().Element(c => CelluleCorps(c, fond)).Text(paiement.DatePaiement.ToString("dd/MM/yyyy HH:mm", Francais));
                    table.Cell().Element(c => CelluleCorps(c, fond)).Text(paiement.Mode.Libelle);
                    table.Cell().Element(c => CelluleCorps(c, fond)).AlignRight().Text(paiement.Montant.EnFcfa).SemiBold();
                }
            });
        });
    }

    private static IContainer CelluleEntete(IContainer cellule) =>
        cellule.Background(Marine2).PaddingVertical(5).PaddingHorizontal(6).DefaultTextStyle(style => style.FontSize(7.5f).Bold().FontColor(Blanc));

    private static IContainer CelluleCorps(IContainer cellule, string fond) =>
        cellule.Background(fond).BorderBottom(0.5f).BorderColor(Bordure).PaddingVertical(4).PaddingHorizontal(6);

    private static string FormaterAdresse(Adresse adresse) =>
        string.Join(", ", new[] { adresse.Rue, adresse.Quartier, adresse.Ville, adresse.Repere }
            .Where(partie => !string.IsNullOrWhiteSpace(partie)));

    private static string DateLongue(DateTime date) => date.ToString("dddd d MMMM yyyy", Francais);

    /// <summary>« Mardi 8 décembre 2026 » (majuscule pour un titre).</summary>
    private static string DateTitre(DateTime date)
    {
        string texte = DateLongue(date);
        return char.ToUpper(texte[0], Francais) + texte[1..];
    }
}
