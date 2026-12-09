using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

/// <summary>Persistance complète des commandes + articles_commande, nom client et paiements cumulés.</summary>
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
        Commande? commande = null;
        await using (var reader = await cmd.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
                commande = Mapper(reader);
        }

        if (commande is not null)
            commande.Articles = await ChargerArticlesAsync(conn, commande.Id);

        return commande;
    }

    public async Task<List<Commande>> ListerToutAsync()
    {
        var liste = new List<Commande>();
        await using var conn = await factory.OuvrirConnexionAsync();
        await using (var cmd = new MySqlCommand(SelectCommande + " ORDER BY c.date_retrait_prevue, c.date_depot DESC;", conn))
        await using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                liste.Add(Mapper(reader));
        }

        if (liste.Count > 0)
        {
            var parCommande = await ChargerTousLesArticlesAsync(conn);
            foreach (var c in liste)
            {
                if (parCommande.TryGetValue(c.Id, out var arts))
                    c.Articles = arts;
            }
        }

        return liste;
    }

    public async Task<int> AjouterAsync(Commande entite)
    {
        const string sqlCommande = """
            INSERT INTO commandes (numero, client_id, employe_createur_id, date_depot, date_retrait_prevue,
                date_retrait_effectif, est_express, mode_restitution, frais_livraison, emplacement_cintre,
                statut, taux_remise_applique, montant_total, signature_qr_hmac)
            VALUES (@numero, @client, @employe, @depot, @retrait, @effectif, @express, @mode, @frais,
                @cintre, @statut, @remise, @montant, @signature);
            SELECT LAST_INSERT_ID();
            """;

        const string sqlArticle = """
            INSERT INTO articles_commande (commande_id, categorie, code, designation, traitement, couleur, matiere,
                quantite, poids_kg, prix_unitaire_ou_kg, coefficient_delicat, observations, montant_ligne)
            VALUES (@cmdId, @cat, @code, @desig, @trait, @couleur, @matiere,
                @qte, @poids, @prix, @coef, @obs, @montant);
            SELECT LAST_INSERT_ID();
            """;

        await using var conn = await factory.OuvrirConnexionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            int id;
            await using (var cmd = new MySqlCommand(sqlCommande, conn, tx))
            {
                AjouterParametres(cmd, entite);
                id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                entite.Id = id;
            }

            foreach (var art in entite.Articles)
            {
                art.CommandeId = id;
                await using var cmdArt = new MySqlCommand(sqlArticle, conn, tx);
                cmdArt.Parameters.AddWithValue("@cmdId", id);
                cmdArt.Parameters.AddWithValue("@cat", art.Categorie.ToString().ToUpperInvariant());
                cmdArt.Parameters.AddWithValue("@code", art.Code);
                cmdArt.Parameters.AddWithValue("@desig", art.Designation);
                cmdArt.Parameters.AddWithValue("@trait", TraitementVersSql(art.Traitement));
                cmdArt.Parameters.AddWithValue("@couleur", (object?)art.Couleur ?? DBNull.Value);

                switch (art)
                {
                    case TextileDelicat del:
                        cmdArt.Parameters.AddWithValue("@matiere", del.Matiere);
                        cmdArt.Parameters.AddWithValue("@qte", del.Quantite);
                        cmdArt.Parameters.AddWithValue("@poids", 0m);
                        cmdArt.Parameters.AddWithValue("@prix", del.PrixBase);
                        cmdArt.Parameters.AddWithValue("@coef", del.CoefficientDelicat);
                        break;
                    case LingeMaison maison:
                        cmdArt.Parameters.AddWithValue("@matiere", DBNull.Value);
                        cmdArt.Parameters.AddWithValue("@qte", 1);
                        cmdArt.Parameters.AddWithValue("@poids", maison.PoidsKg);
                        cmdArt.Parameters.AddWithValue("@prix", maison.PrixAuKg);
                        cmdArt.Parameters.AddWithValue("@coef", 1.00m);
                        break;
                    case VetementCourant courant:
                        cmdArt.Parameters.AddWithValue("@matiere", DBNull.Value);
                        cmdArt.Parameters.AddWithValue("@qte", courant.Quantite);
                        cmdArt.Parameters.AddWithValue("@poids", 0m);
                        cmdArt.Parameters.AddWithValue("@prix", courant.PrixUnitaire);
                        cmdArt.Parameters.AddWithValue("@coef", 1.00m);
                        break;
                    default:
                        cmdArt.Parameters.AddWithValue("@matiere", DBNull.Value);
                        cmdArt.Parameters.AddWithValue("@qte", 1);
                        cmdArt.Parameters.AddWithValue("@poids", 0m);
                        cmdArt.Parameters.AddWithValue("@prix", art.CalculerMontant());
                        cmdArt.Parameters.AddWithValue("@coef", 1.00m);
                        break;
                }

                cmdArt.Parameters.AddWithValue("@obs", (object?)art.Observations ?? DBNull.Value);
                cmdArt.Parameters.AddWithValue("@montant", art.CalculerMontant());
                art.Id = Convert.ToInt32(await cmdArt.ExecuteScalarAsync());
            }

            await tx.CommitAsync();
            return id;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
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

    private static async Task<List<ArticlePressing>> ChargerArticlesAsync(MySqlConnection conn, int commandeId)
    {
        var liste = new List<ArticlePressing>();
        await using var cmd = new MySqlCommand("SELECT * FROM articles_commande WHERE commande_id = @id ORDER BY id;", conn);
        cmd.Parameters.AddWithValue("@id", commandeId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            liste.Add(MapperArticle(r));
        return liste;
    }

    private static async Task<Dictionary<int, List<ArticlePressing>>> ChargerTousLesArticlesAsync(MySqlConnection conn)
    {
        var map = new Dictionary<int, List<ArticlePressing>>();
        await using var cmd = new MySqlCommand("SELECT * FROM articles_commande ORDER BY commande_id, id;", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            var art = MapperArticle(r);
            if (!map.TryGetValue(art.CommandeId, out var list))
            {
                list = [];
                map[art.CommandeId] = list;
            }
            list.Add(art);
        }
        return map;
    }

    private static ArticlePressing MapperArticle(MySqlDataReader r)
    {
        var cat = r.GetString("categorie");
        var id = r.GetInt32("id");
        var commandeId = r.GetInt32("commande_id");
        var code = r.GetString("code");
        var designation = r.GetString("designation");
        var traitement = ParseSql<TypeTraitement>(r.GetString("traitement"));
        var couleur = r.IsDBNull(r.GetOrdinal("couleur")) ? null : r.GetString("couleur");
        var observations = r.IsDBNull(r.GetOrdinal("observations")) ? null : r.GetString("observations");
        var prix = Math.Max(1m, r.GetDecimal("prix_unitaire_ou_kg"));

        if (cat == "DELICAT")
        {
            return new TextileDelicat
            {
                Id = id,
                CommandeId = commandeId,
                Code = code,
                Designation = designation,
                Traitement = traitement,
                Couleur = couleur,
                Observations = observations,
                Quantite = Math.Max(1, r.GetInt32("quantite")),
                PrixBase = prix,
                CoefficientDelicat = Math.Max(0.1m, r.GetDecimal("coefficient_delicat")),
                Matiere = r.IsDBNull(r.GetOrdinal("matiere")) ? "Textile délicat" : r.GetString("matiere")
            };
        }

        if (cat == "MAISON")
        {
            return new LingeMaison
            {
                Id = id,
                CommandeId = commandeId,
                Code = code,
                Designation = designation,
                Traitement = traitement,
                Couleur = couleur,
                Observations = observations,
                PoidsKg = Math.Max(0.1m, r.GetDecimal("poids_kg")),
                PrixAuKg = prix
            };
        }

        return new VetementCourant
        {
            Id = id,
            CommandeId = commandeId,
            Code = code,
            Designation = designation,
            Traitement = traitement,
            Couleur = couleur,
            Observations = observations,
            Quantite = Math.Max(1, r.GetInt32("quantite")),
            PrixUnitaire = prix
        };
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
            Id = r.GetInt32("id"),
            Numero = r.GetString("numero"),
            ClientId = r.GetInt32("client_id"),
            EmployeCreateurId = r.GetInt32("employe_createur_id"),
            DateDepot = r.GetDateTime("date_depot"),
            DateRetraitPrevue = r.GetDateTime("date_retrait_prevue"),
            DateRetraitEffective = r.IsDBNull(r.GetOrdinal("date_retrait_effectif")) ? null : r.GetDateTime("date_retrait_effectif"),
            EstExpress = r.GetBoolean("est_express"),
            ModeRestitution = r.GetString("mode_restitution") == "LIVRAISON" ? ModeRestitution.Livraison : ModeRestitution.Comptoir,
            FraisLivraison = r.GetDecimal("frais_livraison"),
            TauxRemiseApplique = r.GetDecimal("taux_remise_applique"),
            MontantTotal = r.GetDecimal("montant_total"),
            SignatureQrHmac = r.GetString("signature_qr_hmac"),
            NomClient = r.IsDBNull(r.GetOrdinal("nom_client")) ? string.Empty : r.GetString("nom_client")
        };
        commande.RestaurerDonneesPersistantes(
            ParseSql<StatutCommande>(r.GetString("statut")),
            r.IsDBNull(r.GetOrdinal("emplacement_cintre")) ? null : r.GetString("emplacement_cintre"),
            r.GetDecimal("montant_paye"));
        return commande;
    }

    private static string TraitementVersSql(TypeTraitement traitement) => traitement switch
    {
        TypeTraitement.LavageSimple => "LAVAGE_SIMPLE",
        TypeTraitement.LavageRepassage => "LAVAGE_REPASSAGE",
        TypeTraitement.NettoyageASec => "NETTOYAGE_A_SEC",
        TypeTraitement.Blanchiment => "BLANCHIMENT",
        TypeTraitement.RepassageSeul => "REPASSAGE_SEUL",
        TypeTraitement.DetachageSpecial => "DETACHAGE_SPECIAL",
        _ => "LAVAGE_REPASSAGE"
    };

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
