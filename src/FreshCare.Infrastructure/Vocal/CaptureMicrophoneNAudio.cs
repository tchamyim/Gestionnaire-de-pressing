using NAudio.Wave;
using System.Runtime.Versioning;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Infrastructure.Vocal;

/// <summary>Capture WAV mono 16 kHz pour les commandes vocales Naya (WaveInEvent thread-safe, sans deadlock UI).</summary>
[SupportedOSPlatform("windows")]
public sealed class CaptureMicrophoneNAudio : ICaptureMicrophone
{
    public async Task<byte[]> EnregistrerAsync(TimeSpan dureeMaximale, CancellationToken cancellationToken = default)
    {
        if (dureeMaximale <= TimeSpan.Zero || dureeMaximale > TimeSpan.FromSeconds(30))
            throw new ArgumentOutOfRangeException(nameof(dureeMaximale), "La durée doit être comprise entre 0 et 30 secondes.");

        if (WaveInEvent.DeviceCount == 0)
            throw new InvalidOperationException("Aucun microphone n'est détecté sur ce PC. Branchez un micro ou utilisez la zone de saisie texte ci-dessus.");

        using var capture = new WaveInEvent
        {
            WaveFormat = new WaveFormat(16_000, 16, 1),
            BufferMilliseconds = 100
        };
        using var destination = new MemoryStream();
        using var writer = new WaveFileWriter(destination, capture.WaveFormat);
        var verrou = new Lock();
        var arretCapture = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);

        capture.DataAvailable += (_, e) =>
        {
            lock (verrou)
            {
                if (e.BytesRecorded > 0)
                    writer.Write(e.Buffer, 0, e.BytesRecorded);
            }
        };
        capture.RecordingStopped += (_, e) => arretCapture.TrySetResult(e.Exception);

        try
        {
            capture.StartRecording();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Impossible de démarrer le microphone : {ex.Message}. Utilisez la saisie texte.", ex);
        }

        try
        {
            await Task.Delay(dureeMaximale, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            try { capture.StopRecording(); } catch { /* ignore */ }
            var termine = await Task.WhenAny(arretCapture.Task, Task.Delay(3000)).ConfigureAwait(false);
            if (termine == arretCapture.Task)
            {
                var erreur = await arretCapture.Task.ConfigureAwait(false);
                if (erreur is not null)
                    throw new InvalidOperationException($"L'enregistrement microphone a échoué : {erreur.Message}", erreur);
            }
        }

        lock (verrou) writer.Flush();
        var resultat = destination.ToArray();
        if (resultat.Length <= 44)
            throw new InvalidOperationException("Aucun son n'a été capté. Vérifiez que le microphone n'est pas coupé dans Windows.");
        return resultat;
    }
}
