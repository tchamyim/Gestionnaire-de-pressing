using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

public sealed class TarifReferenceRepositoryMySql(MySqlConnectionFactory factory) : IRepository<TarifReference>
{
    public async Task<TarifReference?> ObtenirParIdAsync(int id)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM tarifs_reference WHERE id = @id LIMIT 1", cnx);
        cmd.Parameters.AddWithValue("@id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Mapper(r) : null;
    }

    public async Task<List<TarifReference>> ListerToutAsync()
    {
        var liste = new List<TarifReference>();
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM tarifs_reference ORDER BY categorie, designation", cnx);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            liste.Add(Mapper(r));
        return liste;
    }

    public async Task<int> AjouterAsync(TarifReference t)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        const string sql = """
            INSERT INTO tarifs_reference (code, designation, categorie, prix_base, coefficient_defaut)
            VALUES (@code, @desig, @cat, @prix, @coef);
            SELECT LAST_INSERT_ID();
            """;
        await using var cmd = new MySqlCommand(sql, cnx);
        cmd.Parameters.AddWithValue("@code", t.Code);
        cmd.Parameters.AddWithValue("@desig", t.Designation);
        cmd.Parameters.AddWithValue("@cat", t.Categorie.ToString().ToUpperInvariant());
        cmd.Parameters.AddWithValue("@prix", t.PrixBase);
        cmd.Parameters.AddWithValue("@coef", t.CoefficientDefaut);
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        t.Id = id;
        return id;
    }

    public async Task MettreAJourAsync(TarifReference t)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        const string sql = """
            UPDATE tarifs_reference
               SET code=@code, designation=@desig, categorie=@cat, prix_base=@prix, coefficient_defaut=@coef
             WHERE id=@id
            """;
        await using var cmd = new MySqlCommand(sql, cnx);
        cmd.Parameters.AddWithValue("@id", t.Id);
        cmd.Parameters.AddWithValue("@code", t.Code);
        cmd.Parameters.AddWithValue("@desig", t.Designation);
        cmd.Parameters.AddWithValue("@cat", t.Categorie.ToString().ToUpperInvariant());
        cmd.Parameters.AddWithValue("@prix", t.PrixBase);
        cmd.Parameters.AddWithValue("@coef", t.CoefficientDefaut);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task SupprimerAsync(int id)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM tarifs_reference WHERE id = @id", cnx);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static TarifReference Mapper(MySqlDataReader r)
    {
        var cat = r.GetString("categorie") switch
        {
            "DELICAT" => CategorieArticle.Delicat,
            "MAISON" => CategorieArticle.Maison,
            _ => CategorieArticle.Courant
        };
        return new TarifReference(
            r.GetInt32("id"),
            r.GetString("code"),
            r.GetString("designation"),
            cat,
            r.GetDecimal("prix_base"),
            r.GetDecimal("coefficient_defaut"));
    }
}
