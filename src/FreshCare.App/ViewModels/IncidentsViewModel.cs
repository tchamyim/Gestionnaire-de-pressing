using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

public sealed class IncidentsViewModel : ViewModelBase
{
    private string _filtreStatut = "Tous";
    private Incident? _incidentSelectionne;
    private string _commandeId = string.Empty;
    private string _articleId = string.Empty;
    private string _description = string.Empty;
    private string _resolution = string.Empty;
    private CategorieIncident _categorie = CategorieIncident.Autre;

    public IncidentService Service { get; }
    public Employe Employe { get; }
    public ObservableCollection<Incident> Incidents { get; } = [];
    public ICollectionView IncidentsFiltres { get; }
    public IReadOnlyList<string> Statuts { get; } = ["Tous", .. Enum.GetNames<StatutIncident>()];
    public IReadOnlyList<CategorieIncident> Categories { get; } = Enum.GetValues<CategorieIncident>();

    public string FiltreStatut { get => _filtreStatut; set { _filtreStatut = value; OnPropertyChanged(); IncidentsFiltres.Refresh(); } }
    public Incident? IncidentSelectionne { get => _incidentSelectionne; set { _incidentSelectionne = value; OnPropertyChanged(); } }
    public string CommandeId { get => _commandeId; set { _commandeId = value; OnPropertyChanged(); } }
    public string ArticleId { get => _articleId; set { _articleId = value; OnPropertyChanged(); } }
    public string Description { get => _description; set { _description = value; OnPropertyChanged(); } }
    public string Resolution { get => _resolution; set { _resolution = value; OnPropertyChanged(); } }
    public CategorieIncident Categorie { get => _categorie; set { _categorie = value; OnPropertyChanged(); } }

    public AsyncRelayCommand RechargerCommand { get; }
    public AsyncRelayCommand CreerCommand { get; }
    public AsyncRelayCommand EnCoursCommand { get; }
    public AsyncRelayCommand ResoudreCommand { get; }

    public IncidentsViewModel(IncidentService service, Employe employe)
    {
        Service = service; Employe = employe;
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
        var liste = await Service.ListerAsync(); Incidents.Clear();
        foreach (var i in liste) Incidents.Add(i);
        IncidentsFiltres.Refresh(); Message = $"{Incidents.Count} incident(s) chargé(s).";
    }

    private async Task CreerAsync()
    {
        if (!int.TryParse(CommandeId, out var commandeId) || commandeId <= 0)
            throw new ArgumentException("Saisissez un identifiant de commande valide.");
        int? articleId = null;
        if (!string.IsNullOrWhiteSpace(ArticleId))
        {
            if (!int.TryParse(ArticleId, out var parsed) || parsed <= 0) throw new ArgumentException("L'identifiant d'article est invalide.");
            articleId = parsed;
        }
        await Service.CreerAsync(commandeId, articleId, Employe, Categorie, Description);
        CommandeId = string.Empty; ArticleId = string.Empty; Description = string.Empty;
        await ChargerAsync();
    }
}
