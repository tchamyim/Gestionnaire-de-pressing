using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Persistence;

public sealed class PhotoArticleMySqlRepository(MySqlConnectionFactory connections) : IPhotoArticleRepository
{
    public async Task<int> AjouterAsync(PhotoArticle photo)
    {
        ArgumentNullException.ThrowIfNull(photo);
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("""
            INSERT INTO photos_articles (article_id, chemin_fichier, signature_locale, description_ia, date_capture)
            VALUES (@article_id, @chemin, @signature, @description, @date_capture);
            SELECT LAST_INSERT_ID();
            """, connection);
        command.Parameters.AddWithValue("@article_id", photo.ArticleId);
        command.Parameters.AddWithValue("@chemin", photo.CheminFichier);
        command.Parameters.AddWithValue("@signature", photo.SignatureLocale);
        command.Parameters.AddWithValue("@description", (object?)photo.DescriptionIA ?? DBNull.Value);
        command.Parameters.AddWithValue("@date_capture", photo.DateCapture);
        photo.Id = Convert.ToInt32(await command.ExecuteScalarAsync().ConfigureAwait(false));
        return photo.Id;
    }

    public async Task<IReadOnlyList<PhotoArticle>> ListerParArticleAsync(int articleId)
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("""
            SELECT id, article_id, chemin_fichier, signature_locale, description_ia, date_capture
              FROM photos_articles WHERE article_id = @article_id ORDER BY date_capture DESC, id DESC
            """, connection);
        command.Parameters.AddWithValue("@article_id", articleId);
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        var photos = new List<PhotoArticle>();
        while (await reader.ReadAsync().ConfigureAwait(false))
            photos.Add(new PhotoArticle(reader.GetInt32("article_id"), reader.GetString("chemin_fichier"),
                reader.GetString("signature_locale"), reader.IsDBNull("description_ia") ? null : reader.GetString("description_ia"),
                reader.GetDateTime("date_capture")) { Id = reader.GetInt32("id") });
        return photos;
    }
}
