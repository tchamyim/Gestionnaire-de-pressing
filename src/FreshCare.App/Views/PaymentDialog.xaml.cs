// [T4.8] Junior — Module 4 : code-behind de la fenêtre d'encaissement
using System.Windows;
using FreshCare.App.ViewModels;

namespace FreshCare.App.Views;

public partial class PaymentDialog : Window
{
    public PaymentDialog(PaiementViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;

        Loaded += async (_, _) =>
        {
            await vm.InitialiserAsync();
            ChampMontant.Focus();
            ChampMontant.SelectAll();
        };
    }

    /// <summary>
    /// Ouvre la fenêtre en mode modal (l'écran derrière est bloqué) et indique si un paiement a été enregistré.
    /// Exemple (MainWindow / NewOrderView) : <c>if (PaymentDialog.Afficher(this, vm)) await RafraichirAsync();</c>
    /// </summary>
    public static bool Afficher(Window? proprietaire, PaiementViewModel vm)
    {
        var fenetre = new PaymentDialog(vm);
        if (proprietaire is not null)
        {
            fenetre.Owner = proprietaire;
        }
        else
        {
            fenetre.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        fenetre.ShowDialog();
        return vm.PaiementEnregistre;
    }
}
