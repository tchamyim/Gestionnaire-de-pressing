using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

/// <summary>Persistance des commandes du flux atelier, avec nom client et paiements cumulés.</summary>
public sealed class CommandeRepositoryMySql(MySqlConnectionFactory factory) : IRepository<Commande>
{
    private const string SelectCommande = """
        SELECT c.*, CONCAT_WS(' ', cl.prenom, COALESCE(cl.raison_sociale, cl.nom)) AS nom_client,
               COALESCE((SELECT SUM(p.montant) FROM paiements p WHERE p.commande_id = c.id), 0) AS montant_paye
        FROM commandes c
        LEFT JOIN clients cl ON cl.id = c.client_id
        """;

    public async Task<Commande?> ObtenirParIdAsync(int id)
    {
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(SelectCommande + " WHERE c.id = @id LIMIT 1;", conn);
        cmd.Parameters.AddWithValue("@id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Mapper(reader) : null;
    }

    public async Task<List<Commande>> ListerToutAsync()
    {
        var liste = new List<Commande>();
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(SelectCommande + " ORDER BY c.date_retrait_prevue, c.date_depot DESC;", conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync()) liste.Add(Mapper(reader));
        return liste;
    }

    public async Task<int> AjouterAsync(Commande entite)
    {
        const string sql = """
            INSERT INTO commandes (numero, client_id, employe_createur_id, date_depot, date_retrait_prevue,
                date_retrait_effectif, est_express, mode_restitution, frais_livraison, emplacement_cintre,
                statut, taux_remise_applique, montant_total, signature_qr_hmac)
            VALUES (@numero, @client, @employe, @depot, @retrait, @effectif, @express, @mode, @frais,
                @cintre, @statut, @remise, @montant, @signature);
            SELECT LAST_INSERT_ID();
            """;
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        AjouterParametres(cmd, entite);
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        entite.Id = id;
        return id;
    }

    public async Task MettreAJourAsync(Commande entite)
    {
        const string sql = """
            UPDATE commandes SET statut=@statut, emplacement_cintre=@cintre,
                date_retrait_effectif=@effectif, mode_restitution=@mode, montant_total=@montant,
                date_retrait_prevue=@retrait, est_express=@express, frais_livraison=@frais
            WHERE id=@id;
            """;
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@statut", ToSql(entite.Statut));
        cmd.Parameters.AddWithValue("@cintre", (object?)entite.EmplacementCintre ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@effectif", (object?)entite.DateRetraitEffective ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@mode", entite.ModeRestitution == ModeRestitution.Livraison ? "LIVRAISON" : "COMPTOIR");
        cmd.Parameters.AddWithValue("@montant", entite.MontantTotal);
        cmd.Parameters.AddWithValue("@retrait", entite.DateRetraitPrevue);
        cmd.Parameters.AddWithValue("@express", entite.EstExpress);
        cmd.Parameters.AddWithValue("@frais", entite.FraisLivraison);
        cmd.Parameters.AddWithValue("@id", entite.Id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task SupprimerAsync(int id)
    {
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("DELETE FROM commandes WHERE id=@id;", conn);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void AjouterParametres(MySqlCommand cmd, Commande c)
    {
        cmd.Parameters.AddWithValue("@numero", c.Numero);
        cmd.Parameters.AddWithValue("@client", c.ClientId);
        cmd.Parameters.AddWithValue("@employe", c.EmployeCreateurId);
        cmd.Parameters.AddWithValue("@depot", c.DateDepot);
        cmd.Parameters.AddWithValue("@retrait", c.DateRetraitPrevue);
        cmd.Parameters.AddWithValue("@effectif", (object?)c.DateRetraitEffective ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@express", c.EstExpress);
        cmd.Parameters.AddWithValue("@mode", c.ModeRestitution == ModeRestitution.Livraison ? "LIVRAISON" : "COMPTOIR");
        cmd.Parameters.AddWithValue("@frais", c.FraisLivraison);
        cmd.Parameters.AddWithValue("@cintre", (object?)c.EmplacementCintre ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@statut", ToSql(c.Statut));
        cmd.Parameters.AddWithValue("@remise", c.TauxRemiseApplique);
        cmd.Parameters.AddWithValue("@montant", c.MontantTotal);
        cmd.Parameters.AddWithValue("@signature", c.SignatureQrHmac);
    }

    private static Commande Mapper(MySqlDataReader r)
    {
        var commande = new Commande
        {
            Id = r.GetInt32("id"), Numero = r.GetString("numero"), ClientId = r.GetInt32("client_id"),
            EmployeCreateurId = r.GetInt32("employe_createur_id"), DateDepot = r.GetDateTime("date_depot"),
            DateRetraitPrevue = r.GetDateTime("date_retrait_prevue"),
            DateRetraitEffective = r.IsDBNull(r.GetOrdinal("date_retrait_effectif")) ? null : r.GetDateTime("date_retrait_effectif"),
            EstExpress = r.GetBoolean("est_express"),
            ModeRestitution = r.GetString("mode_restitution") == "LIVRAISON" ? ModeRestitution.Livraison : ModeRestitution.Comptoir,
            FraisLivraison = r.GetDecimal("frais_livraison"), TauxRemiseApplique = r.GetDecimal("taux_remise_applique"),
            MontantTotal = r.GetDecimal("montant_total"), SignatureQrHmac = r.GetString("signature_qr_hmac"),
            NomClient = r.IsDBNull(r.GetOrdinal("nom_client")) ? string.Empty : r.GetString("nom_client")
        };
        commande.RestaurerDonneesPersistantes(ParseSql<StatutCommande>(r.GetString("statut")),
            r.IsDBNull(r.GetOrdinal("emplacement_cintre")) ? null : r.GetString("emplacement_cintre"),
            r.GetDecimal("montant_paye"));
        return commande;
    }

    private static string ToSql(StatutCommande statut) => statut switch
    {
        StatutCommande.EnLavage => "EN_LAVAGE",
        StatutCommande.EnBlanchiment => "EN_BLANCHIMENT",
        StatutCommande.EnSechage => "EN_SECHAGE",
        StatutCommande.EnRepassage => "EN_REPASSAGE",
        StatutCommande.ControleQualite => "CONTROLE_QUALITE",
        StatutCommande.EnLivraison => "EN_LIVRAISON",
        StatutCommande.Annulee => "ANNULEE",
        _ => statut.ToString().ToUpperInvariant()
    };

    internal static T ParseSql<T>(string value) where T : struct, Enum
        => Enum.Parse<T>(value.Replace("_", string.Empty, StringComparison.Ordinal), ignoreCase: true);
}
