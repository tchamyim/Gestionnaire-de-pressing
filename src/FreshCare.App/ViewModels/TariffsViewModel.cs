using System.Collections.ObjectModel;
using System.Globalization;
using FreshCare.App.Services;
using FreshCare.Core.Modele;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

/// <summary>
/// ViewModel de la grille tarifaire FCFA (T2.8) avec verrouillage RBAC hors Administrateur.
/// </summary>
public sealed class TariffsViewModel : ObservableObject
{
    private readonly TarifService _tarifService;
    private string _filtreCategorie = "Toutes";
    private TarifReference? _tarifSelectionne;
    private string _codeSaisie = string.Empty;
    private string _designationSaisie = string.Empty;
    private CategorieArticle _categorieSaisie = CategorieArticle.Courant;
    private string _prixSaisie = "1000";
    private string _coefficientSaisie = "1.00";
    private string? _messageInfo;
    private bool _estErreur;

    public TariffsViewModel() : this(DemoAppContext.Instance.TarifService)
    {
    }

    public TariffsViewModel(TarifService tarifService)
    {
        _tarifService = tarifService;
        AjouterOuMajCommand = new AsyncRelayCommand(_ => AjouterOuMettreAJourAsync(), _ => EstAdmin);
        NouveauModeCommand = new RelayCommand(_ => ReinitialiserFormulaire());
    }

    public ObservableCollection<TarifReference> Tarifs { get; } = [];
    public string[] FiltresCategorie { get; } = ["Toutes", "Courant", "Delicat", "Maison"];
    public CategorieArticle[] CategoriesDisponibles { get; } = Enum.GetValues<CategorieArticle>();

    private bool? _estAdminForce;
    public bool EstAdmin
    {
        get => _estAdminForce ?? (DemoAppContext.Instance.RoleActif == RoleEmploye.Admin);
        set
        {
            _estAdminForce = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(EstLectureSeule));
        }
    }
    public bool EstLectureSeule => !EstAdmin;

    public string FiltreCategorie
    {
        get => _filtreCategorie;
        set
        {
            if (SetProperty(ref _filtreCategorie, value))
                _ = ChargerTarifsAsync();
        }
    }

    public TarifReference? TarifSelectionne
    {
        get => _tarifSelectionne;
        set
        {
            if (SetProperty(ref _tarifSelectionne, value) && value is not null)
            {
                CodeSaisie = value.Code;
                DesignationSaisie = value.Designation;
                CategorieSaisie = value.Categorie;
                PrixSaisie = value.PrixBase.ToString("0", CultureInfo.InvariantCulture);
                CoefficientSaisie = value.CoefficientDefaut.ToString("0.##", CultureInfo.InvariantCulture);
            }
        }
    }

    public string CodeSaisie
    {
        get => _codeSaisie;
        set => SetProperty(ref _codeSaisie, value);
    }

    public string DesignationSaisie
    {
        get => _designationSaisie;
        set => SetProperty(ref _designationSaisie, value);
    }

    public CategorieArticle CategorieSaisie
    {
        get => _categorieSaisie;
        set => SetProperty(ref _categorieSaisie, value);
    }

    public string PrixSaisie
    {
        get => _prixSaisie;
        set => SetProperty(ref _prixSaisie, value);
    }

    public string CoefficientSaisie
    {
        get => _coefficientSaisie;
        set => SetProperty(ref _coefficientSaisie, value);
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

    public AsyncRelayCommand AjouterOuMajCommand { get; }
    public RelayCommand NouveauModeCommand { get; }

    public void NotifierChangementRole()
    {
        OnPropertyChanged(nameof(EstAdmin));
        OnPropertyChanged(nameof(EstLectureSeule));
        AjouterOuMajCommand.RaiseCanExecuteChanged();
    }

    public async Task ChargerTarifsAsync()
    {
        try
        {
            var liste = FiltreCategorie switch
            {
                "Courant" => await _tarifService.ListerParCategorieAsync(CategorieArticle.Courant),
                "Delicat" => await _tarifService.ListerParCategorieAsync(CategorieArticle.Delicat),
                "Maison" => await _tarifService.ListerParCategorieAsync(CategorieArticle.Maison),
                _ => await _tarifService.ListerTarifsAsync()
            };

            Tarifs.Clear();
            foreach (var t in liste)
                Tarifs.Add(t);
        }
        catch (Exception ex)
        {
            DefinirMessage($"Erreur de chargement des tarifs : {ex.Message}", true);
        }
    }

    public async Task AjouterOuMettreAJourAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(CodeSaisie))
                throw new InvalidOperationException("Le code prestation est obligatoire (ex. VESTE-01).");
            if (string.IsNullOrWhiteSpace(DesignationSaisie))
                throw new InvalidOperationException("La désignation est obligatoire.");
            if (!TryParseDecimal(PrixSaisie, out var prix) || prix <= 0m)
                throw new InvalidOperationException("Le prix de base (FCFA) doit être un nombre strictement positif.");
            if (!TryParseDecimal(CoefficientSaisie, out var coeff) || coeff <= 0m)
                throw new InvalidOperationException("Le coefficient doit être un nombre strictement positif.");

            var role = DemoAppContext.Instance.RoleActif;
            var empId = DemoAppContext.Instance.EmployeActifId;

            if (TarifSelectionne is not null && string.Equals(TarifSelectionne.Code, CodeSaisie.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                var maj = new TarifReference(
                    TarifSelectionne.Id,
                    CodeSaisie.Trim().ToUpperInvariant(),
                    DesignationSaisie.Trim(),
                    CategorieSaisie,
                    prix,
                    coeff);
                await _tarifService.MettreAJourTarifAsync(maj, role, empId);
                DefinirMessage($"Tarif '{maj.Code}' mis à jour ({maj.PrixBase:N0} FCFA).", false);
            }
            else
            {
                var nouveau = new TarifReference(
                    0,
                    CodeSaisie.Trim().ToUpperInvariant(),
                    DesignationSaisie.Trim(),
                    CategorieSaisie,
                    prix,
                    coeff);
                await _tarifService.AjouterTarifAsync(nouveau, role, empId);
                DefinirMessage($"Nouvelle prestation '{nouveau.Code}' ajoutée à la grille.", false);
            }

            ReinitialiserFormulaire();
            await ChargerTarifsAsync();
        }
        catch (Exception ex)
        {
            DefinirMessage(ex.Message, true);
        }
    }

    public void ReinitialiserFormulaire()
    {
        TarifSelectionne = null;
        CodeSaisie = string.Empty;
        DesignationSaisie = string.Empty;
        CategorieSaisie = CategorieArticle.Courant;
        PrixSaisie = "1000";
        CoefficientSaisie = "1.00";
    }

    private void DefinirMessage(string msg, bool erreur)
    {
        MessageInfo = msg;
        EstErreur = erreur;
    }

    private static bool TryParseDecimal(string? s, out decimal val)
    {
        var norm = (s ?? string.Empty).Trim().Replace(',', '.');
        return decimal.TryParse(norm, NumberStyles.Number, CultureInfo.InvariantCulture, out val);
    }
}
