using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Infrastructure.Vision;

/// <summary>
/// Utilise Gemini avec délai maximal de huit secondes et conserve un résultat local hors ligne.
/// </summary>
public sealed class ServiceVisionHybride(
    IMoteurVisionLocal moteurLocal,
    IMoteurGeminiVision? moteurGemini = null) : IServiceVision
{
    public async Task<DescriptionVisuelle> AnalyserVetementAsync(byte[] imageJpeg)
    {
        ArgumentNullException.ThrowIfNull(imageJpeg);
        string signature;
        try
        {
            signature = moteurLocal.CalculerHistogrammeCouleur(imageJpeg);
        }
        catch
        {
            signature = string.Empty;
        }

        if (moteurGemini is not null)
        {
            try
            {
                var description = await moteurGemini.AnalyserVetementAsync(imageJpeg).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(description))
                    return new DescriptionVisuelle(signature, description, "Gemini");
            }
            catch (Exception)
            {
                // Une panne réseau, un délai dépassé ou une réponse invalide active le moteur local.
            }
        }

        return new DescriptionVisuelle(signature, null, "Local");
    }

    public async Task<List<ResultatRecherchePhoto>> RechercherParPhotoAsync(
        byte[] photoCaptureJpeg,
        List<CandidatPhotoArticle> candidatsActifs)
    {
        ArgumentNullException.ThrowIfNull(photoCaptureJpeg);
        ArgumentNullException.ThrowIfNull(candidatsActifs);

        List<ResultatRecherchePhoto> resultatsLocaux = [];
        try
        {
            resultatsLocaux = moteurLocal.RechercherParPhotoLocalement(photoCaptureJpeg, candidatsActifs);
        }
        catch (Exception)
        {
            // La voie cloud reste disponible même si une signature locale est illisible.
        }

        if (moteurGemini is not null)
        {
            try
            {
                var resultatsGemini = await moteurGemini.RechercherParPhotoAsync(photoCaptureJpeg, candidatsActifs)
                    .ConfigureAwait(false);
                if (resultatsGemini.Count > 0 || resultatsLocaux.Count == 0)
                    return resultatsGemini.Take(3).ToList();
            }
            catch (Exception)
            {
                // Timeout et erreurs cloud basculent sur le classement HSV local.
            }
        }

        return resultatsLocaux.Take(3).ToList();
    }
}
