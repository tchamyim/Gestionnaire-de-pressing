using System.Collections.ObjectModel;
using FreshCare.App.Services;
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

public sealed class ClientRowViewModel
{
    public required Client Client { get; init; }
    public int Id => Client.Id;
    public required string Initiales { get; init; }
    public required string NomComplet { get; init; }
    public required string TypeLibelle { get; init; }
    public bool EstProfessionnel => Client is ClientProfessionnel;
    public string Telephone => Client.Telephone;
    public string AdresseCourte => Client.Adresse.ToString();
    public required string AvantageResume { get; init; }
    public decimal SoldeImpaye { get; init; }
    public string SoldeImpayeTexte => $"{SoldeImpaye:N0} FCFA";
    public bool AImpaye => SoldeImpaye > 0m;
}

/// <summary>
/// ViewModel de gestion des clients (T2.6) : recherche temps réel, filtres Particulier/Pro et suppression sécurisée.
/// </summary>
public sealed class ClientsViewModel : ObservableObject
{
    private readonly ClientService _clientService;
    private string _rechercheTexte = string.Empty;
    private string _filtreType = "Tous";
    private ClientRowViewModel? _clientSelectionne;
    private string? _messageInfo;
    private bool _estErreur;
    private int _nbTotalClients;
    private int _nbParticuliers;
    private int _nbProfessionnels;
    private decimal _totalImpayes;

    public ClientsViewModel() : this(DemoAppContext.Instance.ClientService)
    {
    }

    public ClientsViewModel(ClientService clientService)
    {
        _clientService = clientService;
        RafraichirCommand = new AsyncRelayCommand(_ => ChargerClientsAsync());
    }

    public ObservableCollection<ClientRowViewModel> Clients { get; } = [];
    public string[] FiltresDisponibles { get; } = ["Tous", "Particuliers", "Professionnels"];

    public string RechercheTexte
    {
        get => _rechercheTexte;
        set
        {
            if (SetProperty(ref _rechercheTexte, value))
                _ = ChargerClientsAsync();
        }
    }

    public string FiltreType
    {
        get => _filtreType;
        set
        {
            if (SetProperty(ref _filtreType, value))
                _ = ChargerClientsAsync();
        }
    }

    public ClientRowViewModel? ClientSelectionne
    {
        get => _clientSelectionne;
        set => SetProperty(ref _clientSelectionne, value);
    }

    public string? MessageInfo
    {
        get => _messageInfo;
        set => SetProperty(ref _messageInfo, value);
    }

    public bool EstErreur
    {
        get => _estErreur;
        set => SetProperty(ref _estErreur, value);
    }

    public int NbTotalClients
    {
        get => _nbTotalClients;
        private set => SetProperty(ref _nbTotalClients, value);
    }

    public int NbParticuliers
    {
        get => _nbParticuliers;
        private set => SetProperty(ref _nbParticuliers, value);
    }

    public int NbProfessionnels
    {
        get => _nbProfessionnels;
        private set => SetProperty(ref _nbProfessionnels, value);
    }

    public decimal TotalImpayes
    {
        get => _totalImpayes;
        private set => SetProperty(ref _totalImpayes, value);
    }

    public AsyncRelayCommand RafraichirCommand { get; }

    public async Task ChargerClientsAsync()
    {
        try
        {
            var tous = await _clientService.ListerClientsAsync();
            var filtres = await _clientService.RechercherClientsAsync(RechercheTexte);

            if (FiltreType == "Particuliers")
                filtres = filtres.Where(c => c is ClientParticulier).ToList();
            else if (FiltreType == "Professionnels")
                filtres = filtres.Where(c => c is ClientProfessionnel).ToList();

            var lignes = new List<ClientRowViewModel>();
            decimal impayesGlobaux = 0m;

            foreach (var c in tous)
                impayesGlobaux += await _clientService.CalculerEncoursClientAsync(c.Id);

            foreach (var c in filtres)
            {
                var encours = await _clientService.CalculerEncoursClientAsync(c.Id);
                lignes.Add(new ClientRowViewModel
                {
                    Client = c,
                    Initiales = ConstruireInitiales(c.ObtenirNomComplet()),
                    NomComplet = c.ObtenirNomComplet(),
                    TypeLibelle = c is ClientProfessionnel ? "Professionnel" : "Particulier",
                    AvantageResume = c switch
                    {
                        ClientParticulier p => $"{p.PointsFidelite} pts ({p.CalculerTauxRemise():P0})",
                        ClientProfessionnel pro => $"Remise {pro.TauxRemiseNegocie:P0} · Crédit {pro.PlafondCredit:N0} F",
                        _ => "-"
                    },
                    SoldeImpaye = encours
                });
            }

            Clients.Clear();
            foreach (var l in lignes)
                Clients.Add(l);

            NbTotalClients = tous.Count;
            NbParticuliers = tous.Count(c => c is ClientParticulier);
            NbProfessionnels = tous.Count(c => c is ClientProfessionnel);
            TotalImpayes = impayesGlobaux;
        }
        catch (Exception ex)
        {
            DefinirMessage($"Erreur de chargement des clients : {ex.Message}", erreur: true);
        }
    }

    public async Task<bool> SupprimerSelectionAsync()
    {
        if (ClientSelectionne is null)
        {
            DefinirMessage("Veuillez sélectionner un client à supprimer.", erreur: true);
            return false;
        }

        try
        {
            var nom = ClientSelectionne.NomComplet;
            await _clientService.SupprimerClientAsync(ClientSelectionne.Id);
            await ChargerClientsAsync();
            DefinirMessage($"Client '{nom}' supprimé avec succès.", erreur: false);
            return true;
        }
        catch (SuppressionClientImpossibleException ex)
        {
            DefinirMessage(ex.Message, erreur: true);
            return false;
        }
        catch (Exception ex)
        {
            DefinirMessage($"Impossible de supprimer le client : {ex.Message}", erreur: true);
            return false;
        }
    }

    public void DefinirMessage(string? message, bool erreur)
    {
        MessageInfo = message;
        EstErreur = erreur;
    }

    private static string ConstruireInitiales(string nom)
    {
        var parts = nom.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "?";
        if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
        return $"{parts[0][0]}{parts[1][0]}".ToUpperInvariant();
    }
}
