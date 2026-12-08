// [T4.8] Junior — Module 4 : ViewModel de l'écran « Rapports financiers / Clôture Z »
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using FreshCare.App.Services;
using FreshCare.App.ViewModels.Commun;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

/// <summary>Affiche le rapport Z d'une date choisie et l'exporte en PDF (QuestPDF).</summary>
public sealed class FinanceZViewModel : ObservableBase
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    private readonly CaisseService _caisse;
    private readonly IServicePdfQr _pdf;
    private RapportCaisseZ? _rapport;

    public FinanceZViewModel(CaisseService caisse, IServicePdfQr pdf)
    {
        _caisse = caisse;
        _pdf = pdf;

        AfficherCommand = new CommandeAsync(_ => ChargerAsync(), surErreur: AfficherErreur);
        ExporterPdfCommand = new CommandeAsync(_ => ExporterAsync(), _ => _rapport is not null, AfficherErreur);
        JourPrecedentCommand = new CommandeRelais(_ => DecalerJour(-1));
        JourSuivantCommand = new CommandeRelais(_ => DecalerJour(+1), _ => JourSelectionne < DateTime.Today);
        AujourdhuiCommand = new CommandeRelais(_ => JourSelectionne = DateTime.Today);
    }

    /// <summary>Date du rapport. Changer la date recalcule automatiquement le rapport.</summary>
    public DateTime? JourSelectionne
    {
        get;
        set
        {
            if (Definir(ref field, value))
            {
                JourSuivantCommand.SignalerChangement();
                _ = RechargerAsync(); // « _ = » : on lance le calcul sans bloquer l'écran
            }
        }
    } = DateTime.Today;

    /// <summary>Limite du calendrier : pas de rapport Z dans le futur.</summary>
    public DateTime AujourdHui => DateTime.Today;

    public string TitreJour { get; private set => Definir(ref field, value); } = "";

    public string TotalEncaisse { get; private set => Definir(ref field, value); } = "—";

    public string TotalEspeces { get; private set => Definir(ref field, value); } = "—";

    public string TotalElectronique { get; private set => Definir(ref field, value); } = "—";

    public string NombrePaiements { get; private set => Definir(ref field, value); } = "—";

    public string SoldeOuverture { get; private set => Definir(ref field, value); } = "—";

    public string TotalEntrees { get; private set => Definir(ref field, value); } = "—";

    public string TotalSorties { get; private set => Definir(ref field, value); } = "—";

    public string SoldeCloture { get; private set => Definir(ref field, value); } = "—";

    public ObservableCollection<LigneModeZ> LignesParMode { get; } = [];

    public ObservableCollection<MouvementLigne> Mouvements { get; } = [];

    public bool AucunMouvement => Mouvements.Count == 0;

    public string? Message { get; private set => Definir(ref field, value); }

    public bool MessageEstErreur { get; private set => Definir(ref field, value); }

    public CommandeAsync AfficherCommand { get; }

    public CommandeAsync ExporterPdfCommand { get; }

    public CommandeRelais JourPrecedentCommand { get; }

    public CommandeRelais JourSuivantCommand { get; }

    public CommandeRelais AujourdhuiCommand { get; }

    public async Task ChargerAsync()
    {
        Message = null;
        if (JourSelectionne is not DateTime jour)
        {
            AfficherMessage("Choisissez une date.", erreur: true);
            return;
        }

        if (jour.Date > DateTime.Today)
        {
            AfficherMessage("Impossible de clôturer une journée future.", erreur: true);
            return;
        }

        RapportCaisseZ rapport = await _caisse.GenererRapportZAsync(jour);

        // Si l'utilisateur a changé de date pendant le calcul, on ignore ce résultat (le suivant arrive).
        if (JourSelectionne?.Date != jour.Date)
        {
            return;
        }

        _rapport = rapport;
        Appliquer(rapport);
        ExporterPdfCommand.SignalerChangement();
    }

    /// <summary>Recharge sans jamais laisser échapper d'exception (appelé quand la date change).</summary>
    private async Task RechargerAsync()
    {
        try
        {
            await ChargerAsync();
        }
        catch (Exception ex)
        {
            AfficherErreur(ex);
        }
    }

    private void Appliquer(RapportCaisseZ rapport)
    {
        string date = rapport.Jour.ToDateTime(TimeOnly.MinValue).ToString("dddd d MMMM yyyy", Francais);
        TitreJour = char.ToUpper(date[0], Francais) + date[1..];

        TotalEncaisse = rapport.TotalEncaisse.EnFcfa;
        TotalEspeces = rapport.TotalEspeces.EnFcfa;
        TotalElectronique = rapport.TotalElectronique.EnFcfa;
        NombrePaiements = rapport.NombrePaiements.ToString(Francais);
        SoldeOuverture = rapport.SoldeOuvertureEspeces.EnFcfa;
        TotalEntrees = "+ " + rapport.TotalEntrees.EnFcfa;
        TotalSorties = "- " + rapport.TotalSorties.EnFcfa;
        SoldeCloture = rapport.SoldeClotureEspeces.EnFcfa;

        Remplacer(LignesParMode, rapport.DetailParMode.Select(l => new LigneModeZ(
            l.Mode.Libelle,
            l.NombrePaiements,
            l.Montant.EnFcfa,
            rapport.TotalEncaisse == 0 ? "—" : $"{100m * l.Montant / rapport.TotalEncaisse:0} %")));

        Remplacer(Mouvements, rapport.Mouvements.Select(m =>
        {
            bool entree = m.Type == TypeMouvementCaisse.Entree;
            return new MouvementLigne(m.DateMouvement.ToString("HH:mm", Francais), m.Type.Libelle, m.Motif,
                (entree ? "+ " : "- ") + m.Montant.EnFcfa, entree ? "#2E9E5B" : "#B23B3B");
        }));
        Notifier(nameof(AucunMouvement));
    }

    private async Task ExporterAsync()
    {
        if (_rapport is null)
        {
            return;
        }

        try
        {
            byte[] pdf = await _pdf.GenererRapportZPdfAsync(_rapport);
            string chemin = await DocumentsLocaux.EnregistrerAsync(pdf, DocumentsLocaux.RapportsZ,
                $"RapportZ_{_rapport.Jour:yyyy-MM-dd}.pdf");
            AfficherMessage($"Rapport Z exporté : {chemin}", erreur: false);
            DocumentsLocaux.Ouvrir(chemin);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AfficherMessage($"Export impossible : {ex.Message} (le PDF est peut-être ouvert dans un autre logiciel).", erreur: true);
        }
    }

    private void DecalerJour(int jours) => JourSelectionne = (JourSelectionne ?? DateTime.Today).AddDays(jours);

    private void AfficherMessage(string message, bool erreur)
    {
        MessageEstErreur = erreur;
        Message = message;
    }

    private void AfficherErreur(Exception ex) => AfficherMessage($"Erreur inattendue : {ex.Message}", erreur: true);
}
