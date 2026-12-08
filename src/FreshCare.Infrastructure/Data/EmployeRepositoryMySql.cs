using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

/// <summary>
/// Accès MySQL (XAMPP) pour la table 'employes' avec requêtes 100 % paramétrées (anti-injection SQL).
/// </summary>
public sealed class EmployeRepositoryMySql(MySqlConnectionFactory factory) : IRepository<Employe>
{
    public async Task<Employe?> ObtenirParIdAsync(int id)
    {
        const string sql = "SELECT * FROM employes WHERE id = @id LIMIT 1;";
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Mapper(reader) : null;
    }

    public async Task<Employe?> ObtenirParLoginAsync(string login)
    {
        const string sql = "SELECT * FROM employes WHERE login = @login LIMIT 1;";
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@login", login.Trim().ToLowerInvariant());

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Mapper(reader) : null;
    }

    public async Task<List<Employe>> ListerToutAsync()
    {
        const string sql = "SELECT * FROM employes ORDER BY nom, prenom;";
        var liste = new List<Employe>();
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            liste.Add(Mapper(reader));

        return liste;
    }

    public async Task<int> AjouterAsync(Employe e)
    {
        const string sql = """
            INSERT INTO employes
                (matricule, nom, prenom, telephone, email, login, mot_de_passe_hash, role, est_actif, tentatives_echouees, verrouille_jusqua, date_embauche)
            VALUES
                (@mat, @nom, @prenom, @tel, @email, @login, @hash, @role, @actif, @tent, @verr, @embauche);
            SELECT LAST_INSERT_ID();
            """;

        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        AjouterParametres(cmd, e);
        cmd.Parameters.AddWithValue("@embauche", e.DateEmbauche);

        e.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        return e.Id;
    }

    public async Task MettreAJourAsync(Employe e)
    {
        const string sql = """
            UPDATE employes SET
                matricule = @mat,
                nom = @nom,
                prenom = @prenom,
                telephone = @tel,
                email = @email,
                login = @login,
                mot_de_passe_hash = @hash,
                role = @role,
                est_actif = @actif,
                tentatives_echouees = @tent,
                verrouille_jusqua = @verr
            WHERE id = @id;
            """;

        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", e.Id);
        AjouterParametres(cmd, e);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task SupprimerAsync(int id)
    {
        // Désactivation logique pour préserver l'historique d'audit (BF-04.3)
        const string sql = "UPDATE employes SET est_actif = 0 WHERE id = @id;";
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void AjouterParametres(MySqlCommand cmd, Employe e)
    {
        cmd.Parameters.AddWithValue("@mat", e.Matricule);
        cmd.Parameters.AddWithValue("@nom", e.Nom);
        cmd.Parameters.AddWithValue("@prenom", e.Prenom);
        cmd.Parameters.AddWithValue("@tel", e.Telephone);
        cmd.Parameters.AddWithValue("@email", (object?)e.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@login", e.Login);
        cmd.Parameters.AddWithValue("@hash", e.MotDePasseHash);
        cmd.Parameters.AddWithValue("@role", RoleVersSql(e.Role));
        cmd.Parameters.AddWithValue("@actif", e.EstActif ? 1 : 0);
        cmd.Parameters.AddWithValue("@tent", e.TentativesEchouees);
        cmd.Parameters.AddWithValue("@verr", (object?)e.VerrouilleJusqua ?? DBNull.Value);
    }

    private static Employe Mapper(MySqlDataReader r)
    {
        var emp = new Employe
        {
            Id = r.GetInt32("id"),
            Matricule = r.GetString("matricule"),
            Nom = r.GetString("nom"),
            Prenom = r.GetString("prenom"),
            Telephone = r.GetString("telephone"),
            Email = r.IsDBNull(r.GetOrdinal("email")) ? null : r.GetString("email"),
            Login = r.GetString("login"),
            Role = SqlVersRole(r.GetString("role")),
            EstActif = r.GetBoolean("est_actif"),
            DateEmbauche = r.GetDateTime("date_embauche")
        };

        var hash = r.GetString("mot_de_passe_hash");
        if (!string.IsNullOrWhiteSpace(hash))
            emp.DefinirMotDePasseHash(hash);

        var verr = r.IsDBNull(r.GetOrdinal("verrouille_jusqua"))
            ? (DateTime?)null
            : r.GetDateTime("verrouille_jusqua");
        emp.RestaurerEtatConnexion(r.GetInt32("tentatives_echouees"), verr);
        return emp;
    }

    private static string RoleVersSql(RoleEmploye role) => role switch
    {
        RoleEmploye.Admin => "ADMIN",
        RoleEmploye.Reception => "RECEPTION",
        RoleEmploye.Atelier => "ATELIER",
        RoleEmploye.Livreur => "LIVREUR",
        _ => "RECEPTION"
    };

    private static RoleEmploye SqlVersRole(string role) => role.ToUpperInvariant() switch
    {
        "ADMIN" => RoleEmploye.Admin,
        "RECEPTION" => RoleEmploye.Reception,
        "ATELIER" => RoleEmploye.Atelier,
        "LIVREUR" => RoleEmploye.Livreur,
        _ => RoleEmploye.Reception
    };
}