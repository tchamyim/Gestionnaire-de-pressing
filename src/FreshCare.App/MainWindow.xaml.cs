using System.Windows;
using FreshCare.App.ViewModels;

namespace FreshCare.App;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    /// <summary>Raccorde les vues aux adaptateurs MySQL, métiers et IA configurés par l'application.</summary>
    public void ConfigurerModules(
        DeliveriesViewModel livraisons,
        PhotoSearchViewModel recherchePhoto,
        NayaViewModel naya)
    {
        VueLivraisons.DataContext = livraisons ?? throw new ArgumentNullException(nameof(livraisons));
        VueRecherchePhoto.DataContext = recherchePhoto ?? throw new ArgumentNullException(nameof(recherchePhoto));
        PanneauNaya.DataContext = naya ?? throw new ArgumentNullException(nameof(naya));
    }
}
