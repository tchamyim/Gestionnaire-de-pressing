namespace FreshCare.Core.Modele;

/// <summary>
/// Photo de dépôt compressée et indexée pour documenter un article de pressing.
/// </summary>
public sealed class PhotoArticle
{
    public int Id { get; set; }
    public int ArticleId { get; init; }
    public string CheminFichier { get; init; }
    public string SignatureLocale { get; init; }
    public string? DescriptionIA { get; init; }
    public DateTime DateCapture { get; init; }

    public PhotoArticle(
        int articleId,
        string cheminFichier,
        string signatureLocale,
        string? descriptionIA = null,
        DateTime? dateCapture = null)
    {
        if (articleId <= 0)
            throw new ArgumentOutOfRangeException(nameof(articleId));
        if (string.IsNullOrWhiteSpace(cheminFichier))
            throw new ArgumentException("Le chemin du fichier photo est obligatoire.", nameof(cheminFichier));
        if (string.IsNullOrWhiteSpace(signatureLocale))
            throw new ArgumentException("La signature visuelle locale est obligatoire.", nameof(signatureLocale));

        ArticleId = articleId;
        CheminFichier = cheminFichier.Trim();
        SignatureLocale = signatureLocale.Trim();
        DescriptionIA = string.IsNullOrWhiteSpace(descriptionIA) ? null : descriptionIA.Trim();
        DateCapture = dateCapture ?? DateTime.Now;
    }
}
