using System.Windows;
using FreshCare.App.ViewModels;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Modele;

namespace FreshCare.App;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    /// <summary>Raccorde les vues à la session employé et charge les données de départ.</summary>
    public async Task ConfigurerModulesAsync(
        DeliveriesViewModel livraisons,
        PhotoSearchViewModel recherchePhoto,
        NayaViewModel naya,
        SessionEmploye session)
    {
        VueLivraisons.DataContext = livraisons ?? throw new ArgumentNullException(nameof(livraisons));
        VueRecherchePhoto.DataContext = recherchePhoto ?? throw new ArgumentNullException(nameof(recherchePhoto));
        PanneauNaya.DataContext = naya ?? throw new ArgumentNullException(nameof(naya));
        ArgumentNullException.ThrowIfNull(session);
        SessionText.Text = $"{session.NomComplet} · {RoleLabel(session.Role)}";
        PanneauNaya.Visibility = session.Role == RoleEmploye.Livreur ? Visibility.Collapsed : Visibility.Visible;
        RecherchePhotoTab.Visibility = session.Role == RoleEmploye.Livreur ? Visibility.Collapsed : Visibility.Visible;
        await livraisons.ChargerAsync();
    }

    private static string RoleLabel(RoleEmploye role) => role switch
    {
        RoleEmploye.Admin => "Administrateur",
        RoleEmploye.Reception => "Réception",
        RoleEmploye.Atelier => "Atelier",
        RoleEmploye.Livreur => "Livreur",
        _ => role.ToString()
    };
}
