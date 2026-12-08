using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

/// <summary>
/// Accès MySQL (XAMPP) pour la table 'licences' (essai serveur + clés d'activation).
/// </summary>
public sealed class LicenceRepositoryMySql(MySqlConnectionFactory factory) : IRepository<Licence>
{
    public Task<DateTime> ObtenirHeureServeurAsync() => factory.ObtenirHeureServeurAsync();

    public async Task<Licence?> ObtenirParIdAsync(int id)
    {
        const string sql = "SELECT * FROM licences WHERE id = @id LIMIT 1;";
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Mapper(reader) : null;
    }

    public async Task<Licence?> ObtenirParCleAsync(string cle)
    {
        const string sql = "SELECT * FROM licences WHERE cle_activation = @cle LIMIT 1;";
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@cle", cle.Trim().ToUpperInvariant());

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Mapper(reader) : null;
    }

    public async Task<Licence?> ObtenirParEmpreinteAsync(string empreinte)
    {
        const string sql = "SELECT * FROM licences WHERE empreinte_installation = @emp ORDER BY est_essai ASC, date_expiration DESC LIMIT 1;";
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@emp", empreinte.Trim());

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Mapper(reader) : null;
    }

    public async Task<List<Licence>> ListerToutAsync()
    {
        const string sql = "SELECT * FROM licences ORDER BY date_debut DESC;";
        var liste = new List<Licence>();
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            liste.Add(Mapper(reader));

        return liste;
    }

    public async Task<int> AjouterAsync(Licence l)
    {
        const string sql = """
            INSERT INTO licences
                (cle_activation, empreinte_installation, est_essai, date_debut, date_expiration, max_postes, est_revoquee)
            VALUES
                (@cle, @emp, @essai, @debut, @exp, @max, @rev);
            SELECT LAST_INSERT_ID();
            """;

        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@cle", l.CleActivation);
        cmd.Parameters.AddWithValue("@emp", l.EmpreinteInstallation);
        cmd.Parameters.AddWithValue("@essai", l.EstEssai ? 1 : 0);
        cmd.Parameters.AddWithValue("@debut", l.DateDebut);
        cmd.Parameters.AddWithValue("@exp", l.DateExpiration);
        cmd.Parameters.AddWithValue("@max", l.MaxPostes);
        cmd.Parameters.AddWithValue("@rev", l.EstRevoquee ? 1 : 0);

        l.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        return l.Id;
    }

    public async Task MettreAJourAsync(Licence l)
    {
        const string sql = """
            UPDATE licences SET
                empreinte_installation = @emp,
                est_essai = @essai,
                date_expiration = @exp,
                max_postes = @max,
                est_revoquee = @rev
            WHERE id = @id;
            """;

        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", l.Id);
        cmd.Parameters.AddWithValue("@emp", l.EmpreinteInstallation);
        cmd.Parameters.AddWithValue("@essai", l.EstEssai ? 1 : 0);
        cmd.Parameters.AddWithValue("@exp", l.DateExpiration);
        cmd.Parameters.AddWithValue("@max", l.MaxPostes);
        cmd.Parameters.AddWithValue("@rev", l.EstRevoquee ? 1 : 0);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task SupprimerAsync(int id)
    {
        const string sql = "UPDATE licences SET est_revoquee = 1 WHERE id = @id;";
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static Licence Mapper(MySqlDataReader r)
    {
        var lic = new Licence
        {
            Id = r.GetInt32("id"),
            CleActivation = r.GetString("cle_activation"),
            EmpreinteInstallation = r.GetString("empreinte_installation"),
            EstEssai = r.GetBoolean("est_essai"),
            DateDebut = r.GetDateTime("date_debut"),
            DateExpiration = r.GetDateTime("date_expiration"),
            MaxPostes = r.GetInt32("max_postes")
        };
        lic.RestaurerRevocation(r.GetBoolean("est_revoquee"));
        return lic;
    }
}