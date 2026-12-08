using System.Net.Http.Json;
using System.Text.Json;
using System.IO;

namespace FreshCare.Infrastructure.IA;

/// <summary>
/// Client REST commun pour les requêtes multimodales Gemini.
/// La clé vient de la configuration locale et n'est jamais incluse dans une URL ou un journal.
/// </summary>
public sealed class GeminiInteractionsClient : IDisposable
{
    private static readonly Uri Endpoint = new("https://generativelanguage.googleapis.com/v1beta/interactions");
    private readonly HttpClient _httpClient;
    private readonly bool _possedeHttpClient;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly TimeSpan _delaiMaximal;
    private bool _dispose;

    public string Model => _model;

    public GeminiInteractionsClient(
        string apiKey,
        string model = "gemini-4-hydrogen",
        HttpClient? httpClient = null,
        TimeSpan? delaiMaximal = null)
    {
        if (string.IsNullOrWhiteSpace(apiKey) ||
            apiKey.Contains("REMPLACER", StringComparison.OrdinalIgnoreCase) ||
            apiKey.Contains("VOTRE_CLE", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("La clé Gemini doit être fournie dans la configuration locale.", nameof(apiKey));
        if (string.IsNullOrWhiteSpace(model))
            throw new ArgumentException("Le nom du modèle Gemini est obligatoire.", nameof(model));

        _apiKey = apiKey.Trim();
        _model = model.Trim();
        _httpClient = httpClient ?? new HttpClient();
        _possedeHttpClient = httpClient is null;
        _delaiMaximal = delaiMaximal ?? TimeSpan.FromSeconds(8);
    }

    /// <summary>Charge la clé sans la journaliser, depuis l'environnement ou appsettings.local.json.</summary>
    public static GeminiInteractionsClient? TryCreateFromConfiguration(HttpClient? httpClient = null)
    {
        var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        var model = Environment.GetEnvironmentVariable("FRESHCARE_GEMINI_MODEL");
        var timeout = 8;
        var cloudActive = true;

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            foreach (var directory in EnumererDossiersConfiguration())
            {
                var configPath = Path.Combine(directory, "appsettings.local.json");
                if (!File.Exists(configPath))
                    continue;

                try
                {
                    using var config = JsonDocument.Parse(File.ReadAllBytes(configPath));
                    if (!config.RootElement.TryGetProperty("IA", out var ia))
                        continue;
                    apiKey = LireTexte(ia, "GeminiApiKey");
                    model ??= LireTexte(ia, "Model");
                    if (ia.TryGetProperty("PrefererCloud", out var preferer) &&
                        preferer.ValueKind is JsonValueKind.True or JsonValueKind.False)
                        cloudActive = preferer.GetBoolean();
                    if (ia.TryGetProperty("TimeoutSecondes", out var delai) && delai.TryGetInt32(out var secondes))
                        timeout = Math.Clamp(secondes, 1, 60);
                    break;
                }
                catch (JsonException)
                {
                    // Une configuration locale invalide laisse le système fonctionner en mode local.
                }
                catch (IOException)
                {
                    // Un fichier local momentanément inaccessible laisse le système en mode local.
                }
            }
        }

        if (!cloudActive || string.IsNullOrWhiteSpace(apiKey) ||
            apiKey.Contains("VOTRE_CLE", StringComparison.OrdinalIgnoreCase) ||
            apiKey.Contains("REMPLACER", StringComparison.OrdinalIgnoreCase))
            return null;

        return new GeminiInteractionsClient(
            apiKey,
            string.IsNullOrWhiteSpace(model) ? "gemini-4-hydrogen" : model.Trim(),
            httpClient,
            TimeSpan.FromSeconds(timeout));
    }

    public async Task<string> GenererTexteAsync(
        object input,
        object? responseFormat = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_dispose, this);
        ArgumentNullException.ThrowIfNull(input);

        var payload = new Dictionary<string, object?>
        {
            ["model"] = _model,
            ["input"] = input
        };
        if (responseFormat is not null)
            payload["response_format"] = responseFormat;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_delaiMaximal);
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.TryAddWithoutValidation("x-goog-api-key", _apiKey);
        request.Headers.TryAddWithoutValidation("Api-Revision", "2026-05-20");
        request.Content = JsonContent.Create(payload);

        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
            .ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Gemini a retourné le statut HTTP {(int)response.StatusCode}.", null, response.StatusCode);

        using var document = JsonDocument.Parse(body);
        var texte = ExtraireTexte(document.RootElement);
        if (string.IsNullOrWhiteSpace(texte))
            throw new InvalidDataException("Gemini a retourné une réponse vide.");
        return texte.Trim();
    }

    private static string? ExtraireTexte(JsonElement racine)
    {
        if (racine.TryGetProperty("output_text", out var sortie) && sortie.ValueKind == JsonValueKind.String)
            return sortie.GetString();

        if (!racine.TryGetProperty("steps", out var etapes) || etapes.ValueKind != JsonValueKind.Array)
            return null;

        foreach (var etape in etapes.EnumerateArray())
        {
            if (etape.TryGetProperty("type", out var type) && type.GetString() != "model_output")
                continue;
            if (!etape.TryGetProperty("content", out var contenus) || contenus.ValueKind != JsonValueKind.Array)
                continue;
            foreach (var contenu in contenus.EnumerateArray())
            {
                if (contenu.TryGetProperty("text", out var texte) && texte.ValueKind == JsonValueKind.String)
                    return texte.GetString();
            }
        }

        return null;
    }

    private static string? LireTexte(JsonElement objet, string nom)
        => objet.TryGetProperty(nom, out var valeur) && valeur.ValueKind == JsonValueKind.String
            ? valeur.GetString()
            : null;

    private static IEnumerable<string> EnumererDossiersConfiguration()
    {
        var dejaVu = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var origine in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            var dossier = new DirectoryInfo(origine);
            while (dossier is not null)
            {
                if (dejaVu.Add(dossier.FullName))
                    yield return dossier.FullName;
                dossier = dossier.Parent;
            }
        }
    }

    public void Dispose()
    {
        if (_dispose)
            return;
        if (_possedeHttpClient)
            _httpClient.Dispose();
        _dispose = true;
    }
}
