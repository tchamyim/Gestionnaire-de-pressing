using System.IO;
using System.Text.Json;
using MySqlConnector;

namespace FreshCare.Infrastructure.Configuration;

public sealed record FreshCareConfiguration(
    string MySqlConnectionString,
    string? DossierPhotos,
    string? HoteSmtp,
    int PortSmtp,
    bool SmtpTls,
    string? EmailSmtp,
    string? MotDePasseSmtp)
{
    public static FreshCareConfiguration Charger()
    {
        JsonDocument? document = null;
        try
        {
            foreach (var dossier in EnumererDossiersConfiguration())
            {
                var chemin = Path.Combine(dossier, "appsettings.local.json");
                if (!File.Exists(chemin))
                    continue;
                document = JsonDocument.Parse(File.ReadAllBytes(chemin));
                break;
            }

            var root = document?.RootElement;
            var connectionString = Environment.GetEnvironmentVariable("FRESHCARE_MYSQL_CONNECTION");
            if (string.IsNullOrWhiteSpace(connectionString) && root is { } config &&
                config.TryGetProperty("ConnectionStrings", out var connections) &&
                connections.TryGetProperty("FreshCareMySql", out var connection))
                connectionString = connection.GetString();

            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Chaîne MySQL manquante. Copiez appsettings.example.json vers appsettings.local.json puis configurez ConnectionStrings.FreshCareMySql.");

            _ = new MySqlConnectionStringBuilder(connectionString);
            var storage = LireElement(root, "Storage");
            var smtp = LireElement(root, "Smtp");
            var port = smtp is { } smtpElement && smtpElement.TryGetProperty("Port", out var portElement) && portElement.TryGetInt32(out var valeurPort)
                ? valeurPort
                : 587;
            var tls = smtp is { } secureElement && secureElement.TryGetProperty("EnableSsl", out var tlsElement)
                ? tlsElement.GetBoolean()
                : true;

            return new FreshCareConfiguration(
                connectionString,
                Environment.GetEnvironmentVariable("FRESHCARE_PHOTOS_PATH") ?? LireTexte(storage, "DossierPhotos"),
                Environment.GetEnvironmentVariable("FRESHCARE_SMTP_HOST") ?? LireTexte(smtp, "Host"),
                Math.Clamp(port, 1, 65535),
                tls,
                Environment.GetEnvironmentVariable("FRESHCARE_SMTP_EMAIL") ?? LireTexte(smtp, "Email"),
                Environment.GetEnvironmentVariable("FRESHCARE_SMTP_PASSWORD") ?? LireTexte(smtp, "AppPassword"));
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Le fichier appsettings.local.json est invalide.", ex);
        }
        finally
        {
            document?.Dispose();
        }
    }

    private static JsonElement? LireElement(JsonElement? root, string nom)
        => root is { } element && element.TryGetProperty(nom, out var result) ? result : null;

    private static string? LireTexte(JsonElement? element, string nom)
        => element is { } value && value.TryGetProperty(nom, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    private static IEnumerable<string> EnumererDossiersConfiguration()
    {
        var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var origine in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            var dossier = new DirectoryInfo(origine);
            while (dossier is not null)
            {
                if (vus.Add(dossier.FullName))
                    yield return dossier.FullName;
                dossier = dossier.Parent;
            }
        }
    }
}
