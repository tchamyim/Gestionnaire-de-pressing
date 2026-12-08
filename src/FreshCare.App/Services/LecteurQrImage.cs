// [T4.9] Junior — Module 4 : lecture d'un QR code dans une image (ZXing.Net)
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ZXing;

namespace FreshCare.App.Services;

/// <summary>
/// Décode un QR code depuis une image WPF : fichier (photo du reçu), presse-papiers (capture Win+Maj+S)
/// ou image de la webcam (WebcamCaptureControl de Dorcas, lors de l'intégration T6.1).
/// </summary>
public static class LecteurQrImage
{
    private const int TailleMax = 1600; // au-delà, on réduit l'image : le décodage reste rapide

    /// <summary>Décode en arrière-plan (Task.Run) pour ne pas figer l'écran.</summary>
    public static Task<string?> DecoderAsync(BitmapSource image)
    {
        if (image.CanFreeze && !image.IsFrozen)
        {
            image.Freeze(); // une image « gelée » peut être lue depuis un autre thread
        }

        return Task.Run(() => Decoder(image));
    }

    /// <summary>Charge un fichier image puis le décode. Renvoie null si aucun QR code n'est trouvé.</summary>
    public static Task<string?> DecoderFichierAsync(string chemin)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad; // libère le fichier immédiatement
        image.UriSource = new Uri(chemin, UriKind.Absolute);
        image.EndInit();
        return DecoderAsync(image);
    }

    public static string? Decoder(BitmapSource image)
    {
        BitmapSource source = Reduire(image);
        if (source.Format != PixelFormats.Bgra32)
        {
            source = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        }

        int largeur = source.PixelWidth;
        int hauteur = source.PixelHeight;
        int octetsParLigne = largeur * 4;
        var pixels = new byte[octetsParLigne * hauteur];
        source.CopyPixels(pixels, octetsParLigne, 0);

        var luminance = new RGBLuminanceSource(pixels, largeur, hauteur, RGBLuminanceSource.BitmapFormat.BGRA32);
        var lecteur = new BarcodeReaderGeneric { AutoRotate = true };
        lecteur.Options.PossibleFormats = [BarcodeFormat.QR_CODE];
        lecteur.Options.TryHarder = true;

        return lecteur.Decode(luminance)?.Text;
    }

    private static BitmapSource Reduire(BitmapSource image)
    {
        int plusGrandCote = Math.Max(image.PixelWidth, image.PixelHeight);
        if (plusGrandCote <= TailleMax)
        {
            return image;
        }

        double echelle = (double)TailleMax / plusGrandCote;
        return new TransformedBitmap(image, new ScaleTransform(echelle, echelle));
    }
}
