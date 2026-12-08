using System.Text.Json;
using System.IO;

namespace FreshCare.App.Configuration;

/// <summary>
/// Lit uniquement le dossier de photos, sans exposer ni journaliser les autres secrets locaux.
/// </summary>
public static class PhotoStorageSettings
{
    public static string? ResolveDirectory()
    {
        var environmentValue = Environment.GetEnvironmentVariable("FRESHCARE_PHOTOS_PATH");
        if (!string.IsNullOrWhiteSpace(environmentValue))
            return environmentValue.Trim();

        foreach (var dossier in ObtenirDossiersConfiguration())
        {
            var fichier = Path.Combine(dossier, "appsettings.local.json");
            if (!File.Exists(fichier))
                continue;

            try
            {
                using var document = JsonDocument.Parse(File.ReadAllBytes(fichier));
                if (document.RootElement.TryGetProperty("Storage", out var storage) &&
                    storage.TryGetProperty("DossierPhotos", out var dossierPhotos) &&
                    dossierPhotos.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(dossierPhotos.GetString()))
                    return dossierPhotos.GetString()!.Trim();
            }
            catch (JsonException)
            {
                // La validation complète de la configuration sera faite par le composition root.
            }
            catch (IOException)
            {
                // Un fichier local momentanément inaccessible ne doit pas bloquer l'application.
            }
        }

        return null;
    }

    private static IEnumerable<string> ObtenirDossiersConfiguration()
    {
        var vues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var origine in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            var dossier = new DirectoryInfo(origine);
            while (dossier is not null)
            {
                if (vues.Add(dossier.FullName))
                    yield return dossier.FullName;
                dossier = dossier.Parent;
            }
        }
    }
}
