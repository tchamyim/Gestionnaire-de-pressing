using System.Text.Json;
using MySqlConnector;

namespace FreshCare.Infrastructure.Data;

/// <summary>
/// Centralise la connexion à la base MySQL (XAMPP) et l'heure du serveur (SELECT NOW()).
/// </summary>
public sealed class MySqlConnectionFactory
{
    private readonly string _connectionString;
    public string ChaineConnexion => _connectionString;

    public MySqlConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("La chaîne de connexion MySQL est obligatoire.", nameof(connectionString));
        _connectionString = connectionString;
    }

    /// <summary>
    /// Charge automatiquement la chaîne de connexion depuis appsettings.local.json
    /// (ou appsettings.example.json en secours).
    /// </summary>
    public static MySqlConnectionFactory ChargerDepuisFichier(string? dossierBase = null)
    {
        var racine = dossierBase ?? AppContext.BaseDirectory;
        var chemin = TrouverFichierConfig(racine, "appsettings.local.json")
                  ?? TrouverFichierConfig(racine, "appsettings.example.json")
                  ?? throw new FileNotFoundException("Aucun fichier appsettings.local.json trouvé.");

        using var doc = JsonDocument.Parse(File.ReadAllText(chemin));
        var cs = doc.RootElement
            .GetProperty("ConnectionStrings")
            .GetProperty("FreshCareMySql")
            .GetString();

        return new MySqlConnectionFactory(cs ?? string.Empty);
    }

    public async Task<MySqlConnection> OuvrirConnexionAsync()
    {
        var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();
        return conn;
    }

    /// <summary>
    /// Retourne l'heure exacte du serveur MySQL (anti-triche pour les licences — RG-16).
    /// </summary>
    public async Task<DateTime> ObtenirHeureServeurAsync()
    {
        await using var conn = await OuvrirConnexionAsync();
        await using var cmd = new MySqlCommand("SELECT NOW();", conn);
        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToDateTime(result);
    }

    public async Task<bool> TesterConnexionAsync()
    {
        try
        {
            await using var conn = await OuvrirConnexionAsync();
            return conn.State == System.Data.ConnectionState.Open;
        }
        catch
        {
            return false;
        }
    }

    private static string? TrouverFichierConfig(string depart, string nomFichier)
    {
        var dir = new DirectoryInfo(depart);
        while (dir is not null)
        {
            var candidat = Path.Combine(dir.FullName, nomFichier);
            if (File.Exists(candidat)) return candidat;
            dir = dir.Parent;
        }
        return null;
    }
}