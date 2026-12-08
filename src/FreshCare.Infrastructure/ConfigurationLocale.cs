// [T4.3] Junior — Module 4 : lecture des secrets du module 4 dans appsettings.local.json
using System.Text.Json;

namespace FreshCare.Infrastructure;

/// <summary>
/// Lit appsettings.local.json avec System.Text.Json (aucun package en plus).
/// Ce fichier contient les secrets (clé HMAC, mot de passe SMTP) : il est dans .gitignore,
/// il ne doit JAMAIS être poussé sur GitHub (règle n°6).
/// </summary>
public static class ConfigurationLocale
{
    public const string NomFichier = "appsettings.local.json";

    private static readonly JsonDocumentOptions OptionsLecture = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    /// <summary>Cherche le fichier à côté de l'exécutable, puis dans le dossier courant.</summary>
    public static string? TrouverFichier(string? cheminExplicite = null)
    {
        string[] candidats = cheminExplicite is not null
            ? [cheminExplicite]
            : [Path.Combine(AppContext.BaseDirectory, NomFichier), Path.Combine(Environment.CurrentDirectory, NomFichier)];

        return candidats.FirstOrDefault(File.Exists);
    }

    /// <summary>Renvoie une section (ex. « Smtp »), ou null si le fichier ou la section n'existe pas.</summary>
    /// <exception cref="InvalidOperationException">Le fichier existe mais son JSON est invalide.</exception>
    public static JsonElement? LireSection(string section, string? cheminExplicite = null)
    {
        string? fichier = TrouverFichier(cheminExplicite);
        if (fichier is null)
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(fichier), OptionsLecture);
            return document.RootElement.TryGetProperty(section, out JsonElement element)
                ? element.Clone()
                : null;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"{NomFichier} est mal formé (ligne {ex.LineNumber + 1}) : vérifiez les virgules et les guillemets.", ex);
        }
    }

    /// <summary>Lit une valeur texte, ex. LireTexte("Securite", "CleHmacQr").</summary>
    public static string? LireTexte(string section, string cle, string? cheminExplicite = null)
    {
        JsonElement? contenu = LireSection(section, cheminExplicite);
        return contenu is { } element
               && element.ValueKind == JsonValueKind.Object
               && element.TryGetProperty(cle, out JsonElement valeur)
               && valeur.ValueKind == JsonValueKind.String
            ? valeur.GetString()
            : null;
    }
}
