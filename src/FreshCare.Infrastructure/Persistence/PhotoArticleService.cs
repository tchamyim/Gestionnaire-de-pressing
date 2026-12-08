using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Infrastructure.Persistence;

public sealed class PhotoArticleService(IPhotoArticleRepository photos, IServiceVision vision) : IPhotoArticleIndexeur
{
    public async Task<PhotoArticle> IndexerAsync(int articleId, byte[] imageJpeg, string cheminFichier)
    {
        ArgumentNullException.ThrowIfNull(imageJpeg);
        if (articleId <= 0)
            throw new ArgumentOutOfRangeException(nameof(articleId));
        if (string.IsNullOrWhiteSpace(cheminFichier))
            throw new ArgumentException("Le chemin de la photo enregistrée est obligatoire.", nameof(cheminFichier));

        var description = await vision.AnalyserVetementAsync(imageJpeg).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(description.SignatureLocale))
            throw new InvalidDataException("La signature locale de l'article n'a pas pu être calculée.");
        var photo = new PhotoArticle(articleId, cheminFichier, description.SignatureLocale, description.DescriptionIA);
        await photos.AjouterAsync(photo).ConfigureAwait(false);
        return photo;
    }
}
