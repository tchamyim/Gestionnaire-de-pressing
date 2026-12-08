// [T4.9] Junior — Module 4 : ViewModel du vérificateur d'authenticité des QR codes
using System.Collections.ObjectModel;
using System.Globalization;
using FreshCare.App.ViewModels.Commun;
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

/// <summary>Les trois états possibles de l'écran.</summary>
public enum EtatVerification { EnAttente, Authentique, Falsifie }

/// <summary>Une ligne de l'historique des vérifications de la session.</summary>
public sealed record VerificationLigne(string Heure, string Reference, string Resultat, string Couleur);

/// <summary>
/// Colle/scanne un QR code (ou le lit dans une image) → VerificationQrService recalcule le HMAC-SHA256
/// et contrôle la base MySQL → bandeau VERT « Document authentique » ou ROUGE « ALERTE : Document falsifié ».
/// Chaque vérification est tracée (VERIF_QRCODE) dans le journal d'audit.
/// </summary>
public sealed class QrVerifyViewModel : ObservableBase
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    private readonly VerificationQrService _verification;
    private readonly int _employeId;

    public QrVerifyViewModel(VerificationQrService verification, int employeId)
    {
        _verification = verification;
        _employeId = employeId;

        VerifierCommand = new CommandeAsync(_ => VerifierAsync(), _ => !string.IsNullOrWhiteSpace(TexteQr), AfficherErreur);
        EffacerCommand = new CommandeRelais(_ => Effacer());
    }

    /// <summary>Contenu du QR : collé, tapé par un lecteur USB (qui agit comme un clavier) ou lu dans une image.</summary>
    public string TexteQr
    {
        get;
        set
        {
            if (Definir(ref field, value))
            {
                VerifierCommand.SignalerChangement();
            }
        }
    } = "";

    public EtatVerification Etat
    {
        get;
        private set
        {
            if (Definir(ref field, value))
            {
                Notifier(nameof(EstEnAttente));
                Notifier(nameof(EstAuthentique));
                Notifier(nameof(EstFalsifie));
            }
        }
    } = EtatVerification.EnAttente;

    public bool EstEnAttente => Etat == EtatVerification.EnAttente;

    public bool EstAuthentique => Etat == EtatVerification.Authentique;

    public bool EstFalsifie => Etat == EtatVerification.Falsifie;

    // ───────────── Détail du document authentique ─────────────
    public string TypeDocument { get; private set => Definir(ref field, value); } = "";

    public string Numero { get; private set => Definir(ref field, value); } = "";

    public string Client { get; private set => Definir(ref field, value); } = "";

    public string Montant { get; private set => Definir(ref field, value); } = "";

    public string DateDocument { get; private set => Definir(ref field, value); } = "";

    public string ModePaiement { get; private set => Definir(ref field, value); } = "";

    public bool ModeVisible { get; private set => Definir(ref field, value); }

    public string StatutReel { get; private set => Definir(ref field, value); } = "";

    public string StatutFond { get; private set => Definir(ref field, value); } = "#EAF4FB";

    public string StatutTexte { get; private set => Definir(ref field, value); } = "#2F78A8";

    public string ResteAPayer { get; private set => Definir(ref field, value); } = "";

    /// <summary>Pourquoi le document est refusé (signature fausse, absent de la base, montant modifié…).</summary>
    public string RaisonAlerte { get; private set => Definir(ref field, value); } = "";

    /// <summary>Information neutre (ex. « aucun QR code trouvé dans l'image »).</summary>
    public string? MessageInfo { get; private set => Definir(ref field, value); }

    public ObservableCollection<VerificationLigne> Historique { get; } = [];

    public CommandeAsync VerifierCommand { get; }

    public CommandeRelais EffacerCommand { get; }

    /// <summary>Point d'entrée pour une image (fichier, presse-papiers ou webcam de Dorcas) déjà décodée.</summary>
    public async Task VerifierTexteAsync(string texte)
    {
        TexteQr = texte.Trim();
        try
        {
            await VerifierAsync();
        }
        catch (Exception ex)
        {
            AfficherErreur(ex); // jamais de plantage, même si la base est injoignable
        }
    }

    /// <summary>L'image a été lue mais ne contient aucun QR code exploitable.</summary>
    public void SignalerImageSansQr(string source)
    {
        Etat = EtatVerification.EnAttente;
        MessageInfo = $"Aucun QR code lisible dans {source}. Rapprochez/recadrez l'image ou collez le texte du QR.";
    }

    private async Task VerifierAsync()
    {
        MessageInfo = null;
        try
        {
            DocumentVerifie document = await _verification.VerifierAsync(TexteQr, _employeId);
            AfficherAuthentique(document);
            AjouterHistorique(document.NumeroCommande, "Authentique", "#2E9E5B");
        }
        catch (QrCodeFalsifieException ex)
        {
            RaisonAlerte = ex.Message;
            Etat = EtatVerification.Falsifie;
            AjouterHistorique(ExtraireReference(TexteQr), "FALSIFIÉ", "#D64545");
        }
    }

    private void AfficherAuthentique(DocumentVerifie document)
    {
        TypeDocument = document.Type == TypeDocumentQr.Recu ? "Reçu de paiement" : "Facture";
        Numero = document.NumeroCommande;
        Client = document.NomClient;
        Montant = document.Montant.EnFcfa;
        DateDocument = document.DateDocument.ToString("dd/MM/yyyy 'à' HH:mm", Francais);
        ModeVisible = document.ModePaiement is not null;
        ModePaiement = document.ModePaiement ?? "";
        StatutReel = document.StatutReel.Libelle;
        (StatutFond, StatutTexte) = CouleursStatut.Pour(document.StatutReel);
        ResteAPayer = document.ResteAPayer > 0 ? document.ResteAPayer.EnFcfa : "Commande soldée";
        Etat = EtatVerification.Authentique;
    }

    private void Effacer()
    {
        TexteQr = "";
        MessageInfo = null;
        Etat = EtatVerification.EnAttente;
    }

    private void AjouterHistorique(string reference, string resultat, string couleur)
    {
        Historique.Insert(0, new VerificationLigne(DateTime.Now.ToString("HH:mm:ss", Francais), reference, resultat, couleur));
        while (Historique.Count > 8)
        {
            Historique.RemoveAt(Historique.Count - 1);
        }
    }

    /// <summary>Numéro de commande lisible dans un QR (même falsifié) pour l'historique.</summary>
    private static string ExtraireReference(string texte)
    {
        string[] champs = (texte ?? "").Split('|');
        return champs.Length > 2 && champs[2].Length is > 0 and <= 30 ? champs[2] : "QR inconnu";
    }

    private void AfficherErreur(Exception ex)
    {
        Etat = EtatVerification.EnAttente;
        MessageInfo = $"Vérification impossible (base de données injoignable ?) : {ex.Message}";
    }
}
