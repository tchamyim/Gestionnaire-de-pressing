using System.Security.Cryptography;
using BcryptEngine = BCrypt.Net.BCrypt;
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Persistence;

public sealed class AuthentificationMySqlService(MySqlConnectionFactory connections) : IServiceAuthentification
{
    public async Task<SessionEmploye> ConnexionAsync(string login, string motDePasse)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(motDePasse))
            throw new AuthentificationException("Saisissez votre identifiant et votre mot de passe.");

        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("""
            SELECT id, login, nom, prenom, mot_de_passe_hash, role, est_actif,
                   tentatives_echouees, verrouille_jusqua
              FROM employes WHERE login = @login LIMIT 1
            """, connection);
        command.Parameters.AddWithValue("@login", login.Trim());
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        if (!await reader.ReadAsync().ConfigureAwait(false))
        {
            // Rend le temps des identifiants inconnus comparable au contrôle BCrypt normal.
            _ = BcryptEngine.HashPassword(motDePasse, workFactor: 10);
            throw new AuthentificationException("Identifiants invalides ou compte inactif.");
        }

        var id = reader.GetInt32("id");
        var nomUtilisateur = reader.GetString("login");
        var nomComplet = string.Join(' ', new[] { reader.GetString("prenom"), reader.GetString("nom") }.Where(v => !string.IsNullOrWhiteSpace(v)));
        var empreinte = reader.GetString("mot_de_passe_hash");
        var role = MySqlValueMappings.DepuisSql<FreshCare.Core.Modele.RoleEmploye>(reader.GetString("role"));
        var actif = reader.GetBoolean("est_actif");
        var verrouilleJusqua = reader.IsDBNull("verrouille_jusqua") ? (DateTime?)null : reader.GetDateTime("verrouille_jusqua");
        await reader.CloseAsync().ConfigureAwait(false);

        var estVerrouille = verrouilleJusqua.HasValue && verrouilleJusqua.Value > DateTime.Now;
        if (!actif || estVerrouille || !VerifierMotDePasse(motDePasse, empreinte))
        {
            if (actif && !estVerrouille)
                await EnregistrerEchecAsync(connection, id).ConfigureAwait(false);
            throw new AuthentificationException(estVerrouille
                ? $"Compte temporairement verrouillé jusqu'au {verrouilleJusqua:HH:mm}."
                : "Identifiants invalides ou compte inactif.");
        }

        await using var reinitialiser = new MySqlCommand("UPDATE employes SET tentatives_echouees = 0, verrouille_jusqua = NULL WHERE id = @id", connection);
        reinitialiser.Parameters.AddWithValue("@id", id);
        await reinitialiser.ExecuteNonQueryAsync().ConfigureAwait(false);
        return new SessionEmploye(id, nomUtilisateur, nomComplet, role);
    }

    private static bool VerifierMotDePasse(string motDePasse, string empreinte)
    {
        try
        {
            return BcryptEngine.Verify(motDePasse, empreinte);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static async Task EnregistrerEchecAsync(MySqlConnection connection, int employeId)
    {
        await using var update = new MySqlCommand("""
            UPDATE employes
               SET tentatives_echouees = tentatives_echouees + 1,
                   verrouille_jusqua = CASE WHEN tentatives_echouees + 1 >= 5
                       THEN DATE_ADD(NOW(), INTERVAL 15 MINUTE) ELSE verrouille_jusqua END
             WHERE id = @id AND (verrouille_jusqua IS NULL OR verrouille_jusqua <= NOW())
            """, connection);
        update.Parameters.AddWithValue("@id", employeId);
        await update.ExecuteNonQueryAsync().ConfigureAwait(false);
    }
}
