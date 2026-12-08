using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

public sealed class MachineRepositoryMySql(MySqlConnectionFactory factory) : IRepository<Machine>
{
    public async Task<Machine?> ObtenirParIdAsync(int id)
    {
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM machines WHERE id=@id LIMIT 1;", conn);
        cmd.Parameters.AddWithValue("@id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Mapper(r) : null;
    }
    public async Task<List<Machine>> ListerToutAsync()
    {
        var list = new List<Machine>();
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM machines ORDER BY reference;", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(Mapper(r));
        return list;
    }
    public async Task<int> AjouterAsync(Machine m)
    {
        const string sql = "INSERT INTO machines (reference, nom, type_machine, capacite_kg, etat, date_derniere_maintenance) VALUES (@ref,@nom,@type,@capacite,@etat,@maintenance); SELECT LAST_INSERT_ID();";
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        AjouterParametres(cmd, m);
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync()); m.Id = id; return id;
    }
    public async Task MettreAJourAsync(Machine m)
    {
        const string sql = "UPDATE machines SET nom=@nom,type_machine=@type,capacite_kg=@capacite,etat=@etat,date_derniere_maintenance=@maintenance WHERE id=@id;";
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn); AjouterParametres(cmd, m); cmd.Parameters.AddWithValue("@id", m.Id); await cmd.ExecuteNonQueryAsync();
    }
    public async Task SupprimerAsync(int id)
    {
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM machines WHERE id=@id;", conn); cmd.Parameters.AddWithValue("@id", id); await cmd.ExecuteNonQueryAsync();
    }
    private static void AjouterParametres(MySqlCommand cmd, Machine m)
    {
        cmd.Parameters.AddWithValue("@ref", m.Reference); cmd.Parameters.AddWithValue("@nom", m.Nom);
        cmd.Parameters.AddWithValue("@type", m.Type.ToString().ToUpperInvariant()); cmd.Parameters.AddWithValue("@capacite", m.CapaciteKg);
        cmd.Parameters.AddWithValue("@etat", m.Etat switch { EtatMachine.EnMarche => "EN_MARCHE", EtatMachine.EnMaintenance => "EN_MAINTENANCE", EtatMachine.EnPanne => "EN_PANNE", _ => "DISPONIBLE" });
        cmd.Parameters.AddWithValue("@maintenance", (object?)m.DateDerniereMaintenance ?? DBNull.Value);
    }
    private static Machine Mapper(MySqlDataReader r)
    {
        var m = new Machine(r.GetString("reference"), r.GetString("nom"), CommandeRepositoryMySql.ParseSql<TypeMachine>(r.GetString("type_machine")),
            r.GetDecimal("capacite_kg"), etat: EtatMachine.Disponible,
            dateDerniereMaintenance: r.IsDBNull(r.GetOrdinal("date_derniere_maintenance")) ? null : r.GetDateTime("date_derniere_maintenance")) { Id = r.GetInt32("id") };
        var etatSql = r.GetString("etat");
        var etat = etatSql switch { "EN_MARCHE" => EtatMachine.EnMarche, "EN_MAINTENANCE" or "MAINTENANCE" => EtatMachine.EnMaintenance, "EN_PANNE" or "PANNE" => EtatMachine.EnPanne, _ => EtatMachine.Disponible };
        m.RestaurerEtat(etat, m.DateDerniereMaintenance);
        return m;
    }
}
