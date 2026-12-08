// [T4.9] Junior — Module 4 : code-behind du vérificateur (boîtes de dialogue fichiers / presse-papiers uniquement)
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using FreshCare.App.Services;
using FreshCare.App.ViewModels;
using Microsoft.Win32;

namespace FreshCare.App.Views;

public partial class QrVerifyView : UserControl
{
    public QrVerifyView()
    {
        InitializeComponent();
        Loaded += (_, _) => ChampQr.Focus(); // prêt pour un lecteur QR USB
    }

    private QrVerifyViewModel? Vm => DataContext as QrVerifyViewModel;

    /// <summary>
    /// Pour l'intégration (T6.1) : le WebcamCaptureControl de Dorcas peut envoyer ici l'image capturée.
    /// </summary>
    public async Task AnalyserImageAsync(BitmapSource image)
    {
        if (Vm is null)
        {
            return;
        }

        try
        {
            string? texte = await LecteurQrImage.DecoderAsync(image);
            if (texte is null)
            {
                Vm.SignalerImageSansQr("l'image de la webcam");
            }
            else
            {
                await Vm.VerifierTexteAsync(texte);
            }
        }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or InvalidOperationException)
        {
            Vm.SignalerImageSansQr("l'image de la webcam (format non pris en charge)");
        }
    }

    // Les gestionnaires d'événements WPF sont « async void » : tout est protégé par try/catch (zéro crash).
    private async void ChargerImage_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null)
        {
            return;
        }

        var dialogue = new OpenFileDialog
        {
            Title = "Choisir la photo ou la capture du QR code",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Tous les fichiers|*.*"
        };

        if (dialogue.ShowDialog() != true)
        {
            return;
        }

        try
        {
            string? texte = await LecteurQrImage.DecoderFichierAsync(dialogue.FileName);
            if (texte is null)
            {
                Vm.SignalerImageSansQr("cette image");
            }
            else
            {
                await Vm.VerifierTexteAsync(texte);
            }
        }
        catch (Exception ex) when (ex is NotSupportedException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            Vm.SignalerImageSansQr("ce fichier (format d'image non reconnu)");
        }
    }

    private async void CollerCapture_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null)
        {
            return;
        }

        try
        {
            if (Clipboard.ContainsImage() && Clipboard.GetImage() is BitmapSource capture)
            {
                string? texte = await LecteurQrImage.DecoderAsync(capture);
                if (texte is null)
                {
                    Vm.SignalerImageSansQr("la capture d'écran");
                }
                else
                {
                    await Vm.VerifierTexteAsync(texte);
                }
            }
            else if (Clipboard.ContainsText())
            {
                await Vm.VerifierTexteAsync(Clipboard.GetText());
            }
            else
            {
                Vm.SignalerImageSansQr("le presse-papiers (faites d'abord Win + Maj + S sur le QR code)");
            }
        }
        catch (Exception ex) when (ex is ExternalException or NotSupportedException or ArgumentException or InvalidOperationException)
        {
            // Le presse-papiers est parfois bloqué un instant par une autre application.
            Vm.SignalerImageSansQr("le presse-papiers (occupé, réessayez)");
        }
    }
}
