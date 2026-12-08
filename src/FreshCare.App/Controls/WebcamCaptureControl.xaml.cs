using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FreshCare.App.Configuration;
using FreshCare.Infrastructure.Vision;
using Microsoft.Win32;

namespace FreshCare.App.Controls;

public sealed class PhotoCapturedEventArgs(PhotoCaptureResult resultat) : EventArgs
{
    public PhotoCaptureResult Resultat { get; } = resultat;
}

public partial class WebcamCaptureControl : UserControl
{
    public static readonly DependencyProperty StorageDirectoryProperty = DependencyProperty.Register(
        nameof(StorageDirectory), typeof(string), typeof(WebcamCaptureControl),
        new PropertyMetadata(PhotoStorageSettings.ResolveDirectory(), StorageDirectoryChanged));

    private readonly DispatcherTimer _timer;
    private WebcamService _webcam;
    private bool _lectureEnCours;

    public event EventHandler<PhotoCapturedEventArgs>? PhotoCaptured;

    public string? StorageDirectory
    {
        get => (string?)GetValue(StorageDirectoryProperty);
        set => SetValue(StorageDirectoryProperty, value);
    }

    public WebcamCaptureControl()
    {
        InitializeComponent();
        _webcam = new WebcamService(StorageDirectory);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        _timer.Tick += ActualiserApercu;
        Unloaded += (_, _) => ArreterApercu();
    }

    private static void StorageDirectoryChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not WebcamCaptureControl control)
            return;
        control.ArreterApercu();
        control._webcam.Dispose();
        control._webcam = new WebcamService(args.NewValue as string);
    }

    private void DemarrerCamera_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!_webcam.DemarrerCamera())
            {
                EtatTexte.Text = "Aucune webcam n'est disponible. Vous pouvez importer une image.";
                return;
            }

            _timer.Start();
            EtatTexte.Text = "Webcam active. Les photos seront compressées en JPEG et enregistrées dans le dossier partagé configuré.";
        }
        catch (Exception ex)
        {
            EtatTexte.Text = $"Impossible de démarrer la webcam : {ex.Message}";
        }
    }

    private async void Capturer_Click(object sender, RoutedEventArgs e)
    {
        await ExecuterCaptureAsync(() => _webcam.CapturerAsync());
    }

    private async void Importer_Click(object sender, RoutedEventArgs e)
    {
        var selection = new OpenFileDialog
        {
            Title = "Importer une photo de vêtement",
            Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.webp|Tous les fichiers|*.*",
            CheckFileExists = true
        };
        if (selection.ShowDialog() != true)
            return;

        await ExecuterCaptureAsync(() => _webcam.ImporterAsync(selection.FileName));
    }

    private async Task ExecuterCaptureAsync(Func<Task<PhotoCaptureResult>> capturer)
    {
        try
        {
            var resultat = await capturer();
            AfficherImage(resultat.ImageJpeg);
            EtatTexte.Text = $"Photo enregistrée : {Path.GetFileName(resultat.CheminFichier)}";
            PhotoCaptured?.Invoke(this, new PhotoCapturedEventArgs(resultat));
        }
        catch (Exception ex)
        {
            EtatTexte.Text = $"Capture impossible : {ex.Message}";
        }
    }

    private async void ActualiserApercu(object? sender, EventArgs e)
    {
        if (_lectureEnCours)
            return;
        _lectureEnCours = true;
        try
        {
            var image = await Task.Run(_webcam.LireApercuJpeg);
            if (image is not null)
                AfficherImage(image);
        }
        catch (Exception ex)
        {
            _timer.Stop();
            EtatTexte.Text = $"Flux webcam interrompu : {ex.Message}";
        }
        finally
        {
            _lectureEnCours = false;
        }
    }

    private void AfficherImage(byte[] imageJpeg)
    {
        using var flux = new MemoryStream(imageJpeg, writable: false);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = flux;
        image.EndInit();
        image.Freeze();
        ApercuImage.Source = image;
    }

    private void ArreterApercu()
    {
        _timer.Stop();
        _webcam.ArreterCamera();
    }
}
