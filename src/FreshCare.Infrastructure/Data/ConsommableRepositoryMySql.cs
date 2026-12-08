using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

public sealed class ConsommableRepositoryMySql(MySqlConnectionFactory factory) : IRepository<Consommable>
{
    public async Task<Consommable?> ObtenirParIdAsync(int id)
    {
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM consommables WHERE id=@id LIMIT 1;", conn); cmd.Parameters.AddWithValue("@id", id);
        await using var r = await cmd.ExecuteReaderAsync(); return await r.ReadAsync() ? Mapper(r) : null;
    }
    public async Task<List<Consommable>> ListerToutAsync()
    {
        var list = new List<Consommable>(); await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM consommables ORDER BY nom;", conn); await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(Mapper(r)); return list;
    }
    public async Task<int> AjouterAsync(Consommable c)
    {
        const string sql = "INSERT INTO consommables (nom,unite,quantite_stock,seuil_alerte) VALUES (@nom,@unite,@quantite,@seuil); SELECT LAST_INSERT_ID();";
        await using var conn = await factory.OuvrirConnexionAsync(); await using var cmd = new MySqlCommand(sql, conn); Parametres(cmd, c);
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync()); c.Id = id; return id;
    }
    public async Task MettreAJourAsync(Consommable c)
    {
        const string sql = "UPDATE consommables SET nom=@nom,unite=@unite,quantite_stock=@quantite,seuil_alerte=@seuil WHERE id=@id;";
        await using var conn = await factory.OuvrirConnexionAsync(); await using var cmd = new MySqlCommand(sql, conn); Parametres(cmd, c); cmd.Parameters.AddWithValue("@id", c.Id); await cmd.ExecuteNonQueryAsync();
    }
    public async Task SupprimerAsync(int id)
    {
        await using var conn = await factory.OuvrirConnexionAsync(); await using var cmd = new MySqlCommand("DELETE FROM consommables WHERE id=@id;", conn); cmd.Parameters.AddWithValue("@id", id); await cmd.ExecuteNonQueryAsync();
    }
    private static void Parametres(MySqlCommand cmd, Consommable c)
    {
        cmd.Parameters.AddWithValue("@nom", c.Nom); cmd.Parameters.AddWithValue("@unite", c.Unite);
        cmd.Parameters.AddWithValue("@quantite", c.QuantiteStock); cmd.Parameters.AddWithValue("@seuil", c.SeuilAlerte);
    }
    private static Consommable Mapper(MySqlDataReader r)
        => new(r.GetString("nom"), r.GetString("unite"), r.GetDecimal("quantite_stock"), r.GetDecimal("seuil_alerte"), r.GetDateTime("derniere_maj")) { Id = r.GetInt32("id") };
}
