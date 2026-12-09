using System.Diagnostics;
using System.IO;
using System.Windows;

namespace FreshCare.App;

/// <summary>
/// Ouvre le Portail Commercial B2B Fresh &amp; Care (site local compagnon ou URL web publiée).
/// </summary>
public static class PortailCommercialHelper
{
    public const string UrlPortailOfficiel = "https://luxury-platypus-4461ff.netlify.app/";

    public static void OuvrirPortail(string? ancre = null)
    {
        try
        {
            var suffixe = string.IsNullOrWhiteSpace(ancre) ? "" : $"#{ancre}";

            // 1. Ouvre d'abord le vrai site web en ligne (Netlify) si Internet est disponible
            if (System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())
            {
                Process.Start(new ProcessStartInfo(UrlPortailOfficiel + suffixe) { UseShellExecute = true });
                return;
            }

            // 2. Secours hors-ligne : ouvre le portail local s'il est présent sur le poste
            var cheminLocal = TrouverPortailLocal();
            if (cheminLocal is not null)
            {
                var uri = new Uri(cheminLocal).AbsoluteUri + suffixe;
                Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
                return;
            }

            Process.Start(new ProcessStartInfo(UrlPortailOfficiel + suffixe) { UseShellExecute = true });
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
