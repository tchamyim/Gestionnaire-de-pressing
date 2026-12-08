using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

public sealed record CommandeChoixIncident(int Id, string Libelle);

public sealed class IncidentsViewModel : ViewModelBase
{
    private readonly IRepository<Commande>? _repoCommandes;
    private string _filtreStatut = "Tous";
    private Incident? _incidentSelectionne;
    private CommandeChoixIncident? _commandeSelectionnee;
    private string _description = string.Empty;
    private string _resolution = string.Empty;
    private CategorieIncident _categorie = CategorieIncident.Autre;

    public IncidentService Service { get; }
    public Employe Employe { get; }
    public ObservableCollection<Incident> Incidents { get; } = [];
    public ObservableCollection<CommandeChoixIncident> CommandesDisponibles { get; } = [];
    public ICollectionView IncidentsFiltres { get; }
    public IReadOnlyList<string> Statuts { get; } = ["Tous", .. Enum.GetNames<StatutIncident>()];
    public IReadOnlyList<CategorieIncident> Categories { get; } = Enum.GetValues<CategorieIncident>();

    public string FiltreStatut { get => _filtreStatut; set { _filtreStatut = value; OnPropertyChanged(); IncidentsFiltres.Refresh(); } }
    public Incident? IncidentSelectionne { get => _incidentSelectionne; set { _incidentSelectionne = value; OnPropertyChanged(); } }
    public CommandeChoixIncident? CommandeSelectionnee { get => _commandeSelectionnee; set { _commandeSelectionnee = value; OnPropertyChanged(); } }
    public string Description { get => _description; set { _description = value; OnPropertyChanged(); } }
    public string Resolution { get => _resolution; set { _resolution = value; OnPropertyChanged(); } }
    public CategorieIncident Categorie { get => _categorie; set { _categorie = value; OnPropertyChanged(); } }

    public AsyncRelayCommand RechargerCommand { get; }
    public AsyncRelayCommand CreerCommand { get; }
    public AsyncRelayCommand EnCoursCommand { get; }
    public AsyncRelayCommand ResoudreCommand { get; }

    public IncidentsViewModel(IncidentService service, Employe employe, IRepository<Commande>? repoCommandes = null)
    {
        Service = service;
        Employe = employe;
        _repoCommandes = repoCommandes;
        IncidentsFiltres = CollectionViewSource.GetDefaultView(Incidents);
        IncidentsFiltres.Filter = item => item is Incident i && (FiltreStatut == "Tous" || i.Statut.ToString() == FiltreStatut);
        RechargerCommand = new(_ => ChargerAsync(), onError: SignalerErreur);
        CreerCommand = new(_ => CreerAsync(), onError: SignalerErreur);
        EnCoursCommand = new(async p => { if (p is Incident i) { await Service.MarquerEnCoursAsync(i.Id, Employe); await ChargerAsync(); } },
            p => p is Incident i && i.Statut == StatutIncident.Ouvert, SignalerErreur);
        ResoudreCommand = new(async p => { if (p is Incident i) { await Service.ResoudreAsync(i.Id, Resolution, Employe); Resolution = string.Empty; await ChargerAsync(); } },
            p => p is Incident i && i.Statut != StatutIncident.Resolu && !string.IsNullOrWhiteSpace(Resolution), SignalerErreur);
    }

    public async Task ChargerAsync()
    {
        var liste = await Service.ListerAsync();
        Incidents.Clear();
        foreach (var i in liste) Incidents.Add(i);
        IncidentsFiltres.Refresh();

        if (_repoCommandes is not null)
        {
            var commandes = (await _repoCommandes.ListerToutAsync()).OrderByDescending(c => c.DateDepot).ToList();
            var idAvant = CommandeSelectionnee?.Id;
            CommandesDisponibles.Clear();
            foreach (var c in commandes)
                CommandesDisponibles.Add(new CommandeChoixIncident(c.Id, $"{c.Numero} — {c.NomClient} ({c.Statut})"));
            CommandeSelectionnee = CommandesDisponibles.FirstOrDefault(x => x.Id == idAvant) ?? CommandesDisponibles.FirstOrDefault();
        }

        Message = $"{Incidents.Count} incident(s) chargé(s).";
    }

    private async Task CreerAsync()
    {
        if (CommandeSelectionnee is null)
            throw new ArgumentException("Veuillez sélectionner une commande concernée dans la liste déroulante.");
        if (string.IsNullOrWhiteSpace(Description))
            throw new ArgumentException("Veuillez décrire le problème avant d'enregistrer l'incident.");

        await Service.CreerAsync(CommandeSelectionnee.Id, null, Employe, Categorie, Description.Trim());
        Description = string.Empty;
        await ChargerAsync();
        Message = $"Incident enregistré pour {CommandeSelectionnee.Libelle}.";
    }
}
