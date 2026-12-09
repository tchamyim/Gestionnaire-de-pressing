using System.Diagnostics;
using System.IO;
using System.Windows;

namespace FreshCare.App;

/// <summary>
/// Ouvre le Portail Commercial B2B Fresh &amp; Care (site local compagnon ou URL web publiée).
/// </summary>
public static class PortailCommercialHelper
{
    public static void OuvrirPortail(string? ancre = null)
    {
        try
        {
            var cheminLocal = TrouverPortailLocal();
            if (cheminLocal is not null)
            {
                var uri = new Uri(cheminLocal).AbsoluteUri + (string.IsNullOrWhiteSpace(ancre) ? "" : $"#{ancre}");
                Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
                return;
            }

            MessageBox.Show(
                "Le portail commercial Fresh & Care est disponible dans le dossier Portail_Commercial_FreshCare\\index.html.",
                "Portail Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Impossible d'ouvrir le portail dans le navigateur : {ex.Message}",
                "Portail Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static string? TrouverPortailLocal()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidat = Path.Combine(dir.FullName, "Portail_Commercial_FreshCare", "index.html");
            if (File.Exists(candidat)) return candidat;
            dir = dir.Parent;
        }
        return null;
    }
}
