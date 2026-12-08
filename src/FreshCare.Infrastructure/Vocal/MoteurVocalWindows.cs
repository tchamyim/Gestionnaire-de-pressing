using System.Globalization;
using System.Runtime.Versioning;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Infrastructure.Vocal;

/// <summary>
/// Reconnaissance vocale Windows française et synthèse vocale locale.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class MoteurVocalWindows : IMoteurVocalLocal
{
    public Task<string?> ReconnaitreAsync(byte[]? audioWav)
    {
        if (audioWav is null || audioWav.Length == 0)
            return Task.FromResult<string?>(null);

        return Task.Run<string?>(() =>
        {
            using var flux = new MemoryStream(audioWav, writable: false);
            using var moteur = new SpeechRecognitionEngine(new CultureInfo("fr-FR"));
            moteur.LoadGrammar(new DictationGrammar());
            moteur.InitialSilenceTimeout = TimeSpan.FromSeconds(2);
            moteur.BabbleTimeout = TimeSpan.FromSeconds(1);
            moteur.EndSilenceTimeout = TimeSpan.FromMilliseconds(700);
            moteur.SetInputToWaveStream(flux);
            var resultat = moteur.Recognize(TimeSpan.FromSeconds(6));
            return string.IsNullOrWhiteSpace(resultat?.Text) ? null : resultat.Text.Trim();
        });
    }

    public void Parler(string texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
            return;

        using var synthese = new SpeechSynthesizer();
        synthese.SelectVoiceByHints(VoiceGender.NotSet, VoiceAge.NotSet, 0, new CultureInfo("fr-FR"));
        synthese.Speak(texte);
    }
}
