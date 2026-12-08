using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

public sealed class PaiementRepositoryMySql(MySqlConnectionFactory factory) : IRepository<Paiement>
{
    public async Task<Paiement?> ObtenirParIdAsync(int id)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM paiements WHERE id = @id LIMIT 1", cnx);
        cmd.Parameters.AddWithValue("@id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Mapper(r) : null;
    }

    public async Task<List<Paiement>> ListerToutAsync()
    {
        var liste = new List<Paiement>();
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM paiements ORDER BY date_paiement DESC, id DESC", cnx);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            liste.Add(Mapper(r));
        return liste;
    }

    public async Task<int> AjouterAsync(Paiement p)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        const string sql = """
            INSERT INTO paiements (commande_id, employe_id, date_paiement, montant, mode_paiement, signature_qr_hmac)
            VALUES (@cmdId, @empId, @date, @montant, @mode, @sig);
            SELECT LAST_INSERT_ID();
            """;
        await using var cmd = new MySqlCommand(sql, cnx);
        cmd.Parameters.AddWithValue("@cmdId", p.CommandeId);
        cmd.Parameters.AddWithValue("@empId", p.EmployeId);
        cmd.Parameters.AddWithValue("@date", p.DatePaiement);
        cmd.Parameters.AddWithValue("@montant", p.Montant);
        cmd.Parameters.AddWithValue("@mode", VersSql(p.Mode));
        cmd.Parameters.AddWithValue("@sig", p.SignatureQrHmac);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public Task MettreAJourAsync(Paiement entite) => Task.CompletedTask;

    public async Task SupprimerAsync(int id)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM paiements WHERE id = @id", cnx);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static string VersSql(ModePaiement mode) => mode switch
    {
        ModePaiement.MobileMoney => "MOBILE_MONEY",
        ModePaiement.CarteBancaire => "CARTE_BANCAIRE",
        ModePaiement.Virement => "VIREMENT",
        _ => "ESPECES"
    };

    private static ModePaiement DepuisSql(string sql) => sql switch
    {
        "MOBILE_MONEY" => ModePaiement.MobileMoney,
        "CARTE_BANCAIRE" => ModePaiement.CarteBancaire,
        "VIREMENT" => ModePaiement.Virement,
        _ => ModePaiement.Especes
    };

    private static Paiement Mapper(MySqlDataReader r) => new(
        r.GetInt32("id"),
        r.GetInt32("commande_id"),
        r.GetInt32("employe_id"),
        r.GetDateTime("date_paiement"),
        r.GetDecimal("montant"),
        DepuisSql(r.GetString("mode_paiement")),
        r.GetString("signature_qr_hmac"));
}
