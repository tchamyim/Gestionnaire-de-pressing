using System.Globalization;
using System.Text.Json;
using FreshCare.Core.Modele.Interfaces;
using OpenCvSharp;

namespace FreshCare.Infrastructure.Vision;

/// <summary>
/// Moteur hors ligne fondé sur un histogramme HSV normalisé (12 cases H x 4 cases S).
/// </summary>
public sealed class MoteurVisionLocal : IMoteurVisionLocal
{
    private const int CasesHue = 12;
    private const int CasesSaturation = 4;

    public string CalculerHistogrammeCouleur(byte[] imageJpeg)
    {
        ArgumentNullException.ThrowIfNull(imageJpeg);
        if (imageJpeg.Length == 0)
            throw new ArgumentException("La photo ne peut pas être vide.", nameof(imageJpeg));

        using var bgr = Cv2.ImDecode(imageJpeg, ImreadModes.Color);
        if (bgr.Empty())
            throw new InvalidDataException("La photo n'est pas une image lisible.");

        using var hsv = new Mat();
        Cv2.CvtColor(bgr, hsv, ColorConversionCodes.BGR2HSV);
        var histogramme = new double[CasesHue * CasesSaturation];
        var rows = hsv.Rows;
        var cols = hsv.Cols;
        var pasY = Math.Max(1, rows / 160);
        var pasX = Math.Max(1, cols / 160);
        var total = 0d;

        for (var y = 0; y < rows; y += pasY)
        {
            for (var x = 0; x < cols; x += pasX)
            {
                var pixel = hsv.At<Vec3b>(y, x);
                var indexHue = Math.Min(CasesHue - 1, pixel.Item0 * CasesHue / 180);
                var indexSaturation = Math.Min(CasesSaturation - 1, pixel.Item1 * CasesSaturation / 256);
                histogramme[indexHue * CasesSaturation + indexSaturation] += 1;
                total++;
            }
        }

        if (total == 0)
            throw new InvalidDataException("La photo ne contient aucun pixel exploitable.");

        for (var index = 0; index < histogramme.Length; index++)
            histogramme[index] /= total;

        return JsonSerializer.Serialize(histogramme);
    }

    public double ComparerSignatures(string signatureA, string signatureB)
    {
        var a = LireSignature(signatureA);
        var b = LireSignature(signatureB);
        if (a is null || b is null || a.Length != b.Length || a.Length == 0)
            return 0;

        var coefficientBhattacharyya = 0d;
        for (var index = 0; index < a.Length; index++)
            coefficientBhattacharyya += Math.Sqrt(Math.Max(0, a[index]) * Math.Max(0, b[index]));

        return Math.Clamp(coefficientBhattacharyya, 0, 1);
    }

    public List<ResultatRecherchePhoto> RechercherParPhotoLocalement(
        byte[] photoCaptureJpeg,
        List<CandidatPhotoArticle> candidatsActifs)
    {
        ArgumentNullException.ThrowIfNull(candidatsActifs);
        var signatureCapture = CalculerHistogrammeCouleur(photoCaptureJpeg);
        var resultats = new List<ResultatRecherchePhoto>(candidatsActifs.Count);

        foreach (var candidat in candidatsActifs)
        {
            var signature = candidat.SignatureLocale;
            if (string.IsNullOrWhiteSpace(signature) && File.Exists(candidat.CheminPhotoDepot))
            {
                try
                {
                    signature = CalculerHistogrammeCouleur(File.ReadAllBytes(candidat.CheminPhotoDepot));
                }
                catch (IOException)
                {
                    continue;
                }
                catch (InvalidDataException)
                {
                    continue;
                }
            }

            if (string.IsNullOrWhiteSpace(signature))
                continue;

            resultats.Add(new ResultatRecherchePhoto(
                candidat.ArticleId,
                candidat.NumeroCommande,
                candidat.NomClient,
                candidat.DesignationArticle,
                candidat.StatutActuel,
                candidat.EmplacementCintre,
                candidat.CheminPhotoDepot,
                ComparerSignatures(signatureCapture, signature),
                "Local"));
        }

        return resultats
            .OrderByDescending(resultat => resultat.ScoreSimilarite)
            .ThenBy(resultat => resultat.NumeroCommande, StringComparer.Ordinal)
            .Take(3)
            .ToList();
    }

    private static double[]? LireSignature(string signature)
    {
        if (string.IsNullOrWhiteSpace(signature))
            return null;
        try
        {
            return JsonSerializer.Deserialize<double[]>(signature);
        }
        catch (JsonException)
        {
            return signature.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(valeur => double.TryParse(valeur, NumberStyles.Float, CultureInfo.InvariantCulture, out var nombre)
                    ? nombre
                    : double.NaN)
                .All(double.IsFinite)
                ? signature.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .Select(valeur => double.Parse(valeur, CultureInfo.InvariantCulture))
                    .ToArray()
                : null;
        }
    }
}
