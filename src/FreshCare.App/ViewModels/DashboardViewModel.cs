// [T4.7] Junior — Module 4 : ViewModel du tableau de bord Fresh & Care
using System.Collections.ObjectModel;
using System.Globalization;
using FreshCare.App.ViewModels.Commun;
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

/// <summary>
/// Alimente DashboardView : 4 KPI, tickets récents, caisse espèces (+ formulaire entrée/sortie),
/// graphique 7 jours, étapes de l'atelier, alertes et aperçu de la grille tarifaire.
/// </summary>
public sealed class DashboardViewModel : ObservableBase
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    private readonly DashboardService _dashboard;
    private readonly CaisseService _caisse;
    private readonly int _employeId;
    private readonly Func<int, Task<bool>>? _ouvrirEncaissement;

    /// <param name="employeId">Employé connecté (session de Josiane) : utilisé pour l'audit des mouvements de caisse.</param>
    /// <param name="ouvrirEncaissement">
    /// Optionnel : ouvre PaymentDialog pour une commande (fourni par la fenêtre principale).
    /// Renvoie true si un paiement a été enregistré. Sans lui, les boutons « Encaisser » sont masqués.
    /// </param>
    public DashboardViewModel(DashboardService dashboard, CaisseService caisse, int employeId,
        Func<int, Task<bool>>? ouvrirEncaissement = null)
    {
        _dashboard = dashboard;
        _caisse = caisse;
        _employeId = employeId;
        _ouvrirEncaissement = ouvrirEncaissement;

        ActualiserCommand = new CommandeAsync(_ => ChargerAsync(), surErreur: AfficherErreur);
        EnregistrerMouvementCommand = new CommandeAsync(_ => EnregistrerMouvementAsync(), surErreur: AfficherErreur);
        EncaisserCommand = new CommandeAsync(
            parametre => EncaisserAsync(parametre as TicketLigne),
            parametre => _ouvrirEncaissement is not null && parametre is TicketLigne { PeutEncaisser: true },
            AfficherErreur);
    }

    // ───────────── En-tête ─────────────
    public string DateDuJour
    {
        get
        {
            string texte = DateTime.Now.ToString("dddd d MMMM yyyy", Francais);
            return char.ToUpper(texte[0], Francais) + texte[1..];
        }
    }

    public string DerniereMiseAJour { get; private set => Definir(ref field, value); } = "Chargement…";

    public bool EstOccupe { get; private set => Definir(ref field, value); }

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

    public bool PeutEncaisser => _ouvrirEncaissement is not null;

    // ───────────── 4 cartes KPI ─────────────
    public string ClientsActifs { get; private set => Definir(ref field, value); } = "—";

    public string TicketsEnCours { get; private set => Definir(ref field, value); } = "—";

    public string ArticlesPrets { get; private set => Definir(ref field, value); } = "—";

    public string ImpayesTotaux { get; private set => Definir(ref field, value); } = "—";

    public string NombreRetards { get; private set => Definir(ref field, value); } = "";

    // ───────────── Caisse espèces ─────────────
    public string SoldeEspeces { get; private set => Definir(ref field, value); } = "—";

    public string Encaissements7Jours { get; private set => Definir(ref field, value); } = "—";

    public string Encaissements30Jours { get; private set => Definir(ref field, value); } = "—";

    /// <summary>Choix « Entrée » / « Sortie » (deux RadioButton liés à EstEntree et EstSortie).</summary>
    public bool EstEntree
    {
        get;
        set
        {
            if (Definir(ref field, value))
            {
                Notifier(nameof(EstSortie));
            }
        }
    } = true;

    public bool EstSortie
    {
        get => !EstEntree;
        set => EstEntree = !value;
    }

    public string MontantMouvement
    {
        get;
        set
        {
            if (Definir(ref field, value))
            {
                Notifier(nameof(ApercuMontant));
            }
        }
    } = "";

    /// <summary>Aperçu en direct de la saisie (« = 15 000 FCFA ») pour éviter les fautes de frappe.</summary>
    public string ApercuMontant => Montants.TryLire(MontantMouvement, out decimal montant) && montant > 0
        ? $"= {montant.EnFcfa}"
        : "";

    public string MotifMouvement { get; set => Definir(ref field, value); } = "";

    public string? MessageCaisse { get; private set => Definir(ref field, value); }

    public bool MessageCaisseEstErreur { get; private set => Definir(ref field, value); }

    // ───────────── Listes affichées ─────────────
    public ObservableCollection<BarreJour> BarresSemaine { get; } = [];

    public ObservableCollection<EtapeAtelierLigne> Etapes { get; } = [];

    public ObservableCollection<TicketLigne> TicketsRecents { get; } = [];

    public ObservableCollection<AlerteLigne> Alertes { get; } = [];

    public ObservableCollection<TarifLigne> ApercuTarifs { get; } = [];

    public ObservableCollection<MouvementLigne> DerniersMouvements { get; } = [];

    public bool AucuneAlerte => Alertes.Count == 0;

    // ───────────── Commandes (boutons) ─────────────
    public CommandeAsync ActualiserCommand { get; }

    public CommandeAsync EnregistrerMouvementCommand { get; }

    public CommandeAsync EncaisserCommand { get; }

    /// <summary>Charge (ou recharge) toutes les données depuis MySQL, en async : l'écran ne se fige pas.</summary>
    public async Task ChargerAsync()
    {
        EstOccupe = true;
        MessageErreur = null;
        try
        {
            StatistiquesDashboard stats = await _dashboard.CalculerStatistiquesAsync();
            decimal solde = await _caisse.CalculerSoldeEspecesAsync();
            IReadOnlyList<MouvementCaisse> mouvements = await _caisse.ObtenirDerniersMouvementsAsync(4);
            IReadOnlyList<TarifReference> tarifs = await _dashboard.ObtenirApercuTarifsAsync(6);

            Appliquer(stats, solde, mouvements, tarifs);
        }
        catch (Exception ex)
        {
            MessageErreur = $"Impossible de charger le tableau de bord : {ex.Message}";
        }
        finally
        {
            EstOccupe = false;
        }
    }

    private void Appliquer(StatistiquesDashboard stats, decimal solde, IReadOnlyList<MouvementCaisse> mouvements,
        IReadOnlyList<TarifReference> tarifs)
    {
        ClientsActifs = stats.ClientsActifs.ToString(Francais);
        TicketsEnCours = stats.TicketsEnCours.ToString(Francais);
        ArticlesPrets = stats.ArticlesPrets.ToString(Francais);
        ImpayesTotaux = stats.ImpayesTotaux.EnFcfa;
        NombreRetards = stats.Retards.Count switch
        {
            0 => "Aucun retard",
            1 => "dont 1 en retard",
            int n => $"dont {n} en retard"
        };

        SoldeEspeces = solde.EnFcfa;
        Encaissements7Jours = stats.Encaissements7Jours.EnFcfa;
        Encaissements30Jours = stats.Encaissements30Jours.EnFcfa;

        Remplacer(BarresSemaine, ConstruireBarres(stats.EncaissementsParJour, DateOnly.FromDateTime(stats.DateCalcul)));
        Remplacer(Etapes, stats.RepartitionAtelier.Select(e => new EtapeAtelierLigne(e.Etape.Libelle, e.Nombre, e.Pourcentage)));
        Remplacer(TicketsRecents, stats.TicketsRecents.Select(VersLigne));
        Remplacer(Alertes, stats.Alertes.Select(VersLigne));
        Remplacer(ApercuTarifs, tarifs.Select(t => new TarifLigne(t.Designation, t.Categorie.ToString(), $"{t.PrixBase.EnFcfa} / pièce")));
        Remplacer(DerniersMouvements, mouvements.Select(VersLigne));
        Notifier(nameof(AucuneAlerte));

        DerniereMiseAJour = $"Mis à jour à {stats.DateCalcul.ToString("HH:mm", Francais)}";
    }

    /// <summary>Hauteur de chaque barre proportionnelle au meilleur jour de la semaine.</summary>
    public static IReadOnlyList<BarreJour> ConstruireBarres(IReadOnlyList<EncaissementJour> jours, DateOnly aujourdhui,
        double hauteurMax = 130)
    {
        decimal max = jours.Count == 0 ? 0m : jours.Max(j => j.Montant);

        return jours
            .Select(j => new BarreJour(
                Jour: Francais.DateTimeFormat.GetAbbreviatedDayName(j.Jour.DayOfWeek),
                Date: j.Jour.ToString("dd/MM", Francais),
                MontantCourt: j.Montant.EnFcfaCourt,
                Hauteur: max == 0m ? 4 : Math.Max(4, (double)(j.Montant / max) * hauteurMax),
                Infobulle: $"{j.Jour.ToString("dddd d MMMM", Francais)} : {j.Montant.EnFcfa} ({j.NombrePaiements} paiement(s))",
                EstAujourdhui: j.Jour == aujourdhui))
            .ToList();
    }

    // ───────────── Formulaire « Entrée / Sortie d'espèces » ─────────────
    private async Task EnregistrerMouvementAsync()
    {
        MessageCaisse = null;

        // Règle n°4 : TryParse, jamais de plantage sur une saisie.
        if (!Montants.TryLire(MontantMouvement, out decimal montant) || montant <= 0)
        {
            AfficherMessageCaisse("Saisissez un montant valide (ex. 5000).", erreur: true);
            return;
        }

        TypeMouvementCaisse type = EstEntree ? TypeMouvementCaisse.Entree : TypeMouvementCaisse.Sortie;
        try
        {
            await _caisse.EnregistrerMouvementCaisseAsync(type, montant, MotifMouvement, _employeId);
            AfficherMessageCaisse($"{type.Libelle} de {montant.EnFcfa} enregistrée.", erreur: false);
            MontantMouvement = "";
            MotifMouvement = "";
            await ChargerAsync();
        }
        catch (MouvementCaisseInvalideException ex)
        {
            AfficherMessageCaisse(ex.Message, erreur: true);
        }
    }

    private async Task EncaisserAsync(TicketLigne? ticket)
    {
        if (ticket is null || _ouvrirEncaissement is null)
        {
            return;
        }

        if (await _ouvrirEncaissement(ticket.CommandeId))
        {
            await ChargerAsync();
        }
    }

    private void AfficherMessageCaisse(string message, bool erreur)
    {
        MessageCaisseEstErreur = erreur;
        MessageCaisse = message;
    }

    private void AfficherErreur(Exception ex) => MessageErreur = $"Erreur inattendue : {ex.Message}";

    // ───────────── Conversion des données métier en lignes affichables ─────────────
    private static TicketLigne VersLigne(TicketResume t)
    {
        (string fond, string texte) = CouleursStatut.Pour(t.Statut);
        return new TicketLigne(t.CommandeId, t.Numero, t.NomClient, t.DateDepot.ToString("dd/MM HH:mm", Francais),
            t.Statut.Libelle, fond, texte, t.MontantTotal.EnFcfa,
            t.ResteAPayer > 0 ? t.ResteAPayer.EnFcfa : "Soldé",
            t.EstExpress, PeutEncaisser: t.ResteAPayer > 0);
    }

    private static AlerteLigne VersLigne(AlerteDashboard a)
    {
        string glyphe = a.Categorie switch
        {
            CategorieAlerte.Retard => "\uE823",  // horloge
            CategorieAlerte.Machine => "\uE90F", // clé de réparation
            _ => "\uE7BA"                        // triangle d'avertissement
        };

        (string couleur, string fond) = a.Niveau switch
        {
            NiveauAlerte.Critique => ("#D64545", "#FDECEC"),
            NiveauAlerte.Attention => ("#B7791F", "#FBF3E1"),
            _ => ("#2F78A8", "#EAF4FB")
        };

        return new AlerteLigne(glyphe, couleur, fond, a.Titre, a.Detail);
    }

    private static MouvementLigne VersLigne(MouvementCaisse m)
    {
        bool entree = m.Type == TypeMouvementCaisse.Entree;
        return new MouvementLigne(m.DateMouvement.ToString("dd/MM HH:mm", Francais), m.Type.Libelle, m.Motif,
            (entree ? "+ " : "- ") + m.Montant.EnFcfa, entree ? "#2E9E5B" : "#B23B3B");
    }
}
