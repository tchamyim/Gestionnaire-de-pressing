using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Infrastructure.Vocal;

/// <summary>
/// Interprétation locale prioritaire, puis Gemini Audio. Les erreurs cloud reviennent au traitement local.
/// </summary>
public sealed class ServiceVocalNayaHybride(
    IMoteurVocalLocal moteurLocal,
    IMoteurGeminiAudio? moteurGemini = null) : IServiceVocalNaya
{
    private static readonly HashSet<string> ActionsSupportees =
    [
        "VERIFIER_COMMANDE",
        "ENVOYER_MAIL_PRETE",
        "STATS_RETARDS",
        "CA_JOUR"
    ];

    public async Task<IntentionVocale> InterpreterCommandeVocaleAsync(byte[]? audioWav, string? texteReconnuLocal)
    {
        var transcription = texteReconnuLocal;
        if (string.IsNullOrWhiteSpace(transcription) && audioWav is { Length: > 0 })
        {
            try
            {
                transcription = await moteurLocal.ReconnaitreAsync(audioWav).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // Un poste sans moteur vocal français installé continue avec Gemini.
            }
        }

        if (EssayerInterpreterTexte(transcription, out var intentionLocale))
            return intentionLocale;

        if (moteurGemini is not null && audioWav is { Length: > 0 })
        {
            try
            {
                var intentionGemini = await moteurGemini.InterpreterAudioAsync(audioWav).ConfigureAwait(false);
                if (ActionsSupportees.Contains(intentionGemini.Action))
                    return intentionGemini with { MoteurUtilise = "Gemini" };
            }
            catch (Exception)
            {
                // Une panne cloud relance une dernière reconnaissance locale avant de rendre la main.
            }
        }

        if (audioWav is { Length: > 0 })
        {
            try
            {
                var transcriptionSecours = await moteurLocal.ReconnaitreAsync(audioWav).ConfigureAwait(false);
                if (EssayerInterpreterTexte(transcriptionSecours, out intentionLocale))
                    return intentionLocale;
                if (!string.IsNullOrWhiteSpace(transcriptionSecours))
                    transcription = transcriptionSecours;
            }
            catch (Exception)
            {
                // Le panneau peut encore afficher la transcription initiale et demander une reformulation.
            }
        }

        if (EssayerInterpreterTexte(transcription, out intentionLocale))
            return intentionLocale;

        return new IntentionVocale("", null, null, 0, transcription ?? "", "Local");
    }

    public void Parler(string texte) => moteurLocal.Parler(texte);

    private static bool EssayerInterpreterTexte(string? texte, out IntentionVocale intention)
    {
        intention = new IntentionVocale("", null, null, 0, texte ?? "", "Local");
        if (string.IsNullOrWhiteSpace(texte))
            return false;

        var normalise = Normaliser(texte);
        string? action = null;
        if (normalise.Contains("retard", StringComparison.Ordinal))
            action = "STATS_RETARDS";
        else if (normalise.Contains("chiffre", StringComparison.Ordinal) ||
                 normalise.Contains("ca du jour", StringComparison.Ordinal) ||
                 normalise.Contains("recette", StringComparison.Ordinal) ||
                 normalise.Contains("caisse", StringComparison.Ordinal))
            action = "CA_JOUR";
        else if ((normalise.Contains("envoie", StringComparison.Ordinal) || normalise.Contains("envoyer", StringComparison.Ordinal) || normalise.Contains("prevenir", StringComparison.Ordinal)) &&
                 (normalise.Contains("mail", StringComparison.Ordinal) || normalise.Contains("email", StringComparison.Ordinal)))
            action = "ENVOYER_MAIL_PRETE";
        else if (normalise.Contains("commande", StringComparison.Ordinal) || normalise.Contains("ticket", StringComparison.Ordinal) || normalise.Contains("statut", StringComparison.Ordinal) || Regex.IsMatch(texte, @"CMD-\d{4}-\d{4}", RegexOptions.IgnoreCase))
            action = "VERIFIER_COMMANDE";

        if (action is null)
            return false;

        var numeroCommande = Regex.Match(texte, @"CMD-\d{4}-\d{4}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            .Value;
        var nomClient = ExtraireNomClient(texte, action);
        if (action == "ENVOYER_MAIL_PRETE" && string.IsNullOrWhiteSpace(nomClient) && string.IsNullOrWhiteSpace(numeroCommande))
            return false;

        intention = new IntentionVocale(
            action,
            nomClient,
            string.IsNullOrWhiteSpace(numeroCommande) ? null : numeroCommande.ToUpperInvariant(),
            0.82,
            texte.Trim(),
            "Local");
        return true;
    }

    private static string? ExtraireNomClient(string texte, string action)
    {
        var marqueur = action == "ENVOYER_MAIL_PRETE" ? @"\b(?:à|pour)\s+(?<nom>.+?)\s+(?:pour|que|lui\s+dire|afin)\b" : @"\bde\s+(?<nom>.+?)\s+(?:est|soit|est-elle|est-il|soit-elle|soit-il)\b";
        var match = Regex.Match(texte, marqueur, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (match.Success)
            return NettoyerNom(match.Groups["nom"].Value);

        if (action == "ENVOYER_MAIL_PRETE")
        {
            match = Regex.Match(texte, @"\b(?:à|pour)\s+(?<nom>[\p{L}' -]{2,60}?)(?:[,.]|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success)
                return NettoyerNom(match.Groups["nom"].Value);
        }

        return null;
    }

    private static string? NettoyerNom(string nom)
    {
        var resultat = Regex.Replace(nom, @"\b(?:la commande|le ticket|commande|ticket)\b", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Trim(' ', ',', '.', '?', '!');
        return resultat.Length < 2 ? null : resultat;
    }

    private static string Normaliser(string valeur)
    {
        var decomposed = valeur.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var resultat = new StringBuilder(decomposed.Length);
        foreach (var caractere in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
                resultat.Append(caractere);
        }
        return resultat.ToString().Normalize(NormalizationForm.FormC);
    }
}
