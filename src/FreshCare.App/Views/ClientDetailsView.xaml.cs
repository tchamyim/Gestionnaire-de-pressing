using System.Windows;
using System.Windows.Controls;
using FreshCare.App.Services;
using FreshCare.Core.Modele.Clients;

using FreshCare.Core.Services;

namespace FreshCare.App.Views;

/// <summary>
/// Fiche détaillée d'un client en 2 colonnes avec historique des dépôts (T2.7).
/// </summary>
public partial class ClientDetailsView : UserControl
{
    private readonly Client _client;
    private readonly ClientService _clientService;

    public event Action? RetourDemande;

    public ClientDetailsView(Client client, ClientService? clientService = null)
    {
        InitializeComponent();
        _client = client;
        _clientService = clientService ?? DemoAppContext.Instance.ClientService;
        Loaded += async (_, _) =>
        {
            try { await ChargerFicheAsync(); }
            catch (Exception ex) { MessageBox.Show($"Erreur lors du chargement de la fiche client : {ex.Message}", "Fresh & Care", MessageBoxButton.OK, MessageBoxImage.Warning); }
        };
    }

    private async Task ChargerFicheAsync()
    {
        TxtNomHeader.Text = _client.ObtenirNomComplet();
        TxtTypeBadge.Text = _client is ClientProfessionnel ? "CLIENT PROFESSIONNEL" : "CLIENT PARTICULIER";
        TxtTel.Text = _client.Telephone;
        TxtContactSec.Text = $"WhatsApp : {_client.WhatsApp ?? "-"} | E-mail : {_client.Email ?? "-"}";
        TxtAdresse.Text = _client.Adresse.ToString();
        TxtPreferences.Text = string.IsNullOrWhiteSpace(_client.PreferencesLavage)
            ? "Aucune préférence particulière enregistrée."
            : _client.PreferencesLavage;

        TxtConditions.Text = _client switch
        {
            ClientParticulier part => $"{part.PointsFidelite} point(s) de fidélité — Remise actuelle : {part.CalculerTauxRemise():P0}",
            ClientProfessionnel pro => $"NIU : {pro.NumeroContribuable} · Remise négociée : {pro.TauxRemiseNegocie:P0} · Plafond crédit : {pro.PlafondCredit:N0} FCFA",
            _ => "-"
        };

        var svc = _clientService;
        var historique = await svc.ObtenirHistoriqueCommandesAsync(_client.Id);
        var depense = await svc.CalculerTotalDepenseAsync(_client.Id);
        var impaye = await svc.CalculerEncoursClientAsync(_client.Id);

        TxtTotalDepense.Text = $"{depense:N0} FCFA";
        TxtSoldeImpaye.Text = $"{impaye:N0} FCFA";

        ListeHistorique.ItemsSource = historique.Select(c => new
        {
            c.Numero,
            Statut = c.Statut.ToString(),
            SousTitre = $"Dépôt : {c.DateDepot:dd/MM/yyyy HH:mm} · {c.Articles.Count} article(s) · {(c.EstExpress ? "Express 24h" : "Normal 48h")}",
            MontantTotalTexte = $"{c.MontantTotal:N0} FCFA",
            ResteTexte = c.ResteAPayer > 0m ? $"Reste : {c.ResteAPayer:N0} FCFA" : "Soldée"
        }).ToList();
    }

    private void BtnRetour_Click(object sender, RoutedEventArgs e)
    {
        if (RetourDemande is not null)
        {
            RetourDemande.Invoke();
            return;
        }

        Window.GetWindow(this)?.Close();
    }
}
