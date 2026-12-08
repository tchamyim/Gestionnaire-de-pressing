using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

public sealed class OrdersAtelierViewModel : ViewModelBase
{
    private string _recherche = string.Empty;
    private string _filtreEtape = "Toutes";
    private bool _uniquementRetards;
    private bool _uniquementExpress;
    private Commande? _commandeSelectionnee;

    public AtelierService Service { get; }
    public Employe Employe { get; }
    public ObservableCollection<Commande> Commandes { get; } = [];
    public ICollectionView CommandesFiltrees { get; }
    public IReadOnlyList<string> Etapes { get; } = ["Toutes", .. Enum.GetNames<StatutCommande>()];
    public event Action<Commande>? DemanderControleQualite;

    public string Recherche { get => _recherche; set { _recherche = value; OnPropertyChanged(); CommandesFiltrees.Refresh(); } }
    public string FiltreEtape { get => _filtreEtape; set { _filtreEtape = value; OnPropertyChanged(); CommandesFiltrees.Refresh(); } }
    public bool UniquementRetards { get => _uniquementRetards; set { _uniquementRetards = value; OnPropertyChanged(); CommandesFiltrees.Refresh(); } }
    public bool UniquementExpress { get => _uniquementExpress; set { _uniquementExpress = value; OnPropertyChanged(); CommandesFiltrees.Refresh(); } }
    public Commande? CommandeSelectionnee { get => _commandeSelectionnee; set { _commandeSelectionnee = value; OnPropertyChanged(); } }

    public AsyncRelayCommand RechargerCommand { get; }
    public AsyncRelayCommand AvancerCommand { get; }
    public AsyncRelayCommand BlanchimentCommand { get; }
    public AsyncRelayCommand ControleQualiteCommand { get; }
    public AsyncRelayCommand LivrerComptoirCommand { get; }

    public OrdersAtelierViewModel(AtelierService service, Employe employe)
    {
        Service = service; Employe = employe;
        CommandesFiltrees = CollectionViewSource.GetDefaultView(Commandes);
        CommandesFiltrees.Filter = Filtrer;
        RechargerCommand = new(_ => ChargerAsync(), onError: SignalerErreur);
        AvancerCommand = new(async p => { if (p is Commande c) { await Service.AvancerEtapeAsync(c.Id, Employe); await ChargerAsync(); } }, PeutAvancer, SignalerErreur);
        BlanchimentCommand = new(async p => { if (p is Commande c) { await Service.AvancerEtapeAsync(c.Id, StatutCommande.EnBlanchiment, Employe); await ChargerAsync(); } },
            p => p is Commande c && c.Statut == StatutCommande.EnLavage, SignalerErreur);
        ControleQualiteCommand = new(p => { if (p is Commande c) DemanderControleQualite?.Invoke(c); return Task.CompletedTask; },
            p => p is Commande c && c.Statut == StatutCommande.ControleQualite);
        LivrerComptoirCommand = new(async p => { if (p is Commande c) { await Service.LivrerComptoirAsync(c.Id, Employe); await ChargerAsync(); } },
            p => p is Commande c && c.Statut == StatutCommande.Prete && c.ModeRestitution == ModeRestitution.Comptoir, SignalerErreur);
    }

    public async Task ChargerAsync()
    {
        var liste = await Service.ListerCommandesAsync();
        Commandes.Clear();
        foreach (var commande in liste) Commandes.Add(commande);
        CommandesFiltrees.Refresh();
        Message = $"{Commandes.Count} commande(s) chargée(s).";
    }

    private bool Filtrer(object item)
    {
        if (item is not Commande c) return false;
        if (UniquementRetards && !c.EstEnRetard) return false;
        if (UniquementExpress && !c.EstExpress) return false;
        if (FiltreEtape != "Toutes" && !string.Equals(c.Statut.ToString(), FiltreEtape, StringComparison.Ordinal)) return false;
        if (string.IsNullOrWhiteSpace(Recherche)) return true;
        return c.Numero.Contains(Recherche.Trim(), StringComparison.OrdinalIgnoreCase)
            || c.NomClient.Contains(Recherche.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool PeutAvancer(object? parameter) => parameter is Commande c && c.Statut is
        StatutCommande.Deposee or StatutCommande.EnLavage or StatutCommande.EnBlanchiment or
        StatutCommande.EnSechage or StatutCommande.EnRepassage or StatutCommande.EnLivraison;
}
