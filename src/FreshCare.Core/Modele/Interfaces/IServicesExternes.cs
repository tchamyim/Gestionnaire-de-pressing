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

/// <summary>
/// Moteur local indépendant de la disponibilité réseau et des API Gemini.
/// </summary>
public interface IMoteurVisionLocal
{
    string CalculerHistogrammeCouleur(byte[] imageJpeg);
    double ComparerSignatures(string signatureA, string signatureB);
    List<ResultatRecherchePhoto> RechercherParPhotoLocalement(byte[] photoCaptureJpeg, List<CandidatPhotoArticle> candidatsActifs);
}

/// <summary>
/// Port cloud isolé afin que le fallback reste testable sans appel réseau réel.
/// </summary>
public interface IMoteurGeminiVision
{
    Task<string?> AnalyserVetementAsync(byte[] imageJpeg);
    Task<List<ResultatRecherchePhoto>> RechercherParPhotoAsync(byte[] photoCaptureJpeg, List<CandidatPhotoArticle> candidatsActifs);
}

public interface IMoteurGeminiAudio
{
    Task<IntentionVocale> InterpreterAudioAsync(byte[] audioWav);
}

public interface IMoteurVocalLocal
{
    Task<string?> ReconnaitreAsync(byte[]? audioWav);
    void Parler(string texte);
}

/// <summary>Capture un extrait microphone au format WAV pour les moteurs vocaux.</summary>
public interface ICaptureMicrophone
{
    Task<byte[]> EnregistrerAsync(TimeSpan dureeMaximale, CancellationToken cancellationToken = default);
}

/// <summary>
/// Exécute une intention Naya après confirmation explicite. L'adaptateur doit revalider RBAC,
/// état métier et paramètres au moment de l'exécution.
/// </summary>
public interface INayaActionExecutor
{
    Task<string> ExecuterAsync(int employeId, IntentionVocale intention);
}

/// <summary>Journal d'audit en ajout seul pour les confirmations, exécutions et annulations Naya.</summary>
public interface INayaAuditSink
{
    Task EnregistrerAsync(int employeId, string typeAction, string details);
}
