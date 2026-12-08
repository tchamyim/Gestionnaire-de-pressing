using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

/// <summary>Met à jour le stock et crée sa trace dans une transaction MySQL unique.</summary>
public sealed class MouvementConsommableRepositoryMySql(MySqlConnectionFactory factory) : IMouvementsConsommablesRepository
{
    public async Task<decimal> EnregistrerMouvementAsync(MouvementConsommable mouvement)
    {
        if (mouvement.Quantite <= 0) throw new ArgumentOutOfRangeException(nameof(mouvement));
        await using var conn = await factory.OuvrirConnexionAsync();
        await using var transaction = await conn.BeginTransactionAsync();
        var delta = mouvement.Type == TypeMouvementConsommable.Entree ? mouvement.Quantite : -mouvement.Quantite;
        const string update = "UPDATE consommables SET quantite_stock=quantite_stock + @delta WHERE id=@id AND quantite_stock + @delta >= 0;";
        await using (var cmd = new MySqlCommand(update, conn, transaction))
        {
            cmd.Parameters.AddWithValue("@delta", delta); cmd.Parameters.AddWithValue("@id", mouvement.ConsommableId);
            if (await cmd.ExecuteNonQueryAsync() == 0)
            {
                await using var lecture = new MySqlCommand("SELECT nom, quantite_stock FROM consommables WHERE id=@id;", conn, transaction);
                lecture.Parameters.AddWithValue("@id", mouvement.ConsommableId);
                await using var r = await lecture.ExecuteReaderAsync();
                if (!await r.ReadAsync()) throw new KeyNotFoundException($"Consommable #{mouvement.ConsommableId} introuvable.");
                var nom = r.GetString("nom"); var disponible = r.GetDecimal("quantite_stock");
                await r.CloseAsync();
                throw new StockInsuffisantException(nom, disponible, mouvement.Quantite);
            }
        }
        const string insert = """
            INSERT INTO mouvements_consommables (consommable_id,employe_id,type_mouvement,quantite,date_mouvement,motif)
            VALUES (@consommable,@employe,@type,@quantite,@date,@motif);
            """;
        await using (var cmd = new MySqlCommand(insert, conn, transaction))
        {
            cmd.Parameters.AddWithValue("@consommable", mouvement.ConsommableId); cmd.Parameters.AddWithValue("@employe", mouvement.EmployeId);
            cmd.Parameters.AddWithValue("@type", mouvement.Type == TypeMouvementConsommable.Entree ? "ENTREE" : "SORTIE");
            cmd.Parameters.AddWithValue("@quantite", mouvement.Quantite); cmd.Parameters.AddWithValue("@date", mouvement.DateMouvement); cmd.Parameters.AddWithValue("@motif", mouvement.Motif);
            await cmd.ExecuteNonQueryAsync();
        }
        await using var select = new MySqlCommand("SELECT quantite_stock FROM consommables WHERE id=@id;", conn, transaction);
        select.Parameters.AddWithValue("@id", mouvement.ConsommableId);
        var stock = Convert.ToDecimal(await select.ExecuteScalarAsync());
        await transaction.CommitAsync();
        return stock;
    }

    public async Task<List<MouvementConsommable>> ListerToutAsync()
    {
        const string sql = "SELECT id,consommable_id,employe_id,type_mouvement,quantite,date_mouvement,motif FROM mouvements_consommables ORDER BY date_mouvement DESC;";
        var list = new List<MouvementConsommable>(); await using var conn = await factory.OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand(sql, conn); await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(new MouvementConsommable(r.GetInt32("id"), r.GetInt32("consommable_id"), r.GetInt32("employe_id"),
            r.GetString("type_mouvement") == "ENTREE" ? TypeMouvementConsommable.Entree : TypeMouvementConsommable.Sortie,
            r.GetDecimal("quantite"), r.GetDateTime("date_mouvement"), r.GetString("motif")));
        return list;
    }
}
