using FreshCare.Core.Modele;
using MySqlConnector;

namespace FreshCare.Infrastructure.Persistence;

internal static class MySqlValueMappings
{
    public static string VersSql(Enum valeur)
        => string.Concat(valeur.ToString().Select((caractere, index) =>
            index > 0 && char.IsUpper(caractere) ? "_" + caractere : caractere.ToString())).ToUpperInvariant();

    public static TEnum DepuisSql<TEnum>(string valeur) where TEnum : struct, Enum
    {
        var nom = string.Join("", valeur.Split('_', StringSplitOptions.RemoveEmptyEntries)
            .Select(segment => char.ToUpperInvariant(segment[0]) + segment[1..].ToLowerInvariant()));
        if (Enum.TryParse<TEnum>(nom, ignoreCase: false, out var resultat))
            return resultat;
        if (Enum.TryParse<TEnum>(valeur, ignoreCase: true, out resultat))
            return resultat;
        throw new InvalidDataException($"Valeur de base de données inconnue pour {typeof(TEnum).Name}.");
    }

    public static Livraison LireLivraison(MySqlDataReader row)
    {
        var statutTexte = row.GetString("statut");
        if (statutTexte.Equals("ECHEC", StringComparison.OrdinalIgnoreCase))
            statutTexte = "ECHEC_CLIENT_ABSENT";
        return Livraison.Restaurer(
            row.GetInt32("id"),
            row.GetInt32("client_id"),
            row.GetInt32("livreur_id"),
            DepuisSql<TypeMissionLivraison>(row.GetString("type_mission")),
            new Adresse(row.GetString("rue"), row.GetString("quartier"), row.GetString("ville"), row.IsDBNull("repere") ? null : row.GetString("repere")),
            row.GetDateTime("date_livraison_prevue"),
            row.GetString("creneau_horaire"),
            row.IsDBNull("commande_id") ? null : row.GetInt32("commande_id"),
            DepuisSql<StatutLivraison>(statutTexte),
            row.IsDBNull("date_livraison_effective") ? null : row.GetDateTime("date_livraison_effective"),
            row.IsDBNull("preuve_commentaire") ? null : row.GetString("preuve_commentaire"));
    }

    public static object DbValue(string? value) => value is null ? DBNull.Value : value;
}
