using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Persistence;

public sealed class EmployeActiviteMySqlProvider(MySqlConnectionFactory connections) : IEmployeActiviteProvider
{
    public async Task<bool> EstLivreurActifAsync(int employeId)
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("SELECT 1 FROM employes WHERE id = @id AND role = 'LIVREUR' AND est_actif = 1 LIMIT 1", connection);
        command.Parameters.AddWithValue("@id", employeId);
        return await command.ExecuteScalarAsync().ConfigureAwait(false) is not null;
    }
}

public sealed class LivraisonViewDataMySqlProvider(MySqlConnectionFactory connections) : ILivraisonViewDataProvider
{
    public async Task<IReadOnlyList<LivreurActif>> ListerLivreursActifsAsync()
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("""
            SELECT id, CONCAT_WS(' ', prenom, nom) AS nom_complet
              FROM employes WHERE role = 'LIVREUR' AND est_actif = 1 ORDER BY nom, prenom, id
            """, connection);
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        var livreurs = new List<LivreurActif>();
        while (await reader.ReadAsync().ConfigureAwait(false))
            livreurs.Add(new LivreurActif(reader.GetInt32("id"), reader.GetString("nom_complet")));
        return livreurs;
    }

    public async Task<decimal?> ObtenirResteAPayerAsync(int commandeId)
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("""
            SELECT GREATEST(0, c.montant_total + c.frais_livraison - COALESCE(SUM(p.montant), 0)) AS reste
              FROM commandes c LEFT JOIN paiements p ON p.commande_id = c.id
             WHERE c.id = @id GROUP BY c.id, c.montant_total, c.frais_livraison
            """, connection);
        command.Parameters.AddWithValue("@id", commandeId);
        var result = await command.ExecuteScalarAsync().ConfigureAwait(false);
        return result is null or DBNull ? null : Convert.ToDecimal(result);
    }
}

public sealed class PhotoSearchCandidateMySqlProvider(MySqlConnectionFactory connections) : IPhotoSearchCandidateProvider
{
    public async Task<List<CandidatPhotoArticle>> ListerCandidatsActifsAsync()
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("""
            SELECT a.id AS article_id, c.numero, 
                   CASE WHEN cl.type_client = 'PROFESSIONNEL' THEN COALESCE(NULLIF(cl.raison_sociale, ''), cl.nom)
                        ELSE CONCAT_WS(' ', cl.prenom, cl.nom) END AS nom_client,
                   a.designation, c.statut, c.emplacement_cintre,
                   p.chemin_fichier, p.signature_locale, p.description_ia
              FROM articles_commande a
              JOIN commandes c ON c.id = a.commande_id
              JOIN clients cl ON cl.id = c.client_id
              JOIN photos_articles p ON p.id = (
                    SELECT MAX(px.id) FROM photos_articles px WHERE px.article_id = a.id
              )
             WHERE c.statut NOT IN ('LIVREE', 'ANNULEE')
             ORDER BY c.date_depot DESC, a.id DESC
            """, connection);
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        var candidats = new List<CandidatPhotoArticle>();
        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            candidats.Add(new CandidatPhotoArticle(
                reader.GetInt32("article_id"),
                reader.GetString("numero"),
                reader.GetString("nom_client"),
                reader.GetString("designation"),
                MySqlValueMappings.DepuisSql<StatutCommande>(reader.GetString("statut")),
                reader.IsDBNull("emplacement_cintre") ? null : reader.GetString("emplacement_cintre"),
                reader.GetString("chemin_fichier"),
                reader.GetString("signature_locale"),
                reader.IsDBNull("description_ia") ? null : reader.GetString("description_ia")));
        }
        return candidats;
    }
}

public sealed class LivraisonCommandeMySqlGateway(MySqlConnectionFactory connections) : ICommandeLivraisonGateway
{
    public async Task<EtatCommandeLivraison?> ObtenirEtatLivraisonAsync(int commandeId)
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        return await LireEtatAsync(connection, transaction: null, commandeId, lockForUpdate: false).ConfigureAwait(false);
    }

    public async Task DemarrerLivraisonAsync(Livraison mission)
    {
        if (mission.CommandeId is not int commandeId || mission.Statut != StatutLivraison.EnCours)
            throw new ArgumentException("Une mission de livraison en cours et liée à une commande est requise.", nameof(mission));
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync().ConfigureAwait(false);
        try
        {
            await using (var commande = new MySqlCommand("UPDATE commandes SET statut = 'EN_LIVRAISON' WHERE id = @id AND statut = 'PRETE'", connection, transaction))
            {
                commande.Parameters.AddWithValue("@id", commandeId);
                if (await commande.ExecuteNonQueryAsync().ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("La commande n'est plus prête; actualisez la tournée.");
            }
            await using (var livraison = new MySqlCommand("UPDATE livraisons SET statut = 'EN_COURS' WHERE id = @mission AND commande_id = @commande AND livreur_id = @livreur AND statut = 'PLANIFIEE'", connection, transaction))
            {
                livraison.Parameters.AddWithValue("@mission", mission.Id);
                livraison.Parameters.AddWithValue("@commande", commandeId);
                livraison.Parameters.AddWithValue("@livreur", mission.LivreurId);
                if (await livraison.ExecuteNonQueryAsync().ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("La mission n'est plus planifiée ou n'est pas assignée à ce livreur.");
            }
            await transaction.CommitAsync().ConfigureAwait(false);
        }
        catch
        {
            await transaction.RollbackAsync().ConfigureAwait(false);
            throw;
        }
    }

    public async Task<bool> ConfirmerLivraisonAsync(Livraison mission, DateTime dateEffective)
    {
        if (mission.CommandeId is not int commandeId || mission.Statut != StatutLivraison.Livree)
            throw new ArgumentException("Une mission livrée et liée à une commande est requise.", nameof(mission));
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync().ConfigureAwait(false);
        try
        {
            var etat = await LireEtatAsync(connection, transaction, commandeId, lockForUpdate: true).ConfigureAwait(false);
            if (etat is null || etat.Statut != StatutCommande.EnLivraison || !etat.PeutEtreLivree)
            {
                await transaction.RollbackAsync().ConfigureAwait(false);
                return false;
            }

            await using (var commande = new MySqlCommand("UPDATE commandes SET statut = 'LIVREE', date_retrait_effectif = @date WHERE id = @id AND statut = 'EN_LIVRAISON'", connection, transaction))
            {
                commande.Parameters.AddWithValue("@date", dateEffective);
                commande.Parameters.AddWithValue("@id", commandeId);
                if (await commande.ExecuteNonQueryAsync().ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("La commande a changé pendant la confirmation.");
            }
            await using (var livraison = new MySqlCommand("UPDATE livraisons SET statut = 'LIVREE', date_livraison_effective = @date, preuve_commentaire = @preuve WHERE id = @mission AND commande_id = @commande AND livreur_id = @livreur AND statut = 'EN_COURS'", connection, transaction))
            {
                livraison.Parameters.AddWithValue("@date", dateEffective);
                livraison.Parameters.AddWithValue("@preuve", (object?)mission.PreuveOuCommentaire ?? DBNull.Value);
                livraison.Parameters.AddWithValue("@mission", mission.Id);
                livraison.Parameters.AddWithValue("@commande", commandeId);
                livraison.Parameters.AddWithValue("@livreur", mission.LivreurId);
                if (await livraison.ExecuteNonQueryAsync().ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("La mission a changé pendant la confirmation.");
            }
            await transaction.CommitAsync().ConfigureAwait(false);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync().ConfigureAwait(false);
            throw;
        }
    }

    public async Task RemettrePreteAsync(Livraison mission)
    {
        if (mission.CommandeId is not int commandeId || mission.Statut != StatutLivraison.EchecClientAbsent)
            throw new ArgumentException("Une mission échouée et liée à une commande est requise.", nameof(mission));
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync().ConfigureAwait(false);
        try
        {
            await using (var commande = new MySqlCommand("UPDATE commandes SET statut = 'PRETE' WHERE id = @id AND statut = 'EN_LIVRAISON'", connection, transaction))
            {
                commande.Parameters.AddWithValue("@id", commandeId);
                if (await commande.ExecuteNonQueryAsync().ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("La commande n'est pas en cours de livraison; actualisez la tournée.");
            }
            await using (var livraison = new MySqlCommand("UPDATE livraisons SET statut = 'ECHEC_CLIENT_ABSENT', date_livraison_effective = @date, preuve_commentaire = @preuve WHERE id = @mission AND commande_id = @commande AND livreur_id = @livreur AND statut = 'EN_COURS'", connection, transaction))
            {
                livraison.Parameters.AddWithValue("@date", mission.DateLivraisonEffective!.Value);
                livraison.Parameters.AddWithValue("@preuve", mission.PreuveOuCommentaire!);
                livraison.Parameters.AddWithValue("@mission", mission.Id);
                livraison.Parameters.AddWithValue("@commande", commandeId);
                livraison.Parameters.AddWithValue("@livreur", mission.LivreurId);
                if (await livraison.ExecuteNonQueryAsync().ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("La mission n'est plus en cours ou n'est pas assignée à ce livreur.");
            }
            await transaction.CommitAsync().ConfigureAwait(false);
        }
        catch
        {
            await transaction.RollbackAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async Task<EtatCommandeLivraison?> LireEtatAsync(
        MySqlConnection connection,
        MySqlTransaction? transaction,
        int commandeId,
        bool lockForUpdate)
    {
        var sql = """
            SELECT c.id, c.numero, c.statut,
                   GREATEST(0, c.montant_total + c.frais_livraison - COALESCE(SUM(p.montant), 0)) AS reste,
                   cl.type_client, cl.plafond_credit
              FROM commandes c
              JOIN clients cl ON cl.id = c.client_id
              LEFT JOIN paiements p ON p.commande_id = c.id
             WHERE c.id = @id
             GROUP BY c.id, c.numero, c.statut, c.montant_total, c.frais_livraison, cl.type_client, cl.plafond_credit
            """ + (lockForUpdate ? " FOR UPDATE" : string.Empty);
        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@id", commandeId);
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        if (!await reader.ReadAsync().ConfigureAwait(false))
            return null;
        var solde = reader.GetDecimal("reste");
        var estProfessionnel = reader.GetString("type_client").Equals("PROFESSIONNEL", StringComparison.OrdinalIgnoreCase);
        var plafond = reader.GetDecimal("plafond_credit");
        return new EtatCommandeLivraison(
            reader.GetInt32("id"),
            reader.GetString("numero"),
            MySqlValueMappings.DepuisSql<StatutCommande>(reader.GetString("statut")),
            solde,
            estProfessionnel,
            estProfessionnel && plafond > 0 && solde <= plafond);
    }
}

public sealed class AuditMySqlSink(MySqlConnectionFactory connections) : ILivraisonAuditSink, INayaAuditSink
{
    public async Task EnregistrerAsync(int employeId, string typeAction, string details)
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await EnregistrerAsync(connection, transaction: null, employeId, typeAction, details).ConfigureAwait(false);
    }

    internal static async Task EnregistrerAsync(MySqlConnection connection, MySqlTransaction? transaction, int? employeId, string typeAction, string details)
    {
        await using var command = new MySqlCommand("""
            INSERT INTO journal_audit (employe_id, nom_poste, type_action, details)
            VALUES (@employe_id, @poste, @type, @details)
            """, connection, transaction);
        command.Parameters.AddWithValue("@employe_id", employeId is null ? DBNull.Value : employeId.Value);
        command.Parameters.AddWithValue("@poste", Environment.MachineName.Length <= 100 ? Environment.MachineName : Environment.MachineName[..100]);
        command.Parameters.AddWithValue("@type", typeAction.Length <= 50 ? typeAction : typeAction[..50]);
        command.Parameters.AddWithValue("@details", details);
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }
}
