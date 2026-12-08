// [T4.8] Junior — Module 4 : ViewModel de la fenêtre d'encaissement (PaymentDialog)
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using FreshCare.App.Services;
using FreshCare.App.ViewModels.Commun;
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

/// <summary>
/// Encaissement multi-modes d'une commande : saisie validée par TryParse, enregistrement via CaisseService,
/// puis génération AUTOMATIQUE du reçu PDF avec QR code signé HMAC (et envoi de la facture par e-mail en option).
/// </summary>
public sealed class PaiementViewModel : ObservableBase
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    private readonly CaisseService _caisse;
    private readonly IServicePdfQr _pdf;
    private readonly INotificateurEmail? _notificateur;
    private readonly Commande _commande;
    private readonly Client _client;
    private readonly int _employeId;
    private decimal _reste;

    public PaiementViewModel(CaisseService caisse, IServicePdfQr pdf, Commande commande, Client client, int employeId,
        INotificateurEmail? notificateur = null)
    {
        _caisse = caisse;
        _pdf = pdf;
        _commande = commande;
        _client = client;
        _employeId = employeId;
        _notificateur = notificateur;

        Modes =
        [
            new(ModePaiement.Especes, ModePaiement.Especes.Libelle, "Entre dans le tiroir-caisse"),
            new(ModePaiement.MobileMoney, ModePaiement.MobileMoney.Libelle, "MTN MoMo · Orange Money"),
            new(ModePaiement.CarteBancaire, ModePaiement.CarteBancaire.Libelle, "Terminal de paiement"),
            new(ModePaiement.Virement, ModePaiement.Virement.Libelle, "Clients professionnels")
        ];
        ModeSelectionne = Modes[0];

        EncaisserCommand = new CommandeAsync(_ => EncaisserAsync(), _ => !PaiementEnregistre, AfficherErreur);
        ToutSolderCommand = new CommandeRelais(_ => MontantSaisi = _reste.ToString("0.##", Francais), _ => !PaiementEnregistre);
        OuvrirRecuCommand = new CommandeRelais(_ => OuvrirRecu(), _ => CheminRecu is not null);
        EnvoyerFactureCommand = new CommandeAsync(_ => EnvoyerFactureAsync(), _ => EmailDisponible, AfficherErreur);
    }

    // ───────────── Récapitulatif de la commande ─────────────
    public string NumeroCommande => _commande.Numero;

    public string NomClient => _client.ObtenirNomComplet();

    public string TotalCommande => _commande.MontantTotal.EnFcfa;

    public string DejaPaye { get; private set => Definir(ref field, value); } = "—";

    public string ResteAPayer { get; private set => Definir(ref field, value); } = "—";

    public ObservableCollection<MouvementLigne> Historique { get; } = [];

    // ───────────── Saisie ─────────────
    public IReadOnlyList<OptionModePaiement> Modes { get; }

    public OptionModePaiement? ModeSelectionne { get; set => Definir(ref field, value); }

    public string MontantSaisi
    {
        get;
        set
        {
            if (Definir(ref field, value))
            {
                Notifier(nameof(ApercuMontant));
                MessageErreur = null;
            }
        }
    } = "";

    public string ApercuMontant => Montants.TryLire(MontantSaisi, out decimal montant) && montant > 0
        ? $"= {montant.EnFcfa}"
        : "";

    // ───────────── État et messages ─────────────
    public string? MessageErreur
    {
        get;
        private set
        {
            if (Definir(ref field, value))
            {
                Notifier(nameof(AMessageErreur));
            }
        }
    }

    public bool AMessageErreur => !string.IsNullOrEmpty(MessageErreur);

    public string? MessageSucces { get; private set => Definir(ref field, value); }

    public string? MessageEmail { get; private set => Definir(ref field, value); }

    /// <summary>Vrai après un encaissement réussi : la fenêtre affiche alors le panneau « reçu ».</summary>
    public bool PaiementEnregistre
    {
        get;
        private set
        {
            if (Definir(ref field, value))
            {
                Notifier(nameof(SaisieVisible));
                EncaisserCommand.SignalerChangement();
                ToutSolderCommand.SignalerChangement();
            }
        }
    }

    public bool SaisieVisible => !PaiementEnregistre;

    public string? CheminRecu
    {
        get;
        private set
        {
            if (Definir(ref field, value))
            {
                OuvrirRecuCommand.SignalerChangement();
            }
        }
    }

    /// <summary>Le bouton e-mail n'apparaît que si le SMTP est fourni et que le client a une adresse.</summary>
    public bool EmailDisponible => _notificateur is not null && !string.IsNullOrWhiteSpace(_client.Email);

    /// <summary>Si vrai, le reçu PDF s'ouvre tout seul après l'encaissement.</summary>
    public bool OuvrirRecuAutomatiquement { get; set; } = true;

    public CommandeAsync EncaisserCommand { get; }

    public CommandeRelais ToutSolderCommand { get; }

    public CommandeRelais OuvrirRecuCommand { get; }

    public CommandeAsync EnvoyerFactureCommand { get; }

    /// <summary>Charge les paiements déjà reçus (acomptes) et propose le reste à payer comme montant.</summary>
    public async Task InitialiserAsync()
    {
        try
        {
            await RafraichirSoldesAsync();
            MontantSaisi = _reste > 0 ? _reste.ToString("0.##", Francais) : "";
            if (_reste <= 0)
            {
                MessageErreur = "Cette commande est déjà entièrement payée.";
            }
        }
        catch (Exception ex)
        {
            AfficherErreur(ex); // ex. base MySQL injoignable : on l'affiche au lieu de planter
        }
    }

    private async Task EncaisserAsync()
    {
        MessageErreur = null;

        // Règle n°4 : on ne fait jamais confiance à la saisie → TryParse.
        if (!Montants.TryLire(MontantSaisi, out decimal montant) || montant <= 0)
        {
            MessageErreur = "Montant invalide : saisissez un nombre positif, par exemple 5000.";
            return;
        }

        if (ModeSelectionne is null)
        {
            MessageErreur = "Choisissez un mode de paiement.";
            return;
        }

        Paiement paiement;
        try
        {
            paiement = await _caisse.EnregistrerPaiementAsync(_commande.Id, montant, ModeSelectionne.Mode, _employeId);
        }
        catch (PaiementInvalideException ex)
        {
            MessageErreur = ex.Message; // ex. « Le montant dépasse le reste à payer »
            return;
        }

        IReadOnlyList<Paiement> tousLesPaiements = await RafraichirSoldesAsync();
        PaiementEnregistre = true;
        MessageSucces = $"Paiement de {paiement.Montant.EnFcfa} en {paiement.Mode.Libelle} enregistré.";

        // Génération automatique du reçu PDF avec QR code signé HMAC.
        try
        {
            byte[] recu = await _pdf.GenererRecuPaiementPdfAsync(_commande, _client, paiement, tousLesPaiements);
            string nom = $"Recu_{_commande.Numero}_{paiement.DatePaiement:yyyyMMdd-HHmmss}.pdf";
            CheminRecu = await DocumentsLocaux.EnregistrerAsync(recu, DocumentsLocaux.Recus, nom);
            MessageSucces += $" Reçu enregistré dans Documents\\FreshCare\\{DocumentsLocaux.Recus}.";

            if (OuvrirRecuAutomatiquement)
            {
                OuvrirRecu();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // Le paiement est bien enregistré : seul le PDF a échoué (disque plein, dossier protégé…).
            MessageErreur = $"Paiement enregistré, mais le reçu PDF n'a pas pu être créé : {ex.Message}";
        }
    }

    private async Task EnvoyerFactureAsync()
    {
        if (_notificateur is null)
        {
            return;
        }

        MessageEmail = "Envoi en cours…";
        IReadOnlyList<Paiement> paiements = await _caisse.ObtenirPaiementsCommandeAsync(_commande.Id);
        byte[] facture = await _pdf.GenererFacturePdfAsync(_commande, _client, paiements);
        ResultatEnvoiEmail resultat = await _notificateur.EnvoyerFactureAsync(_client, _commande, facture);
        MessageEmail = resultat.Message;
    }

    private void OuvrirRecu()
    {
        if (CheminRecu is not null && !DocumentsLocaux.Ouvrir(CheminRecu))
        {
            MessageErreur = "Le reçu est enregistré mais aucun lecteur PDF n'a pu l'ouvrir.";
        }
    }

    private async Task<IReadOnlyList<Paiement>> RafraichirSoldesAsync()
    {
        IReadOnlyList<Paiement> paiements = await _caisse.ObtenirPaiementsCommandeAsync(_commande.Id);
        decimal dejaPaye = paiements.Sum(p => p.Montant);
        _reste = Math.Max(0m, _commande.MontantTotal - dejaPaye);

        DejaPaye = dejaPaye.EnFcfa;
        ResteAPayer = _reste.EnFcfa;
        Remplacer(Historique, paiements.Select(p => new MouvementLigne(
            p.DatePaiement.ToString("dd/MM HH:mm", Francais), p.Mode.Libelle, "", p.Montant.EnFcfa, "#1E2A35")));
        return paiements;
    }

    private void AfficherErreur(Exception ex) => MessageErreur = $"Erreur inattendue : {ex.Message}";
}
