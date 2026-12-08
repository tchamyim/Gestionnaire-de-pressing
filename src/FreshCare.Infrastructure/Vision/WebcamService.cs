using OpenCvSharp;

namespace FreshCare.Infrastructure.Vision;

public sealed record PhotoCaptureResult(byte[] ImageJpeg, string CheminFichier);

/// <summary>
/// Accès webcam et préparation des photos en JPEG avant stockage sur le partage configuré.
/// </summary>
public sealed class WebcamService : IDisposable
{
    private const int TailleMaximale = 1024;
    private const int QualiteJpeg = 80;
    private VideoCapture? _camera;
    private readonly string? _dossierPhotos;
    private bool _dispose;

    public WebcamService(string? dossierPhotos = null)
    {
        _dossierPhotos = string.IsNullOrWhiteSpace(dossierPhotos) ? null : dossierPhotos.Trim();
    }

    public bool DemarrerCamera(int index = 0)
    {
        ObjectDisposedException.ThrowIf(_dispose, this);
        ArreterCamera();

        var camera = new VideoCapture(index, VideoCaptureAPIs.DSHOW);
        if (!camera.IsOpened())
        {
            camera.Dispose();
            return false;
        }

        _camera = camera;
        return true;
    }

    public byte[]? LireApercuJpeg()
    {
        ObjectDisposedException.ThrowIf(_dispose, this);
        if (_camera is null || !_camera.IsOpened())
            return null;

        using var image = new Mat();
        if (!_camera.Read(image) || image.Empty())
            return null;

        using var reduite = ReduireSiNecessaire(image, 640);
        return EncoderJpeg(reduite, 72);
    }

    public async Task<PhotoCaptureResult> CapturerAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_dispose, this);
        if (_camera is null || !_camera.IsOpened())
            throw new InvalidOperationException("La webcam n'est pas démarrée.");

        var bytes = await Task.Run(() =>
        {
            using var image = new Mat();
            if (!_camera.Read(image) || image.Empty())
                throw new InvalidOperationException("Aucune image n'a été reçue de la webcam.");

            using var reduite = ReduireSiNecessaire(image, TailleMaximale);
            return EncoderJpeg(reduite, QualiteJpeg);
        }, cancellationToken).ConfigureAwait(false);

        return await EnregistrerAsync(bytes, cancellationToken).ConfigureAwait(false);
    }

    public async Task<PhotoCaptureResult> ImporterAsync(string cheminSource, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_dispose, this);
        if (string.IsNullOrWhiteSpace(cheminSource))
            throw new ArgumentException("Le fichier image est obligatoire.", nameof(cheminSource));

        var source = await File.ReadAllBytesAsync(cheminSource, cancellationToken).ConfigureAwait(false);
        using var image = Cv2.ImDecode(source, ImreadModes.Color);
        if (image.Empty())
            throw new InvalidDataException("Le fichier sélectionné n'est pas une image lisible.");

        using var reduite = ReduireSiNecessaire(image, TailleMaximale);
        var jpeg = EncoderJpeg(reduite, QualiteJpeg);
        return await EnregistrerAsync(jpeg, cancellationToken).ConfigureAwait(false);
    }

    public static byte[] CompresserJpeg(byte[] imageBytes, int tailleMaximale = TailleMaximale, int qualite = QualiteJpeg)
    {
        ArgumentNullException.ThrowIfNull(imageBytes);
        if (tailleMaximale <= 0)
            throw new ArgumentOutOfRangeException(nameof(tailleMaximale));
        if (qualite is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(qualite));

        using var image = Cv2.ImDecode(imageBytes, ImreadModes.Color);
        if (image.Empty())
            throw new InvalidDataException("Les données fournies ne contiennent pas une image lisible.");
        using var reduite = ReduireSiNecessaire(image, tailleMaximale);
        return EncoderJpeg(reduite, qualite);
    }

    private async Task<PhotoCaptureResult> EnregistrerAsync(byte[] jpeg, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_dossierPhotos))
            throw new InvalidOperationException("Configurez Storage.DossierPhotos dans appsettings.local.json ou FRESHCARE_PHOTOS_PATH avant d'enregistrer une photo.");

        var jour = DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        var dossierJour = Path.Combine(_dossierPhotos, jour);
        Directory.CreateDirectory(dossierJour);
        var chemin = Path.Combine(dossierJour, $"photo-{Guid.NewGuid():N}.jpg");
        await File.WriteAllBytesAsync(chemin, jpeg, cancellationToken).ConfigureAwait(false);
        return new PhotoCaptureResult(jpeg, chemin);
    }

    private static Mat ReduireSiNecessaire(Mat image, int tailleMaximale)
    {
        var plusGrandCote = Math.Max(image.Width, image.Height);
        if (plusGrandCote <= tailleMaximale)
            return image.Clone();

        var facteur = (double)tailleMaximale / plusGrandCote;
        var taille = new Size(
            Math.Max(1, (int)Math.Round(image.Width * facteur)),
            Math.Max(1, (int)Math.Round(image.Height * facteur)));
        var resultat = new Mat();
        Cv2.Resize(image, resultat, taille, 0, 0, InterpolationFlags.Area);
        return resultat;
    }

    private static byte[] EncoderJpeg(Mat image, int qualite)
    {
        Cv2.ImEncode(".jpg", image, out var bytes, new ImageEncodingParam(ImwriteFlags.JpegQuality, qualite));
        if (bytes.Length == 0)
            throw new InvalidOperationException("La compression JPEG a échoué.");
        return bytes;
    }

    public void ArreterCamera()
    {
        _camera?.Release();
        _camera?.Dispose();
        _camera = null;
    }

    public void Dispose()
    {
        if (_dispose)
            return;
        ArreterCamera();
        _dispose = true;
    }
}
