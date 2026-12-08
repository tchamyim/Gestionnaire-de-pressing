using System.Text.Json;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Infrastructure.IA;
using OpenCvSharp;

namespace FreshCare.Infrastructure.Vision;

/// <summary>
/// Analyse d'image et classement sémantique de candidats via l'API multimodale Gemini.
/// </summary>
public sealed class MoteurGeminiCloud(GeminiInteractionsClient client) : IMoteurGeminiVision
{
    private static readonly object SchemaComparaison = new
    {
        type = "object",
        properties = new
        {
            matches = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        articleId = new { type = "integer" },
                        confidence = new { type = "number" },
                        reason = new { type = "string" }
                    },
                    required = new[] { "articleId", "confidence", "reason" }
                }
            }
        },
        required = new[] { "matches" }
    };

    public async Task<string?> AnalyserVetementAsync(byte[] imageJpeg)
    {
        ArgumentNullException.ThrowIfNull(imageJpeg);
        object[] input =
        [
            new { type = "text", text = "Décris brièvement le type de vêtement, ses couleurs, sa matière visible et ses signes distinctifs. Ne déduis pas d'informations absentes de la photo." },
            new { type = "image", data = Convert.ToBase64String(imageJpeg), mime_type = "image/jpeg" }
        ];
        var resultat = await client.GenererTexteAsync(input).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(resultat) ? null : resultat.Trim();
    }

    public async Task<List<ResultatRecherchePhoto>> RechercherParPhotoAsync(
        byte[] photoCaptureJpeg,
        List<CandidatPhotoArticle> candidatsActifs)
    {
        ArgumentNullException.ThrowIfNull(photoCaptureJpeg);
        ArgumentNullException.ThrowIfNull(candidatsActifs);
        if (candidatsActifs.Count == 0)
            return [];

        var moteurLocal = new MoteurVisionLocal();
        var signatureCapture = moteurLocal.CalculerHistogrammeCouleur(photoCaptureJpeg);
        var candidats = candidatsActifs
            .Select(candidat => new
            {
                Candidat = candidat,
                ScoreLocal = moteurLocal.ComparerSignatures(signatureCapture, candidat.SignatureLocale)
            })
            .OrderByDescending(element => element.ScoreLocal)
            .Take(8)
            .ToList();
        var photosCandidates = new List<(CandidatPhotoArticle Candidat, byte[] Image)>();
        foreach (var element in candidats)
        {
            if (!File.Exists(element.Candidat.CheminPhotoDepot))
                continue;
            try
            {
                var source = await File.ReadAllBytesAsync(element.Candidat.CheminPhotoDepot).ConfigureAwait(false);
                using var image = Cv2.ImDecode(source, ImreadModes.Color);
                if (image.Empty())
                    continue;
                var coteLong = Math.Max(image.Width, image.Height);
                var facteur = Math.Min(1d, 480d / coteLong);
                var taille = new Size(Math.Max(1, (int)(image.Width * facteur)), Math.Max(1, (int)(image.Height * facteur)));
                using var reduite = new Mat();
                Cv2.Resize(image, reduite, taille, 0, 0, InterpolationFlags.Area);
                Cv2.ImEncode(".jpg", reduite, out var bytes, new ImageEncodingParam(ImwriteFlags.JpegQuality, 65));
                if (bytes.Length > 0)
                    photosCandidates.Add((element.Candidat, bytes));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OpenCVException)
            {
                // Un fichier de dépôt illisible est ignoré; les autres photos restent comparables.
            }
        }

        if (photosCandidates.Count == 0)
            return [];

        var contexte = "L'image cible est suivie de photos candidates dans le même ordre que cette liste. Compare réellement les photos, avec priorité à la forme et aux couleurs. Retourne au plus trois articleId présents ici et une confiance entre 0 et 1. N'invente aucun identifiant. Si aucune photo ne correspond, retourne matches vide. Candidats: "
            + JsonSerializer.Serialize(photosCandidates.Select(photo => new
            {
                articleId = photo.Candidat.ArticleId,
                designation = photo.Candidat.DesignationArticle,
                description = photo.Candidat.DescriptionIA ?? string.Empty
            }));
        var input = new List<object>
        {
            new { type = "text", text = contexte },
            new { type = "image", data = Convert.ToBase64String(WebcamService.CompresserJpeg(photoCaptureJpeg, 640, 72)), mime_type = "image/jpeg" }
        };
        foreach (var photo in photosCandidates)
        {
            input.Add(new { type = "text", text = $"Photo candidate {photo.Candidat.ArticleId}, {photo.Candidat.DesignationArticle}" });
            input.Add(new { type = "image", data = Convert.ToBase64String(photo.Image), mime_type = "image/jpeg" });
        }

        var json = await client.GenererTexteAsync(input, new
        {
            type = "text",
            mime_type = "application/json",
            schema = SchemaComparaison
        }).ConfigureAwait(false);

        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("matches", out var matches) || matches.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Gemini n'a pas retourné la liste JSON des correspondances.");

        var candidatsParId = candidatsActifs.ToDictionary(candidat => candidat.ArticleId);
        var resultats = new List<ResultatRecherchePhoto>(3);
        foreach (var match in matches.EnumerateArray())
        {
            if (resultats.Count == 3)
                break;
            if (!match.TryGetProperty("articleId", out var idElement) || !idElement.TryGetInt32(out var articleId) ||
                !candidatsParId.TryGetValue(articleId, out var candidat) ||
                !match.TryGetProperty("confidence", out var confianceElement) || !confianceElement.TryGetDouble(out var confiance))
                continue;

            resultats.Add(new ResultatRecherchePhoto(
                candidat.ArticleId,
                candidat.NumeroCommande,
                candidat.NomClient,
                candidat.DesignationArticle,
                candidat.StatutActuel,
                candidat.EmplacementCintre,
                candidat.CheminPhotoDepot,
                Math.Clamp(confiance, 0, 1),
                "Gemini"));
        }

        return resultats.OrderByDescending(resultat => resultat.ScoreSimilarite).ToList();
    }
}
