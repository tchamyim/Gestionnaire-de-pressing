using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

public sealed class IncidentRepositoryMySql(MySqlConnectionFactory factory) : IRepository<Incident>
{
    public async Task<Incident?> ObtenirParIdAsync(int id)
    {
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM incidents WHERE id=@id LIMIT 1;", conn);
        cmd.Parameters.AddWithValue("@id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Mapper(r) : null;
    }

    public async Task<List<Incident>> ListerToutAsync()
    {
        var list = new List<Incident>();
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM incidents ORDER BY date_creation DESC;", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(Mapper(r));
        return list;
    }

    public async Task<int> AjouterAsync(Incident i)
    {
        const string sql = """
            INSERT INTO incidents (commande_id, article_id, employe_id, categorie, description, statut, resolution, date_creation, date_resolution)
            VALUES (@commande, @article, @employe, @categorie, @description, @statut, @resolution, @creation, @dateResolution);
            SELECT LAST_INSERT_ID();
            """;
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        AjouterParametres(cmd, i);
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        i.Id = id;
        return id;
    }

    public async Task MettreAJourAsync(Incident i)
    {
        const string sql = """
            UPDATE incidents SET categorie=@categorie, description=@description, statut=@statut,
                resolution=@resolution, date_resolution=@dateResolution WHERE id=@id;
            """;
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        AjouterParametres(cmd, i);
        cmd.Parameters.AddWithValue("@id", i.Id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task SupprimerAsync(int id)
    {
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM incidents WHERE id=@id;", conn);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void AjouterParametres(MySqlCommand cmd, Incident i)
    {
        cmd.Parameters.AddWithValue("@commande", i.CommandeId);
        cmd.Parameters.AddWithValue("@article", (object?)i.ArticleId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@employe", i.EmployeId);
        cmd.Parameters.AddWithValue("@categorie", i.Categorie.ToString().ToUpperInvariant() switch
        {
            "VETEMENTABIME" => "VETEMENT_ABIME", "TACHEPERSISTANTE" => "TACHE_PERSISTANTE",
            "REPRISEQUALITE" => "REPRISE_QUALITE", "ERREURLIVRAISON" => "ERREUR_LIVRAISON",
            _ => i.Categorie.ToString().ToUpperInvariant()
        });
        cmd.Parameters.AddWithValue("@description", i.Description);
        cmd.Parameters.AddWithValue("@statut", i.Statut switch
        {
            StatutIncident.EnCours => "EN_COURS", _ => i.Statut.ToString().ToUpperInvariant()
        });
        cmd.Parameters.AddWithValue("@resolution", (object?)i.Resolution ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@creation", i.DateCreation);
        cmd.Parameters.AddWithValue("@dateResolution", (object?)i.DateResolution ?? DBNull.Value);
    }

    private static Incident Mapper(MySqlDataReader r)
    {
        var i = new Incident(r.GetInt32("commande_id"),
            r.IsDBNull(r.GetOrdinal("article_id")) ? null : r.GetInt32("article_id"), r.GetInt32("employe_id"),
            CommandeRepositoryMySql.ParseSql<CategorieIncident>(r.GetString("categorie")),
            r.GetString("description"), r.GetDateTime("date_creation"))
        { Id = r.GetInt32("id") };
        i.RestaurerEtat(CommandeRepositoryMySql.ParseSql<StatutIncident>(r.GetString("statut")),
            r.IsDBNull(r.GetOrdinal("resolution")) ? null : r.GetString("resolution"),
            r.IsDBNull(r.GetOrdinal("date_resolution")) ? null : r.GetDateTime("date_resolution"));
        return i;
    }
}
