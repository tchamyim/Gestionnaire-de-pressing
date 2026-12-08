using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Persistence;

public sealed class LivraisonMySqlRepository(MySqlConnectionFactory connections) : IRepository<Livraison>
{
    private const string Colonnes = "id, commande_id, client_id, livreur_id, type_mission, rue, quartier, ville, repere, date_livraison_prevue, creneau_horaire, statut, date_livraison_effective, preuve_commentaire";

    public async Task<Livraison?> ObtenirParIdAsync(int id)
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand($"SELECT {Colonnes} FROM livraisons WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        return await reader.ReadAsync().ConfigureAwait(false) ? MySqlValueMappings.LireLivraison(reader) : null;
    }

    public async Task<List<Livraison>> ListerToutAsync()
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand($"SELECT {Colonnes} FROM livraisons ORDER BY date_livraison_prevue, creneau_horaire, id", connection);
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        var resultats = new List<Livraison>();
        while (await reader.ReadAsync().ConfigureAwait(false))
            resultats.Add(MySqlValueMappings.LireLivraison(reader));
        return resultats;
    }

    public async Task<int> AjouterAsync(Livraison mission)
    {
        ArgumentNullException.ThrowIfNull(mission);
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("""
            INSERT INTO livraisons
                (commande_id, client_id, livreur_id, type_mission, rue, quartier, ville, repere,
                 date_livraison_prevue, creneau_horaire, statut, date_livraison_effective, preuve_commentaire)
            VALUES
                (@commande_id, @client_id, @livreur_id, @type_mission, @rue, @quartier, @ville, @repere,
                 @date_prevue, @creneau, @statut, @date_effective, @preuve);
            SELECT LAST_INSERT_ID();
            """, connection);
        AjouterParametres(command, mission);
        mission.Id = Convert.ToInt32(await command.ExecuteScalarAsync().ConfigureAwait(false));
        return mission.Id;
    }

    public async Task MettreAJourAsync(Livraison mission)
    {
        ArgumentNullException.ThrowIfNull(mission);
        if (mission.Id <= 0)
            throw new ArgumentOutOfRangeException(nameof(mission), "La mission doit déjà être persistée.");
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("""
            UPDATE livraisons
               SET commande_id = @commande_id, client_id = @client_id, livreur_id = @livreur_id,
                   type_mission = @type_mission, rue = @rue, quartier = @quartier, ville = @ville,
                   repere = @repere, date_livraison_prevue = @date_prevue, creneau_horaire = @creneau,
                   statut = @statut, date_livraison_effective = @date_effective, preuve_commentaire = @preuve
             WHERE id = @id
            """, connection);
        AjouterParametres(command, mission);
        command.Parameters.AddWithValue("@id", mission.Id);
        if (await command.ExecuteNonQueryAsync().ConfigureAwait(false) != 1)
            throw new InvalidOperationException($"La mission #{mission.Id} n'existe plus.");
    }

    public async Task SupprimerAsync(int id)
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("DELETE FROM livraisons WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    private static void AjouterParametres(MySqlCommand command, Livraison mission)
    {
        command.Parameters.AddWithValue("@commande_id", mission.CommandeId is null ? DBNull.Value : mission.CommandeId.Value);
        command.Parameters.AddWithValue("@client_id", mission.ClientId);
        command.Parameters.AddWithValue("@livreur_id", mission.LivreurId);
        command.Parameters.AddWithValue("@type_mission", MySqlValueMappings.VersSql(mission.TypeMission));
        command.Parameters.AddWithValue("@rue", mission.AdresseLivraison.Rue ?? string.Empty);
        command.Parameters.AddWithValue("@quartier", mission.AdresseLivraison.Quartier);
        command.Parameters.AddWithValue("@ville", mission.AdresseLivraison.Ville);
        command.Parameters.AddWithValue("@repere", (object?)mission.AdresseLivraison.Repere ?? DBNull.Value);
        command.Parameters.AddWithValue("@date_prevue", mission.DateLivraisonPrevue.Date);
        command.Parameters.AddWithValue("@creneau", mission.CreneauHoraire);
        command.Parameters.AddWithValue("@statut", MySqlValueMappings.VersSql(mission.Statut));
        command.Parameters.AddWithValue("@date_effective", mission.DateLivraisonEffective is null ? DBNull.Value : mission.DateLivraisonEffective.Value);
        command.Parameters.AddWithValue("@preuve", (object?)mission.PreuveOuCommentaire ?? DBNull.Value);
    }
}
