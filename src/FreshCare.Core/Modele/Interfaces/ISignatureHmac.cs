// [T4.3] Junior — Module 4
// Interface ajoutée par Junior : le Core (CaisseService, VerificationQrService) a besoin de signer
// sans dépendre de l'Infrastructure. L'implémentation est HmacQrHelper (Infrastructure/Documents).
namespace FreshCare.Core.Modele.Interfaces;

/// <summary>Signature HMAC-SHA256 des contenus de QR code (clé secrète dans appsettings.local.json).</summary>
public interface ISignatureHmac
{
    /// <summary>Calcule la signature (Base64Url, 43 caractères) d'un texte.</summary>
    string GenererSignatureHmac(string payload);

    /// <summary>Recalcule la signature et la compare en temps constant. Ne lève jamais d'exception.</summary>
    bool VerifierSignatureHmac(string payload, string signature);
}
