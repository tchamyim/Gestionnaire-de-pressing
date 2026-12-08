using System.Net.Mail;
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Infrastructure.Persistence;
using MySqlConnector;

namespace FreshCare.Infrastructure.IA;

/// <summary>Actions Naya en lecture seule, sauf l'envoi de notification prêt expressément confirmé.</summary>
public sealed class NayaMySqlActionExecutor(MySqlConnectionFactory connections, INotificateurEmail email) : INayaActionExecutor
{
    private static readonly HashSet<RoleEmploye> RolesAutorises = [RoleEmploye.Admin, RoleEmploye.Reception, RoleEmploye.Atelier];

    public async Task<string> ExecuterAsync(int employeId, IntentionVocale intention)
    {
        ArgumentNullException.ThrowIfNull(intention);
        await VerifierRoleAsync(employeId).ConfigureAwait(false);
        return intention.Action switch
        {
            "VERIFIER_COMMANDE" => await VerifierCommandeAsync(intention).ConfigureAwait(false),
            "ENVOYER_MAIL_PRETE" => await EnvoyerNotificationAsync(intention).ConfigureAwait(false),
            "STATS_RETARDS" => await LireRetardsAsync().ConfigureAwait(false),
            "CA_JOUR" => await LireChiffreAffairesAsync().ConfigureAwait(false),
            _ => throw new AccesRefuseException(RoleEmploye.Admin, "action Naya inconnue")
        };
    }

    private async Task VerifierRoleAsync(int employeId)
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("SELECT role FROM employes WHERE id = @id AND est_actif = 1", connection);
        command.Parameters.AddWithValue("@id", employeId);
        var result = await command.ExecuteScalarAsync().ConfigureAwait(false);
        if (result is null or DBNull)
            throw new AccesRefuseException(RoleEmploye.Livreur, "action Naya sur un compte inactif");
        var role = MySqlValueMappings.DepuisSql<RoleEmploye>(Convert.ToString(result)!);
        if (!RolesAutorises.Contains(role))
            throw new AccesRefuseException(role, "action Naya");
    }

    private async Task<string> VerifierCommandeAsync(IntentionVocale intention)
    {
        var commande = await ChercherCommandeAsync(intention).ConfigureAwait(false);
        return $"{commande.Numero}: {LibelleStatut(commande.Statut)}, client {commande.Client}. Solde : {commande.ResteAPayer:N0} FCFA.";
    }

    private async Task<string> EnvoyerNotificationAsync(IntentionVocale intention)
    {
        var commande = await ChercherCommandeAsync(intention).ConfigureAwait(false);
        if (commande.Statut != StatutCommande.Prete)
            throw new InvalidOperationException($"La commande {commande.Numero} n'est pas prête; aucun e-mail n'a été envoyé.");
        if (string.IsNullOrWhiteSpace(commande.Email))
            throw new InvalidOperationException($"Aucune adresse e-mail n'est enregistrée pour {commande.Client}.");
        await email.EnvoyerNotificationPreteAsync(commande.Email, commande.Numero, commande.Client, commande.Cintre).ConfigureAwait(false);
        return $"E-mail envoyé à {commande.Client} pour la commande {commande.Numero}.";
    }

    private async Task<CommandeNaya> ChercherCommandeAsync(IntentionVocale intention)
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        const string select = """
            SELECT c.id, c.numero, c.statut, c.emplacement_cintre,
                   GREATEST(0, c.montant_total + c.frais_livraison - COALESCE(SUM(p.montant), 0)) AS reste,
                   CASE WHEN cl.type_client = 'PROFESSIONNEL' THEN COALESCE(NULLIF(cl.raison_sociale, ''), cl.nom)
                        ELSE CONCAT_WS(' ', cl.prenom, cl.nom) END AS nom_client,
                   cl.email
              FROM commandes c JOIN clients cl ON cl.id = c.client_id
              LEFT JOIN paiements p ON p.commande_id = c.id
             WHERE 
            """;
        var condition = !string.IsNullOrWhiteSpace(intention.NumeroCommande)
            ? "c.numero = @reference"
            : "(LOWER(TRIM(CONCAT_WS(' ', cl.prenom, cl.nom))) = LOWER(TRIM(@reference)) OR LOWER(TRIM(cl.raison_sociale)) = LOWER(TRIM(@reference)))";
        await using var command = new MySqlCommand(select + condition + " GROUP BY c.id, c.numero, c.statut, c.emplacement_cintre, c.montant_total, c.frais_livraison, cl.type_client, cl.raison_sociale, cl.nom, cl.prenom, cl.email LIMIT 2", connection);
        command.Parameters.AddWithValue("@reference", intention.NumeroCommande ?? intention.NomClient ?? string.Empty);
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        if (!await reader.ReadAsync().ConfigureAwait(false))
            throw new InvalidOperationException("Aucune commande ne correspond à la référence indiquée.");
        var commandeTrouvee = new CommandeNaya(
            reader.GetString("numero"),
            MySqlValueMappings.DepuisSql<StatutCommande>(reader.GetString("statut")),
            reader.GetString("nom_client"),
            reader.IsDBNull("email") ? null : reader.GetString("email"),
            reader.IsDBNull("emplacement_cintre") ? null : reader.GetString("emplacement_cintre"),
            reader.GetDecimal("reste"));
        if (await reader.ReadAsync().ConfigureAwait(false))
            throw new InvalidOperationException("Plusieurs commandes correspondent à ce nom; utilisez le numéro de ticket.");
        return commandeTrouvee;
    }

    private async Task<string> LireRetardsAsync()
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("""
            SELECT COUNT(*) FROM commandes
             WHERE date_retrait_prevue < NOW() AND statut NOT IN ('LIVREE', 'ANNULEE')
            """, connection);
        var count = Convert.ToInt32(await command.ExecuteScalarAsync().ConfigureAwait(false));
        return count == 0 ? "Aucune commande n'est actuellement en retard." : $"{count} commande(s) sont en retard.";
    }

    private async Task<string> LireChiffreAffairesAsync()
    {
        await using var connection = await connections.OpenConnectionAsync().ConfigureAwait(false);
        await using var command = new MySqlCommand("""
            SELECT COALESCE(SUM(montant_total + frais_livraison), 0)
              FROM commandes WHERE date_depot >= CURDATE() AND date_depot < CURDATE() + INTERVAL 1 DAY
                AND statut <> 'ANNULEE'
            """, connection);
        var chiffre = Convert.ToDecimal(await command.ExecuteScalarAsync().ConfigureAwait(false));
        return $"Le chiffre d'affaires déposé aujourd'hui est de {chiffre:N0} FCFA.";
    }

    private static string LibelleStatut(StatutCommande statut) => statut switch
    {
        StatutCommande.Deposee => "déposée",
        StatutCommande.EnLavage => "en lavage",
        StatutCommande.EnBlanchiment => "en blanchiment",
        StatutCommande.EnSechage => "en séchage",
        StatutCommande.EnRepassage => "en repassage",
        StatutCommande.ControleQualite => "au contrôle qualité",
        StatutCommande.Prete => "prête",
        StatutCommande.EnLivraison => "en livraison",
        StatutCommande.Livree => "livrée",
        StatutCommande.Annulee => "annulée",
        _ => statut.ToString()
    };

    private sealed record CommandeNaya(string Numero, StatutCommande Statut, string Client, string? Email, string? Cintre, decimal ResteAPayer);
}
