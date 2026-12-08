using NAudio.Wave;
using System.Runtime.Versioning;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Infrastructure.Vocal;

/// <summary>Capture WAV mono 16 kHz pour les commandes vocales Naya.</summary>
[SupportedOSPlatform("windows")]
public sealed class CaptureMicrophoneNAudio : ICaptureMicrophone
{
    public async Task<byte[]> EnregistrerAsync(TimeSpan dureeMaximale, CancellationToken cancellationToken = default)
    {
        if (dureeMaximale <= TimeSpan.Zero || dureeMaximale > TimeSpan.FromSeconds(30))
            throw new ArgumentOutOfRangeException(nameof(dureeMaximale), "La durée doit être comprise entre 0 et 30 secondes.");

        using var capture = new WaveIn
        {
            WaveFormat = new WaveFormat(16_000, 16, 1),
            BufferMilliseconds = 100
        };
        using var destination = new MemoryStream();
        using var writer = new WaveFileWriter(destination, capture.WaveFormat);
        var arretCapture = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        capture.DataAvailable += (_, e) => writer.Write(e.Buffer, 0, e.BytesRecorded);
        capture.RecordingStopped += (_, e) => arretCapture.TrySetResult(e.Exception);

        capture.StartRecording();
        try
        {
            await Task.Delay(dureeMaximale, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            capture.StopRecording();
            var erreur = await arretCapture.Task.ConfigureAwait(false);
            if (erreur is not null)
                throw new InvalidOperationException("L'enregistrement microphone a échoué.", erreur);
        }

        writer.Flush();
        var resultat = destination.ToArray();
        if (resultat.Length <= 44)
            throw new InvalidOperationException("Aucun son n'a été capté. Vérifiez le microphone.");
        return resultat;
    }
}
