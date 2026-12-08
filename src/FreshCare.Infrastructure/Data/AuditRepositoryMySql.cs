using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

/// <summary>
/// Accès MySQL (XAMPP) pour 'journal_audit' en AJOUT SEUL (append-only — RG-19).
/// Toute tentative de modification ou suppression est bloquée par exception.
/// </summary>
public sealed class AuditRepositoryMySql(MySqlConnectionFactory factory) : IRepository<JournalAudit>
{
    public async Task<JournalAudit?> ObtenirParIdAsync(int id)
    {
        const string sql = "SELECT * FROM journal_audit WHERE id = @id LIMIT 1;";
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Mapper(reader) : null;
    }

    public async Task<List<JournalAudit>> ListerToutAsync()
    {
        const string sql = "SELECT * FROM journal_audit ORDER BY date_action DESC LIMIT 500;";
        var liste = new List<JournalAudit>();
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            liste.Add(Mapper(reader));

        return liste;
    }

    public async Task<int> AjouterAsync(JournalAudit entry)
    {
        const string sql = """
            INSERT INTO journal_audit (date_action, employe_id, nom_poste, type_action, details)
            VALUES (NOW(), @empId, @poste, @type, @details);
            SELECT LAST_INSERT_ID();
            """;

        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@empId", (object?)entry.EmployeId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@poste", entry.NomPoste);
        cmd.Parameters.AddWithValue("@type", entry.TypeAction);
        cmd.Parameters.AddWithValue("@details", entry.Details);

        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    // RG-19 : Le journal d'audit ne peut JAMAIS être modifié ni supprimé
    public Task MettreAJourAsync(JournalAudit entite)
        => throw new NotSupportedException("Le journal d'audit est en ajout seul : modification interdite (RG-19).");

    public Task SupprimerAsync(int id)
        => throw new NotSupportedException("Le journal d'audit est en ajout seul : suppression interdite (RG-19).");

    private static JournalAudit Mapper(MySqlDataReader r) => new(
        Id: r.GetInt64("id"),
        DateAction: r.GetDateTime("date_action"),
        EmployeId: r.IsDBNull(r.GetOrdinal("employe_id")) ? null : r.GetInt32("employe_id"),
        NomPoste: r.GetString("nom_poste"),
        TypeAction: r.GetString("type_action"),
        Details: r.GetString("details")
    );
}