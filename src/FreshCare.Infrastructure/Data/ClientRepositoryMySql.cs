using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

public sealed class ClientRepositoryMySql(MySqlConnectionFactory factory) : IRepository<Client>
{
    public async Task<Client?> ObtenirParIdAsync(int id)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM clients WHERE id = @id LIMIT 1", cnx);
        cmd.Parameters.AddWithValue("@id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Mapper(r) : null;
    }

    public async Task<List<Client>> ListerToutAsync()
    {
        var liste = new List<Client>();
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM clients ORDER BY nom, id", cnx);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            liste.Add(Mapper(r));
        return liste;
    }

    public async Task<int> AjouterAsync(Client c)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        const string sql = """
            INSERT INTO clients (type_client, nom, prenom, raison_sociale, niu, telephone, whatsapp, email,
                rue, quartier, ville, repere, preferences_lavage, points_fidelite, taux_remise_negocie, plafond_credit, date_inscription)
            VALUES (@type, @nom, @prenom, @rs, @niu, @tel, @wa, @email,
                @rue, @quartier, @ville, @repere, @pref, @pts, @remise, @plafond, @date);
            SELECT LAST_INSERT_ID();
            """;
        await using var cmd = new MySqlCommand(sql, cnx);
        RemplirParametres(cmd, c);
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        c.Id = id;
        return id;
    }

    public async Task MettreAJourAsync(Client c)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        const string sql = """
            UPDATE clients
               SET type_client=@type, nom=@nom, prenom=@prenom, raison_sociale=@rs, niu=@niu,
                   telephone=@tel, whatsapp=@wa, email=@email, rue=@rue, quartier=@quartier,
                   ville=@ville, repere=@repere, preferences_lavage=@pref, points_fidelite=@pts,
                   taux_remise_negocie=@remise, plafond_credit=@plafond
             WHERE id=@id
            """;
        await using var cmd = new MySqlCommand(sql, cnx);
        RemplirParametres(cmd, c);
        cmd.Parameters.AddWithValue("@id", c.Id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task SupprimerAsync(int id)
    {
        await using var cnx = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM clients WHERE id = @id", cnx);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void RemplirParametres(MySqlCommand cmd, Client c)
    {
        bool estPro = c is ClientProfessionnel;
        var part = c as ClientParticulier;
        var pro = c as ClientProfessionnel;

        cmd.Parameters.AddWithValue("@type", estPro ? "PROFESSIONNEL" : "PARTICULIER");
        cmd.Parameters.AddWithValue("@nom", c.Nom);
        cmd.Parameters.AddWithValue("@prenom", (object?)part?.Prenom ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@rs", (object?)pro?.RaisonSociale ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@niu", (object?)pro?.NumeroContribuable ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@tel", c.Telephone);
        cmd.Parameters.AddWithValue("@wa", (object?)c.WhatsApp ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@email", (object?)c.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@rue", c.Adresse.Rue);
        cmd.Parameters.AddWithValue("@quartier", c.Adresse.Quartier);
        cmd.Parameters.AddWithValue("@ville", c.Adresse.Ville);
        cmd.Parameters.AddWithValue("@repere", (object?)c.Adresse.Repere ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@pref", (object?)c.PreferencesLavage ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@pts", part?.PointsFidelite ?? 0);
        cmd.Parameters.AddWithValue("@remise", pro?.TauxRemiseNegocie ?? 0m);
        cmd.Parameters.AddWithValue("@plafond", pro?.PlafondCredit ?? 0m);
        cmd.Parameters.AddWithValue("@date", c.DateInscription);
    }

    private static Client Mapper(MySqlDataReader r)
    {
        var type = r.GetString("type_client");
        var adresse = new Adresse(
            r.GetString("rue"),
            r.GetString("quartier"),
            r.GetString("ville"),
            r.IsDBNull(r.GetOrdinal("repere")) ? null : r.GetString("repere"));

        if (type == "PROFESSIONNEL")
        {
            return new ClientProfessionnel
            {
                Id = r.GetInt32("id"),
                Nom = r.GetString("nom"),
                RaisonSociale = r.IsDBNull(r.GetOrdinal("raison_sociale")) ? r.GetString("nom") : r.GetString("raison_sociale"),
                NumeroContribuable = r.IsDBNull(r.GetOrdinal("niu")) ? "NIU-NON-RENSEIGNE" : r.GetString("niu"),
                Telephone = r.GetString("telephone"),
                WhatsApp = r.IsDBNull(r.GetOrdinal("whatsapp")) ? null : r.GetString("whatsapp"),
                Email = r.IsDBNull(r.GetOrdinal("email")) ? null : r.GetString("email"),
                Adresse = adresse,
                PreferencesLavage = r.IsDBNull(r.GetOrdinal("preferences_lavage")) ? null : r.GetString("preferences_lavage"),
                TauxRemiseNegocie = r.GetDecimal("taux_remise_negocie"),
                PlafondCredit = r.GetDecimal("plafond_credit"),
                DateInscription = r.GetDateTime("date_inscription")
            };
        }

        return new ClientParticulier
        {
            Id = r.GetInt32("id"),
            Nom = r.GetString("nom"),
            Prenom = r.IsDBNull(r.GetOrdinal("prenom")) ? "-" : r.GetString("prenom"),
            Telephone = r.GetString("telephone"),
            WhatsApp = r.IsDBNull(r.GetOrdinal("whatsapp")) ? null : r.GetString("whatsapp"),
            Email = r.IsDBNull(r.GetOrdinal("email")) ? null : r.GetString("email"),
            Adresse = adresse,
            PreferencesLavage = r.IsDBNull(r.GetOrdinal("preferences_lavage")) ? null : r.GetString("preferences_lavage"),
            PointsFidelite = r.GetInt32("points_fidelite"),
            DateInscription = r.GetDateTime("date_inscription")
        };
    }
}
