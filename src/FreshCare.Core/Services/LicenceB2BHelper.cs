using System.Security.Cryptography;
using System.Text;

namespace FreshCare.Core.Services;

public sealed record CertificatLicenceEntreprise(
    string NomEntreprise,
    string Niu,
    int MaxPostes,
    DateTime DateExpiration,
    string CleComplete);

/// <summary>
/// Moteur cryptographique de licences B2B Fresh &amp; Care (HMAC-SHA256) :
/// génère et vérifie des clés signées contenant NomEntreprise, NIU, MaxPostes et DateExpiration.
/// Toute altération d'un seul caractère invalide immédiatement la signature.
/// </summary>
public static class LicenceB2BHelper
{
    private static readonly byte[] CleEditeur = Encoding.UTF8.GetBytes("FRESH-CARE-EDITEUR-KEYCE-2026-LICENCE-MASTER-SECRET-V1");

    public static string CalculerEmpreintePoste()
    {
        var brut = $"{Environment.MachineName}|{Environment.UserDomainName}|{Environment.OSVersion.VersionString}|{Environment.ProcessorCount}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(brut)))[..8];
        return $"POSTE-{Environment.MachineName}-{hash}";
    }

    public static string GenererCertificatSigne(string nomEntreprise, string niu, int maxPostes, DateTime dateExpiration)
    {
        var nomPropre = (nomEntreprise ?? "").Trim().Replace("|", "-");
        if (nomPropre.Length > 16) nomPropre = nomPropre[..16].Trim();
        var niuPropre = (niu ?? "").Trim().Replace("|", "-").ToUpperInvariant();
        if (niuPropre.Length > 12) niuPropre = niuPropre[..12].Trim();
        if (nomPropre.Length < 2)
            throw new ArgumentException("Le nom de l'entreprise est obligatoire (min 2 caractères).");
        if (niuPropre.Length < 3)
            throw new ArgumentException("Le NIU / identifiant entreprise est obligatoire.");
        if (maxPostes < 1 || maxPostes > 100)
            throw new ArgumentOutOfRangeException(nameof(maxPostes), "Le nombre de postes autorisés doit être compris entre 1 et 100.");

        var payload = $"FCARE-ENT|{nomPropre}|{niuPropre}|{maxPostes}|{dateExpiration:yyyyMMdd}";
        var sig = CalculerSignature(payload);
        return $"{payload}|{sig}";
    }

    public static bool EssayerVerifierCertificat(string cle, out CertificatLicenceEntreprise? certificat)
    {
        certificat = null;
        if (string.IsNullOrWhiteSpace(cle)) return false;
        var morceaux = cle.Trim().Split('|');
        if (morceaux.Length != 6 || !morceaux[0].Equals("FCARE-ENT", StringComparison.OrdinalIgnoreCase))
            return false;

        var payload = string.Join('|', morceaux[..5]);
        var sigAttendue = CalculerSignature(payload);
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(sigAttendue),
                Encoding.UTF8.GetBytes(morceaux[5].Trim().ToUpperInvariant())))
            return false;

        if (!int.TryParse(morceaux[3], out var maxPostes) || maxPostes < 1)
            return false;
        if (!DateTime.TryParseExact(morceaux[4], "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var dateExp))
            return false;

        certificat = new CertificatLicenceEntreprise(morceaux[1], morceaux[2], maxPostes, dateExp.Date.AddHours(23).AddMinutes(59), cle.Trim());
        return true;
    }

    private static string CalculerSignature(string payload)
    {
        using var hmac = new HMACSHA256(CleEditeur);
        var bytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes)[..10];
    }
}
