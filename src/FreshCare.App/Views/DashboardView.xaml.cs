// [T4.7] Junior — Module 4 : code-behind minimal (toute la logique est dans DashboardViewModel)
using System.Windows.Controls;
using FreshCare.App.ViewModels;

namespace FreshCare.App.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();

        // À chaque affichage de l'écran, on recharge les chiffres depuis MySQL (async : pas d'écran figé).
        Loaded += async (_, _) =>
        {
            if (DataContext is DashboardViewModel vm)
            {
                await vm.ChargerAsync();
            }
        };
    }
}
