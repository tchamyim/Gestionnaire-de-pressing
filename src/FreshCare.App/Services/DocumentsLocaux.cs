// [T4.8] Junior — Module 4 : enregistrement et ouverture des PDF (reçus, factures, rapports Z)
using System.Diagnostics;
using System.IO; // obligatoire en WPF : System.IO n'est pas dans les « using » implicites (conflit avec Shapes.Path)

namespace FreshCare.App.Services;

/// <summary>Range les PDF dans « Documents\FreshCare\… » et les ouvre avec le lecteur PDF de Windows.</summary>
public static class DocumentsLocaux
{
    public const string Recus = "Recus";
    public const string Factures = "Factures";
    public const string RapportsZ = "RapportsZ";

    public static string DossierRacine =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "FreshCare");

    /// <summary>Écrit le PDF (async : l'écran ne se fige pas) et renvoie son chemin complet.</summary>
    public static async Task<string> EnregistrerAsync(byte[] pdf, string sousDossier, string nomFichier)
    {
        string dossier = Path.Combine(DossierRacine, sousDossier);
        Directory.CreateDirectory(dossier);

        string chemin = Path.Combine(dossier, NettoyerNom(nomFichier));
        await File.WriteAllBytesAsync(chemin, pdf);
        return chemin;
    }

    /// <summary>Ouvre le fichier avec l'application par défaut. Renvoie false au lieu de planter.</summary>
    public static bool Ouvrir(string chemin)
    {
        try
        {
            Process.Start(new ProcessStartInfo(chemin) { UseShellExecute = true });
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            return false;
        }
    }

    private static string NettoyerNom(string nom) =>
        string.Concat(nom.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
}
