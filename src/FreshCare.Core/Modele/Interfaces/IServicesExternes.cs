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

// === Contrats de services externes (IServicePdfQr et INotificateurEmail sont dans leurs propres fichiers) ===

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
