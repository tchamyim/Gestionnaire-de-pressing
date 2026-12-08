// [T4.3] Junior — Module 4 : Service Sécurité HMAC-SHA256 & QR Code
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using FreshCare.Core.Modele.Interfaces;
using QRCoder;

namespace FreshCare.Infrastructure.Documents;

/// <summary>
/// Signe les contenus de QR code avec HMAC-SHA256 et génère les images PNG des QR codes (QRCoder).
/// Principe : seul quelqu'un qui connaît la clé secrète peut produire une signature valide.
/// Si un fraudeur modifie le montant imprimé dans le QR, la signature ne correspond plus.
/// ⚠ La clé doit être IDENTIQUE sur tous les PC du réseau, sinon un reçu imprimé sur le PC 1
/// sera déclaré falsifié sur le PC 2.
/// </summary>
public sealed class HmacQrHelper : ISignatureHmac
{
    public const int LongueurMinimaleCle = 32;

    // Couleurs RGBA du QR code : bleu marine Fresh & Care (#09283C) sur fond blanc.
    private static readonly byte[] BleuMarine = [0x09, 0x28, 0x3C, 0xFF];
    private static readonly byte[] Blanc = [0xFF, 0xFF, 0xFF, 0xFF];

    private readonly byte[] _cle;

    /// <param name="cleSecrete">Au moins 32 caractères aléatoires (voir <see cref="GenererNouvelleCle"/>).</param>
    /// <exception cref="InvalidOperationException">Clé absente ou trop courte.</exception>
    public HmacQrHelper(string cleSecrete)
    {
        if (string.IsNullOrWhiteSpace(cleSecrete) || cleSecrete.Length < LongueurMinimaleCle)
        {
            throw new InvalidOperationException(
                $"Clé HMAC absente ou trop courte : mettez au moins {LongueurMinimaleCle} caractères " +
                $"dans \"Securite\" → \"CleHmacQr\" du fichier {ConfigurationLocale.NomFichier}.");
        }

        _cle = Encoding.UTF8.GetBytes(cleSecrete);
    }

    /// <summary>Crée le helper avec la clé lue dans appsettings.local.json (section « Securite »).</summary>
    public static HmacQrHelper DepuisConfiguration(string? cheminFichier = null) =>
        new(ConfigurationLocale.LireTexte("Securite", "CleHmacQr", cheminFichier) ?? "");

    /// <summary>Signature HMAC-SHA256 encodée en Base64Url (43 caractères, sans « + / = »).</summary>
    public string GenererSignatureHmac(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        byte[] empreinte = HMACSHA256.HashData(_cle, Encoding.UTF8.GetBytes(payload));
        return Base64Url.EncodeToString(empreinte);
    }

    /// <summary>Recalcule la signature du payload et la compare à celle lue dans le QR code.</summary>
    public bool VerifierSignatureHmac(string payload, string signature)
    {
        if (payload is null || string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        byte[] attendue = HMACSHA256.HashData(_cle, Encoding.UTF8.GetBytes(payload));
        byte[] recue;
        try
        {
            recue = Base64Url.DecodeFromChars(signature.Trim());
        }
        catch (FormatException)
        {
            return false; // Signature illisible = falsifiée.
        }

        // Comparaison en temps constant : on ne révèle pas « à partir de quel octet » c'est faux.
        return CryptographicOperations.FixedTimeEquals(attendue, recue);
    }

    /// <summary>Image PNG d'un QR code (correction d'erreurs Q : reste lisible même froissé ou taché).</summary>
    public static byte[] GenererQrCodePng(string contenu, int pixelsParModule = 10)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contenu);

        using var generateur = new QRCodeGenerator();
        using QRCodeData donnees = generateur.CreateQrCode(contenu, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(donnees);
        return png.GetGraphic(pixelsParModule, BleuMarine, Blanc);
    }

    /// <summary>Fabrique une clé aléatoire de 64 caractères à copier dans appsettings.local.json.</summary>
    public static string GenererNouvelleCle() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
}
