using System.Collections.ObjectModel;
using FreshCare.App.Configuration;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

public sealed record LivreurOption(int Id, string NomComplet);

/// <summary>
/// État de l'écran de planification et de la tournée quotidienne du livreur.
/// </summary>
public sealed class DeliveriesViewModel : ViewModelBase
{
    private readonly LivraisonService _service;
    private readonly ILivraisonViewDataProvider _donnees;
    private readonly int _employeConnecteId;
    private readonly bool _estLivreur;
    private string _message = "";
    private string _adresseRue = "";
    private string _quartier = "";
    private string _ville = "Yaoundé";
    private string _repere = "";
    private string _creneau = "09:00-11:00";
    private string _preuveOuCommentaire = "";
    private DateTime? _datePrevue = DateTime.Today.AddDays(1);
    private DateTime? _dateFiltreMissions = DateTime.Today;
    private int? _clientId;
    private int? _commandeId;
    private TypeMissionLivraison _typeMission = TypeMissionLivraison.Livraison;
    private LivreurOption? _livreurSelectionne;
    private Livraison? _missionSelectionnee;
    private decimal? _resteAPayerSelectionne;
    private bool _estOccupe;

    public ObservableCollection<Livraison> Missions { get; } = [];
    public ObservableCollection<LivreurOption> LivreursActifs { get; } = [];
    public IReadOnlyList<TypeMissionLivraison> TypesMission { get; } = Enum.GetValues<TypeMissionLivraison>();
    public string? PhotoStorageDirectory { get; } = PhotoStorageSettings.ResolveDirectory();
    public bool EstLivreur => _estLivreur;
    public bool PeutChoisirLivreur => !_estLivreur;

    public AsyncRelayCommand ActualiserCommand { get; }
    public AsyncRelayCommand PlanifierCommand { get; }
    public AsyncRelayCommand DemarrerCommand { get; }
    public AsyncRelayCommand ConfirmerCommand { get; }
    public AsyncRelayCommand ClientAbsentCommand { get; }

    public string Message { get => _message; private set => SetProperty(ref _message, value); }
    public string AdresseRue { get => _adresseRue; set => SetProperty(ref _adresseRue, value); }
    public string Quartier { get => _quartier; set => SetProperty(ref _quartier, value); }
    public string Ville { get => _ville; set => SetProperty(ref _ville, value); }
    public string Repere { get => _repere; set => SetProperty(ref _repere, value); }
    public string Creneau { get => _creneau; set => SetProperty(ref _creneau, value); }
    public string PreuveOuCommentaire { get => _preuveOuCommentaire; set => SetProperty(ref _preuveOuCommentaire, value); }
    public DateTime? DatePrevue { get => _datePrevue; set => SetProperty(ref _datePrevue, value); }
    public DateTime? DateFiltreMissions { get => _dateFiltreMissions; set => SetProperty(ref _dateFiltreMissions, value); }
    public int? ClientId { get => _clientId; set => SetProperty(ref _clientId, value); }
    public int? CommandeId { get => _commandeId; set => SetProperty(ref _commandeId, value); }
    public TypeMissionLivraison TypeMission { get => _typeMission; set => SetProperty(ref _typeMission, value); }
    public LivreurOption? LivreurSelectionne { get => _livreurSelectionne; set => SetProperty(ref _livreurSelectionne, value); }
    public Livraison? MissionSelectionnee
    {
        get => _missionSelectionnee;
        set
        {
            if (!SetProperty(ref _missionSelectionnee, value))
                return;
            _ = ChargerResteAPayerAsync(value);
            RafraichirCommandes();
        }
    }
    public decimal? ResteAPayerSelectionne
    {
        get => _resteAPayerSelectionne;
        private set => SetProperty(ref _resteAPayerSelectionne, value);
    }
    public bool EstOccupe
    {
        get => _estOccupe;
        private set
        {
            if (!SetProperty(ref _estOccupe, value))
                return;
            RafraichirCommandes();
        }
    }

    public DeliveriesViewModel(
        LivraisonService service,
        ILivraisonViewDataProvider donnees,
        int employeConnecteId,
        RoleEmploye role)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _donnees = donnees ?? throw new ArgumentNullException(nameof(donnees));
        if (employeConnecteId <= 0)
            throw new ArgumentOutOfRangeException(nameof(employeConnecteId));
        _employeConnecteId = employeConnecteId;
        _estLivreur = role == RoleEmploye.Livreur;

        ActualiserCommand = new AsyncRelayCommand(ActualiserAsync, () => !EstOccupe);
        PlanifierCommand = new AsyncRelayCommand(PlanifierAsync, () => !EstLivreur && !EstOccupe);
        DemarrerCommand = new AsyncRelayCommand(DemarrerAsync, () => EstLivreur && MissionSelectionnee is not null && !EstOccupe);
        ConfirmerCommand = new AsyncRelayCommand(ConfirmerAsync, () => EstLivreur && MissionSelectionnee is not null && !EstOccupe);
        ClientAbsentCommand = new AsyncRelayCommand(ClientAbsentAsync, () => EstLivreur && MissionSelectionnee is not null && !EstOccupe);
    }

    public async Task ChargerAsync()
    {
        EstOccupe = true;
        try
        {
            if (!EstLivreur)
            {
                LivreursActifs.Clear();
                foreach (var livreur in await _donnees.ListerLivreursActifsAsync())
                    LivreursActifs.Add(new LivreurOption(livreur.Id, livreur.NomComplet));
                LivreurSelectionne ??= LivreursActifs.FirstOrDefault();
            }
            await ActualiserAsync();
        }
        finally
        {
            EstOccupe = false;
            RafraichirCommandes();
        }
    }

    private async Task ActualiserAsync()
    {
        EstOccupe = true;
        try
        {
            var missions = EstLivreur
                ? await _service.ListerMissionsParLivreurAsync(_employeConnecteId, DateFiltreMissions ?? DateTime.Today)
                : await _service.ListerMissionsAsync(DateFiltreMissions ?? DateTime.Today);
            Missions.Clear();
            foreach (var mission in missions)
                Missions.Add(mission);
            Message = $"{missions.Count} mission(s) pour le {DateFiltreMissions ?? DateTime.Today:dd/MM/yyyy}.";
        }
        catch (Exception ex)
        {
            Message = ex.Message;
        }
        finally
        {
            EstOccupe = false;
            RafraichirCommandes();
        }
    }

    private async Task ChargerResteAPayerAsync(Livraison? mission)
    {
        ResteAPayerSelectionne = null;
        if (mission?.CommandeId is not int commandeId)
            return;
        try
        {
            ResteAPayerSelectionne = await _donnees.ObtenirResteAPayerAsync(commandeId);
        }
        catch (Exception ex)
        {
            Message = $"Solde indisponible : {ex.Message}";
        }
    }

    private async Task PlanifierAsync()
    {
        if (LivreurSelectionne is null || ClientId is null || DatePrevue is null)
        {
            Message = "Sélectionnez un livreur, un client et une date.";
            return;
        }

        EstOccupe = true;
        try
        {
            var mission = new Livraison(
                ClientId.Value,
                LivreurSelectionne.Id,
                TypeMission,
                new Adresse(AdresseRue, Quartier, Ville, Repere),
                DatePrevue.Value,
                Creneau,
                CommandeId);
            await _service.PlanifierMissionAsync(mission);
            Message = $"Mission #{mission.Id} planifiée.";
            await ActualiserAsync();
        }
        catch (Exception ex)
        {
            Message = ex.Message;
        }
        finally
        {
            EstOccupe = false;
            RafraichirCommandes();
        }
    }

    private async Task DemarrerAsync()
        => await ExecuterMissionAsync(() => _service.DemarrerMissionAsync(MissionSelectionnee!.Id, _employeConnecteId), "Mission démarrée.");

    private async Task ConfirmerAsync()
        => await ExecuterMissionAsync(() => _service.ConfirmerLivraisonAsync(MissionSelectionnee!.Id, _employeConnecteId, PreuveOuCommentaire), "Mission confirmée.");

    private async Task ClientAbsentAsync()
        => await ExecuterMissionAsync(() => _service.SignalerEchecClientAbsentAsync(MissionSelectionnee!.Id, _employeConnecteId, PreuveOuCommentaire), "Absence du client enregistrée.");

    private async Task ExecuterMissionAsync(Func<Task> action, string succes)
    {
        if (MissionSelectionnee is null)
            return;
        EstOccupe = true;
        try
        {
            await action();
            Message = succes;
            await ActualiserAsync();
        }
        catch (Exception ex)
        {
            Message = ex.Message;
        }
        finally
        {
            EstOccupe = false;
            RafraichirCommandes();
        }
    }

    private void RafraichirCommandes()
    {
        ActualiserCommand.NotifyCanExecuteChanged();
        PlanifierCommand.NotifyCanExecuteChanged();
        DemarrerCommand.NotifyCanExecuteChanged();
        ConfirmerCommand.NotifyCanExecuteChanged();
        ClientAbsentCommand.NotifyCanExecuteChanged();
    }
}
