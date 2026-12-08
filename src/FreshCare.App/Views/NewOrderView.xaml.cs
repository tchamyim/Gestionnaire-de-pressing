using System.IO;
using System.Windows;
using System.Windows.Controls;
using FreshCare.App.Services;
using FreshCare.App.ViewModels;
using Microsoft.Win32;

namespace FreshCare.App.Views;

/// <summary>
/// Vue WPF de création de dépôt avec panier d'articles polymorphes (T2.9).
/// </summary>
public partial class NewOrderView : UserControl
{
    public NewOrderViewModel ViewModel { get; }

    public NewOrderView()
    {
        InitializeComponent();
        ViewModel = new NewOrderViewModel(
            DemoAppContext.Instance.ClientService,
            DemoAppContext.Instance.TarifService,
            DemoAppContext.Instance.PressingService);
        DataContext = ViewModel;
        Loaded += async (_, _) => await ViewModel.InitialiserAsync();
    }

    private void BtnJoindrePhoto_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Sélectionner une photo de vêtement",
            Filter = "Images (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
        };

        if (dialog.ShowDialog() == true)
        {
            ViewModel.CheminPhotoTemp = dialog.FileName;
            TxtPhotoStatut.Text = $"Photo jointe : {Path.GetFileName(dialog.FileName)}";
        }
    }
}
