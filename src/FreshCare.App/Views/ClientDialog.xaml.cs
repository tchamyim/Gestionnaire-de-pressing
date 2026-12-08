using System.Globalization;
using System.Windows;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Services;

namespace FreshCare.App.Views;

/// <summary>
/// Dialogue WPF d'ajout et de modification de client Particulier ou Professionnel (T2.7).
/// Validation complète sans plantage via TryParse.
/// </summary>
public partial class ClientDialog : Window
{
    private readonly ClientService _clientService;
    private readonly Client? _clientExistant;

    public ClientDialog(ClientService clientService, Client? clientExistant = null)
    {
        InitializeComponent();
        _clientService = clientService;
        _clientExistant = clientExistant;

        if (_clientExistant is not null)
            ChargerClientExistant(_clientExistant);
    }

    private void ChargerClientExistant(Client client)
    {
        TxtTitre.Text = $"Modifier — {client.ObtenirNomComplet()}";
        RbParticulier.IsEnabled = false;
        RbProfessionnel.IsEnabled = false;

        if (client is ClientProfessionnel pro)
        {
            RbProfessionnel.IsChecked = true;
            TxtRaisonSociale.Text = pro.RaisonSociale;
            TxtNomContact.Text = pro.Nom;
            TxtNiu.Text = pro.NumeroContribuable;
            TxtRemisePourcent.Text = (pro.TauxRemiseNegocie * 100m).ToString("0.##", CultureInfo.InvariantCulture);
            TxtPlafondCredit.Text = pro.PlafondCredit.ToString("0", CultureInfo.InvariantCulture);
        }
        else if (client is ClientParticulier part)
        {
            RbParticulier.IsChecked = true;
            TxtNomPart.Text = part.Nom;
            TxtPrenom.Text = part.Prenom;
            TxtPointsFidelite.Text = part.PointsFidelite.ToString(CultureInfo.InvariantCulture);
        }

        TxtTelephone.Text = client.Telephone;
        TxtWhatsApp.Text = client.WhatsApp ?? string.Empty;
        TxtEmail.Text = client.Email ?? string.Empty;
        TxtRue.Text = client.Adresse.Rue;
        TxtQuartier.Text = client.Adresse.Quartier;
        TxtVille.Text = client.Adresse.Ville;
        TxtRepere.Text = client.Adresse.Repere ?? string.Empty;
        TxtPreferences.Text = client.PreferencesLavage ?? string.Empty;
    }

    private void TypeClient_Changed(object sender, RoutedEventArgs e)
    {
        if (PanelParticulier is null || PanelProfessionnel is null)
            return;

        var estPro = RbProfessionnel.IsChecked == true;
        PanelParticulier.Visibility = estPro ? Visibility.Collapsed : Visibility.Visible;
        PanelProfessionnel.Visibility = estPro ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void BtnEnregistrer_Click(object sender, RoutedEventArgs e)
    {
        BannerErreur.Visibility = Visibility.Collapsed;

        try
        {
            if (string.IsNullOrWhiteSpace(TxtTelephone.Text))
                throw new InvalidOperationException("Le numéro de téléphone est obligatoire.");

            var adresse = new Adresse(
                TxtRue.Text.Trim(),
                TxtQuartier.Text.Trim(),
                string.IsNullOrWhiteSpace(TxtVille.Text) ? "Yaoundé" : TxtVille.Text.Trim(),
                string.IsNullOrWhiteSpace(TxtRepere.Text) ? null : TxtRepere.Text.Trim());

            Client clientResultat;

            if (RbProfessionnel.IsChecked == true)
            {
                if (string.IsNullOrWhiteSpace(TxtRaisonSociale.Text))
                    throw new InvalidOperationException("La raison sociale est obligatoire.");
                if (string.IsNullOrWhiteSpace(TxtNomContact.Text))
                    throw new InvalidOperationException("Le nom du contact est obligatoire.");
                if (string.IsNullOrWhiteSpace(TxtNiu.Text))
                    throw new InvalidOperationException("Le numéro contribuable (NIU) est obligatoire.");

                if (!TryParseDecimalFlexible(TxtRemisePourcent.Text, out var remisePourcent) || remisePourcent < 0m || remisePourcent > 25m)
                    throw new InvalidOperationException("Le taux de remise négocié doit être un nombre entre 0 et 25 %.");

                if (!TryParseDecimalFlexible(TxtPlafondCredit.Text, out var plafond) || plafond < 0m)
                    throw new InvalidOperationException("Le plafond de crédit doit être un montant positif ou nul.");

                var pro = _clientExistant as ClientProfessionnel ?? new ClientProfessionnel
                {
                    Nom = TxtNomContact.Text,
                    RaisonSociale = TxtRaisonSociale.Text,
                    NumeroContribuable = TxtNiu.Text,
                    Telephone = TxtTelephone.Text
                };

                pro.Nom = TxtNomContact.Text;
                pro.RaisonSociale = TxtRaisonSociale.Text;
                pro.NumeroContribuable = TxtNiu.Text;
                pro.TauxRemiseNegocie = remisePourcent / 100m;
                pro.PlafondCredit = plafond;
                clientResultat = pro;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(TxtNomPart.Text))
                    throw new InvalidOperationException("Le nom du client est obligatoire.");
                if (string.IsNullOrWhiteSpace(TxtPrenom.Text))
                    throw new InvalidOperationException("Le prénom du client est obligatoire.");
                if (!int.TryParse(TxtPointsFidelite.Text.Trim(), out var points) || points < 0)
                    throw new InvalidOperationException("Les points de fidélité doivent être un entier positif ou nul.");

                var part = _clientExistant as ClientParticulier ?? new ClientParticulier
                {
                    Nom = TxtNomPart.Text,
                    Prenom = TxtPrenom.Text,
                    Telephone = TxtTelephone.Text
                };

                part.Nom = TxtNomPart.Text;
                part.Prenom = TxtPrenom.Text;
                part.PointsFidelite = points;
                clientResultat = part;
            }

            clientResultat.Telephone = TxtTelephone.Text;
            clientResultat.WhatsApp = TxtWhatsApp.Text;
            clientResultat.Email = TxtEmail.Text;
            clientResultat.Adresse = adresse;
            clientResultat.PreferencesLavage = TxtPreferences.Text;

            if (_clientExistant is null)
                await _clientService.AjouterClientAsync(clientResultat);
            else
                await _clientService.MettreAJourClientAsync(clientResultat);

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            TxtErreur.Text = ex.Message;
            BannerErreur.Visibility = Visibility.Visible;
        }
    }

    private void BtnAnnuler_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private static bool TryParseDecimalFlexible(string? saisie, out decimal resultat)
    {
        var normalise = (saisie ?? string.Empty).Trim().Replace(',', '.');
        return decimal.TryParse(normalise, NumberStyles.Number, CultureInfo.InvariantCulture, out resultat);
    }
}
