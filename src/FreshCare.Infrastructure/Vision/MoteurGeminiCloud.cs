using System.Text.Json;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Infrastructure.IA;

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

        var candidats = candidatsActifs.Select(candidat => new
        {
            articleId = candidat.ArticleId,
            designation = candidat.DesignationArticle,
            description = candidat.DescriptionIA ?? string.Empty,
            signatureCouleurLocale = candidat.SignatureLocale
        }).ToArray();
        var contexte = "Compare la photo aux vêtements candidats. Retourne seulement un JSON conforme au schéma, avec au plus trois articleId présents dans la liste. confidence est un nombre entre 0 et 1. Si aucun candidat ne convient, retourne matches vide. Candidats: "
            + JsonSerializer.Serialize(candidats);
        object[] input =
        [
            new { type = "text", text = contexte },
            new { type = "image", data = Convert.ToBase64String(photoCaptureJpeg), mime_type = "image/jpeg" }
        ];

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
