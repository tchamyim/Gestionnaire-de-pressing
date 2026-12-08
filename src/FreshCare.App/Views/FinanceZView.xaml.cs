// [T4.8] Junior — Module 4 : code-behind minimal de l'écran Rapport Z
using System.Windows.Controls;
using FreshCare.App.ViewModels;

namespace FreshCare.App.Views;

public partial class FinanceZView : UserControl
{
    public FinanceZView()
    {
        InitializeComponent();

        // Affiche directement le rapport du jour sélectionné (aujourd'hui par défaut).
        // La commande attrape toute erreur (base injoignable…) et l'affiche : zéro crash.
        Loaded += (_, _) =>
        {
            if (DataContext is FinanceZViewModel vm)
            {
                vm.AfficherCommand.Execute(null);
            }
        };
    }
}
