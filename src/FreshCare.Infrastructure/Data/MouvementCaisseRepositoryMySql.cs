using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

public sealed class MouvementCaisseRepositoryMySql(MySqlConnectionFactory factory) : IRepository<MouvementCaisse>
{
    public async Task<MouvementCaisse?> ObtenirParIdAsync(int id)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM mouvements_caisse WHERE id = @id LIMIT 1", cnx);
        cmd.Parameters.AddWithValue("@id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Mapper(r) : null;
    }

    public async Task<List<MouvementCaisse>> ListerToutAsync()
    {
        var liste = new List<MouvementCaisse>();
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM mouvements_caisse ORDER BY date_mouvement DESC, id DESC", cnx);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            liste.Add(Mapper(r));
        return liste;
    }

    public async Task<int> AjouterAsync(MouvementCaisse m)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        const string sql = """
            INSERT INTO mouvements_caisse (employe_id, date_mouvement, type_mouvement, montant, motif)
            VALUES (@empId, @date, @type, @montant, @motif);
            SELECT LAST_INSERT_ID();
            """;
        await using var cmd = new MySqlCommand(sql, cnx);
        cmd.Parameters.AddWithValue("@empId", m.EmployeId);
        cmd.Parameters.AddWithValue("@date", m.DateMouvement);
        cmd.Parameters.AddWithValue("@type", m.Type == TypeMouvementCaisse.Entree ? "ENTREE" : "SORTIE");
        cmd.Parameters.AddWithValue("@montant", m.Montant);
        cmd.Parameters.AddWithValue("@motif", m.Motif);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public Task MettreAJourAsync(MouvementCaisse entite) => Task.CompletedTask;

    public async Task SupprimerAsync(int id)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM mouvements_caisse WHERE id = @id", cnx);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static MouvementCaisse Mapper(MySqlDataReader r) => new(
        r.GetInt32("id"),
        r.GetInt32("employe_id"),
        r.GetDateTime("date_mouvement"),
        r.GetString("type_mouvement") == "SORTIE" ? TypeMouvementCaisse.Sortie : TypeMouvementCaisse.Entree,
        r.GetDecimal("montant"),
        r.GetString("motif"));
}
