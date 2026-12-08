using System.Collections.ObjectModel;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

public sealed class InventoryMachinesViewModel : ViewModelBase
{
    private Machine? _machineSelectionnee;
    private Consommable? _consommableSelectionne;
    private string _referenceMachine = string.Empty, _nomMachine = string.Empty, _capaciteMachine = "10";
    private TypeMachine _typeMachine = TypeMachine.Laveuse;
    private string _nomConsommable = string.Empty, _uniteConsommable = "unité", _seuilConsommable = "5";
    private string _quantiteMouvement = string.Empty, _motifMouvement = string.Empty;

    public RessourcesService Service { get; }
    public Employe Employe { get; }
    public ObservableCollection<Machine> Machines { get; } = [];
    public ObservableCollection<Consommable> Consommables { get; } = [];
    public ObservableCollection<Consommable> AlertesStock { get; } = [];
    public IReadOnlyList<TypeMachine> TypesMachines { get; } = Enum.GetValues<TypeMachine>();
    public IReadOnlyList<TypeMouvementConsommable> TypesMouvements { get; } = Enum.GetValues<TypeMouvementConsommable>();

    public Machine? MachineSelectionnee { get => _machineSelectionnee; set { _machineSelectionnee = value; OnPropertyChanged(); if (value is not null) { ReferenceMachine = value.Reference; NomMachine = value.Nom; TypeMachine = value.Type; CapaciteMachine = value.CapaciteKg.ToString(); } } }
    public Consommable? ConsommableSelectionne { get => _consommableSelectionne; set { _consommableSelectionne = value; OnPropertyChanged(); if (value is not null) { NomConsommable = value.Nom; UniteConsommable = value.Unite; SeuilConsommable = value.SeuilAlerte.ToString(); } } }
    public string ReferenceMachine { get => _referenceMachine; set { _referenceMachine = value; OnPropertyChanged(); } }
    public string NomMachine { get => _nomMachine; set { _nomMachine = value; OnPropertyChanged(); } }
    public string CapaciteMachine { get => _capaciteMachine; set { _capaciteMachine = value; OnPropertyChanged(); } }
    public TypeMachine TypeMachine { get => _typeMachine; set { _typeMachine = value; OnPropertyChanged(); } }
    public string NomConsommable { get => _nomConsommable; set { _nomConsommable = value; OnPropertyChanged(); } }
    public string UniteConsommable { get => _uniteConsommable; set { _uniteConsommable = value; OnPropertyChanged(); } }
    public string SeuilConsommable { get => _seuilConsommable; set { _seuilConsommable = value; OnPropertyChanged(); } }
    public string QuantiteMouvement { get => _quantiteMouvement; set { _quantiteMouvement = value; OnPropertyChanged(); } }
    public string MotifMouvement { get => _motifMouvement; set { _motifMouvement = value; OnPropertyChanged(); } }

    public AsyncRelayCommand RechargerCommand { get; }
    public AsyncRelayCommand CreerMachineCommand { get; }
    public AsyncRelayCommand ModifierMachineCommand { get; }
    public AsyncRelayCommand DemarrerMachineCommand { get; }
    public AsyncRelayCommand PanneCommand { get; }
    public AsyncRelayCommand MaintenanceCommand { get; }
    public AsyncRelayCommand RemettreEnServiceCommand { get; }
    public AsyncRelayCommand CreerConsommableCommand { get; }
    public AsyncRelayCommand ModifierConsommableCommand { get; }
    public AsyncRelayCommand EntreeStockCommand { get; }
    public AsyncRelayCommand SortieStockCommand { get; }

    public InventoryMachinesViewModel(RessourcesService service, Employe employe)
    {
        Service = service; Employe = employe;
        RechargerCommand = new(_ => ChargerAsync(), onError: SignalerErreur);
        CreerMachineCommand = new(_ => CreerMachineAsync(), onError: SignalerErreur);
        ModifierMachineCommand = new(_ => ModifierMachineAsync(), _ => MachineSelectionnee is not null, SignalerErreur);
        DemarrerMachineCommand = new(async p => { if (p is Machine m) { await Service.DemarrerMachineAsync(m.Id, Employe); await ChargerAsync(); } },
            p => p is Machine m && m.Etat == EtatMachine.Disponible, SignalerErreur);
        PanneCommand = new(async p => { if (p is Machine m) { await Service.SignalerPanneAsync(m.Id, Employe); await ChargerAsync(); } }, p => p is Machine, SignalerErreur);
        MaintenanceCommand = new(async p => { if (p is Machine m) { await Service.MettreEnMaintenanceAsync(m.Id, Employe); await ChargerAsync(); } }, p => p is Machine, SignalerErreur);
        RemettreEnServiceCommand = new(async p => { if (p is Machine m) { await Service.RemettreEnServiceAsync(m.Id, Employe); await ChargerAsync(); } }, p => p is Machine m && m.Etat is EtatMachine.EnPanne or EtatMachine.EnMaintenance, SignalerErreur);
        CreerConsommableCommand = new(_ => CreerConsommableAsync(), onError: SignalerErreur);
        ModifierConsommableCommand = new(_ => ModifierConsommableAsync(), _ => ConsommableSelectionne is not null, SignalerErreur);
        EntreeStockCommand = new(_ => EnregistrerMouvementAsync(TypeMouvementConsommable.Entree), _ => ConsommableSelectionne is not null, SignalerErreur);
        SortieStockCommand = new(_ => EnregistrerMouvementAsync(TypeMouvementConsommable.Sortie), _ => ConsommableSelectionne is not null, SignalerErreur);
    }

    public async Task ChargerAsync()
    {
        var machines = await Service.ObtenirMachinesAsync(); var stock = await Service.ObtenirConsommablesAsync();
        var alertes = await Service.ObtenirAlertesStock();
        Machines.Clear(); foreach (var item in machines) Machines.Add(item);
        Consommables.Clear(); foreach (var item in stock) Consommables.Add(item);
        AlertesStock.Clear(); foreach (var item in alertes) AlertesStock.Add(item);
        OnPropertyChanged(nameof(AlertesStock)); Message = $"{Machines.Count} machine(s), {Consommables.Count} consommable(s), {AlertesStock.Count} alerte(s).";
    }

    private async Task CreerMachineAsync()
    {
        if (!decimal.TryParse(CapaciteMachine, out var capacite)) throw new ArgumentException("Capacité invalide.");
        await Service.CreerMachineAsync(new Machine(ReferenceMachine, NomMachine, TypeMachine, capacite), Employe);
        ReferenceMachine = NomMachine = string.Empty; await ChargerAsync();
    }
    private async Task ModifierMachineAsync()
    {
        if (MachineSelectionnee is null) return;
        if (!decimal.TryParse(CapaciteMachine, out var capacite)) throw new ArgumentException("Capacité invalide.");
        await Service.ModifierMachineAsync(MachineSelectionnee, NomMachine, TypeMachine, capacite, Employe); await ChargerAsync();
    }
    private async Task CreerConsommableAsync()
    {
        if (!decimal.TryParse(SeuilConsommable, out var seuil)) throw new ArgumentException("Seuil d'alerte invalide.");
        await Service.CreerConsommableAsync(new Consommable(NomConsommable, UniteConsommable, seuilAlerte: seuil), Employe);
        NomConsommable = string.Empty; await ChargerAsync();
    }
    private async Task ModifierConsommableAsync()
    {
        if (ConsommableSelectionne is null) return;
        if (!decimal.TryParse(SeuilConsommable, out var seuil)) throw new ArgumentException("Seuil d'alerte invalide.");
        await Service.ModifierConsommableAsync(ConsommableSelectionne, NomConsommable, UniteConsommable, seuil, Employe); await ChargerAsync();
    }
    private async Task EnregistrerMouvementAsync(TypeMouvementConsommable type)
    {
        if (ConsommableSelectionne is null) return;
        if (!decimal.TryParse(QuantiteMouvement, out var quantite)) throw new ArgumentException("Quantité invalide.");
        if (type == TypeMouvementConsommable.Entree)
            await Service.EnregistrerEntreeAsync(ConsommableSelectionne.Id, quantite, MotifMouvement, Employe);
        else
            await Service.EnregistrerSortieAsync(ConsommableSelectionne.Id, quantite, MotifMouvement, Employe);
        QuantiteMouvement = MotifMouvement = string.Empty; await ChargerAsync();
    }
}
