using System.Text.Json;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Infrastructure.IA;

namespace FreshCare.Infrastructure.Vocal;

/// <summary>
/// Envoie un extrait WAV à Gemini et exige une intention JSON vérifiée avant toute exécution.
/// </summary>
public sealed class MoteurGeminiAudio(GeminiInteractionsClient client) : IMoteurGeminiAudio
{
    private static readonly object SchemaIntention = new
    {
        type = "object",
        properties = new
        {
            action = new { type = "string" },
            nomClient = new { type = "string" },
            numeroCommande = new { type = "string" },
            confiance = new { type = "number" },
            transcriptionBrute = new { type = "string" }
        },
        required = new[] { "action", "nomClient", "numeroCommande", "confiance", "transcriptionBrute" }
    };

    private static readonly HashSet<string> ActionsAutorisees =
    [
        "VERIFIER_COMMANDE",
        "ENVOYER_MAIL_PRETE",
        "STATS_RETARDS",
        "CA_JOUR"
    ];

    public async Task<IntentionVocale> InterpreterAudioAsync(byte[] audioWav)
    {
        ArgumentNullException.ThrowIfNull(audioWav);
        if (audioWav.Length == 0)
            throw new ArgumentException("L'enregistrement audio est vide.", nameof(audioWav));

        object[] input =
        [
            new { type = "text", text = "Écoute la commande en français et retourne uniquement une intention parmi VERIFIER_COMMANDE, ENVOYER_MAIL_PRETE, STATS_RETARDS, CA_JOUR. Pour un champ absent, utilise une chaîne vide. N'invente aucun nom ni numéro." },
            new { type = "audio", data = Convert.ToBase64String(audioWav), mime_type = "audio/wav" }
        ];
        var json = await client.GenererTexteAsync(input, new
        {
            type = "text",
            mime_type = "application/json",
            schema = SchemaIntention
        }).ConfigureAwait(false);

        using var document = JsonDocument.Parse(json);
        var racine = document.RootElement;
        var action = LireTexte(racine, "action").Trim().ToUpperInvariant();
        if (!ActionsAutorisees.Contains(action))
            throw new InvalidDataException("Gemini a retourné une action vocale non autorisée.");

        var confiance = racine.TryGetProperty("confiance", out var score) && score.TryGetDouble(out var valeur)
            ? Math.Clamp(valeur, 0, 1)
            : 0;
        return new IntentionVocale(
            action,
            ValeurOptionnelle(LireTexte(racine, "nomClient")),
            ValeurOptionnelle(LireTexte(racine, "numeroCommande")),
            confiance,
            LireTexte(racine, "transcriptionBrute"),
            "Gemini");
    }

    private static string LireTexte(JsonElement racine, string propriete)
        => racine.TryGetProperty(propriete, out var valeur) && valeur.ValueKind == JsonValueKind.String
            ? valeur.GetString() ?? string.Empty
            : string.Empty;

    private static string? ValeurOptionnelle(string valeur)
        => string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();
}
