using System.Windows.Controls;
using FreshCare.App.Controls;
using FreshCare.App.ViewModels;

namespace FreshCare.App.Views;

public partial class PhotoSearchView : UserControl
{
    public PhotoSearchView()
    {
        InitializeComponent();
    }

    private void PhotoCapture_PhotoCaptured(object? sender, PhotoCapturedEventArgs e)
    {
        if (DataContext is PhotoSearchViewModel viewModel)
            viewModel.DefinirCapture(e.Resultat);
    }
}
