using System.Windows;
using System.Windows.Controls;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

public partial class QualityCheckDialog : Window
{
    private readonly Commande _commande;
    private readonly AtelierService _service;
    private readonly Employe _employe;

    public QualityCheckDialog(Commande commande, AtelierService service, Employe employe)
    {
        InitializeComponent();
        _commande = commande; _service = service; _employe = employe;
        TxtCommande.Text = $"Ticket {commande.Numero} · étape actuelle : {commande.Statut}";
        Loaded += async (_, _) =>
        {
            try
            {
                if (string.IsNullOrWhiteSpace(TxtCintre.Text))
                    TxtCintre.Text = await _service.SuggererProchainCintreAsync();
            }
            catch { /* laisse l'utilisateur saisir manuellement */ }
        };
    }

    private async void Confirmer_Click(object sender, RoutedEventArgs e)
    {
        TxtErreur.Text = string.Empty;
        try
        {
            if (OptionValider.IsChecked == true)
            {
                if (string.IsNullOrWhiteSpace(TxtCintre.Text))
                {
                    TxtErreur.Text = "Saisissez le numéro de cintre avant de valider.";
                    return;
                }
                await _service.ValiderControleQualiteAsync(_commande.Id, TxtCintre.Text, _employe);
            }
            else if (OptionReprise.IsChecked == true)
            {
                if (CmbEtape.SelectedItem is not ComboBoxItem { Tag: string etape } || string.IsNullOrWhiteSpace(TxtMotif.Text))
                {
                    TxtErreur.Text = "Choisissez une étape et saisissez le motif de reprise.";
                    return;
                }
                await _service.RenvoyerEnRepriseAsync(_commande.Id, Enum.Parse<StatutCommande>(etape), TxtMotif.Text, _employe);
            }
            else
            {
                TxtErreur.Text = "Choisissez une décision de contrôle qualité.";
                return;
            }
            DialogResult = true;
        }
        catch (Exception ex) { TxtErreur.Text = ex.Message; }
    }

    private void Fermer_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
