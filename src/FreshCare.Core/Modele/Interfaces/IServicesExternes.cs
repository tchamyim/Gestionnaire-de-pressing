namespace FreshCare.Core.Modele.Interfaces;

// === DTOs immuables partagés pour PDF/QR, Vision IA et Vocal Naya ===

public record DescriptionVisuelle(
    string SignatureLocale,
    string? DescriptionIA,
    string MoteurUtilise);

public record ResultatRecherchePhoto(
    int ArticleId,
    string NumeroCommande,
    string NomClient,
    string DesignationArticle,
    StatutCommande StatutActuel,
    string? EmplacementCintre,
    string CheminPhotoDepot,
    double ScoreSimilarite,
    string MoteurUtilise);

public record IntentionVocale(
    string Action,
    string? NomClient,
    string? NumeroCommande,
    double Confiance,
    string TranscriptionBrute,
    string MoteurUtilise);

public record CandidatPhotoArticle(
    int ArticleId,
    string NumeroCommande,
    string NomClient,
    string DesignationArticle,
    StatutCommande StatutActuel,
    string? EmplacementCintre,
    string CheminPhotoDepot,
    string SignatureLocale,
    string? DescriptionIA);

// === Contrats de services externes (implémentés dans FreshCare.Infrastructure) ===

public interface IServicePdfQr
{
    string GenererSignatureHmac(string payload);
    bool VerifierSignatureHmac(string payload, string signatureHex);
    byte[] GenererQrCodePng(string contenu);
}

public interface INotificateurEmail
{
    Task EnvoyerFactureAsync(string emailDestinataire, string numeroCommande, string nomClient, string cheminPdf);
    Task EnvoyerNotificationPreteAsync(string emailDestinataire, string numeroCommande, string nomClient, string? emplacementCintre);
}

public interface IServiceVision
{
    Task<DescriptionVisuelle> AnalyserVetementAsync(byte[] imageJpeg);
    Task<List<ResultatRecherchePhoto>> RechercherParPhotoAsync(byte[] photoCaptureJpeg, List<CandidatPhotoArticle> candidatsActifs);
}

public interface IServiceVocalNaya
{
    Task<IntentionVocale> InterpreterCommandeVocaleAsync(byte[]? audioWav, string? texteReconnuLocal);
    void Parler(string texte);
}
