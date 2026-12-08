// [T4.3] Junior — Module 4 (format du QR code, partagé par la caisse, les PDF et le vérificateur)
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace FreshCare.Core.Modele;

/// <summary>Type de document qui porte un QR code.</summary>
public enum TypeDocumentQr { Recu, Facture }

/// <summary>
/// Contenu d'un QR code Fresh &amp; Care. Texte complet imprimé dans le QR :
/// <code>FC1|REC|CMD-2026-0042|15000|Especes|20261208101530|&lt;signature HMAC&gt;</code>
/// Tout ce qui précède le dernier « | » est le <see cref="Payload"/> signé :
/// changer un seul caractère (ex. le montant) rend la signature fausse.
/// </summary>
/// <param name="Detail">Mode de paiement pour un reçu, nombre d'articles pour une facture.</param>
public sealed record ContenuQr(TypeDocumentQr Type, string NumeroCommande, decimal Montant, string Detail, DateTime Date)
{
    /// <summary>Préfixe + version du format : permet de rejeter tout QR étranger à Fresh &amp; Care.</summary>
    public const string Prefixe = "FC1";

    private const char Separateur = '|';
    private const string FormatDate = "yyyyMMddHHmmss";
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    /// <summary>Texte signé par HMAC (format stable : culture invariante, montant sans zéros inutiles).</summary>
    public string Payload => string.Join(Separateur,
        Prefixe,
        Type == TypeDocumentQr.Recu ? "REC" : "FAC",
        NumeroCommande,
        Montant.ToString("0.##", Invariant),
        Detail,
        Date.ToString(FormatDate, Invariant));

    /// <summary>Texte final à mettre dans le QR code.</summary>
    public string AvecSignature(string signature) => Payload + Separateur + signature;

    public static ContenuQr PourRecu(Paiement paiement, string numeroCommande) =>
        new(TypeDocumentQr.Recu, numeroCommande, paiement.Montant, paiement.Mode.ToString(), paiement.DatePaiement);

    public static ContenuQr PourFacture(Commande commande) =>
        new(TypeDocumentQr.Facture, commande.Numero, commande.MontantTotal, $"{commande.Articles.Count}ART", commande.DateDepot);

    /// <summary>
    /// Découpe le texte lu dans un QR code. Renvoie false (sans exception) si le texte
    /// n'a pas le format Fresh &amp; Care. Ne vérifie PAS la signature (voir VerificationQrService).
    /// </summary>
    public static bool TryLire(string? texteQr, [NotNullWhen(true)] out ContenuQr? contenu,
        out string payload, out string signature)
    {
        contenu = null;
        payload = "";
        signature = "";
        if (string.IsNullOrWhiteSpace(texteQr))
        {
            return false;
        }

        string texte = texteQr.Trim();
        int dernierSeparateur = texte.LastIndexOf(Separateur);
        if (dernierSeparateur <= 0 || dernierSeparateur == texte.Length - 1)
        {
            return false;
        }

        payload = texte[..dernierSeparateur];
        signature = texte[(dernierSeparateur + 1)..];

        string[] champs = payload.Split(Separateur);
        if (champs.Length != 6 || champs[0] != Prefixe)
        {
            return false;
        }

        TypeDocumentQr? type = champs[1] switch
        {
            "REC" => TypeDocumentQr.Recu,
            "FAC" => TypeDocumentQr.Facture,
            _ => null
        };

        if (type is null
            || string.IsNullOrWhiteSpace(champs[2])
            || !decimal.TryParse(champs[3], NumberStyles.AllowDecimalPoint, Invariant, out decimal montant)
            || !DateTime.TryParseExact(champs[5], FormatDate, Invariant, DateTimeStyles.None, out DateTime date))
        {
            return false;
        }

        contenu = new ContenuQr(type.Value, champs[2], montant, champs[4], date);
        return true;
    }
}
