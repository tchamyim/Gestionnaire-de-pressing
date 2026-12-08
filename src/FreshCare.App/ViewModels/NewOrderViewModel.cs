using System.Collections.ObjectModel;
using System.Globalization;
using FreshCare.App.Services;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Services;

namespace FreshCare.App.ViewModels;

public sealed class PanierArticleRow(ArticlePressing article)
{
    public ArticlePressing Article { get; } = article;
    public string Code => Article.Code;
    public string Designation => Article.Designation;
    public string CategorieLibelle => Article.Categorie.ToString();
    public string TraitementLibelle => Article.Traitement.ToString();
    public string Detail => Article.ObtenirDetailTarification();
    public string Reserves => Article.Observations ?? "-";
    public decimal Montant => Article.CalculerMontant();
    public string MontantTexte => $"{Montant:N0} FCFA";
}

/// <summary>
/// ViewModel de création d'un nouveau dépôt avec panier polymorphe et calcul temps réel (T2.9).
/// </summary>
public sealed class NewOrderViewModel : ObservableObject
{
    private readonly ClientService _clientService;
    private readonly TarifService _tarifService;
    private readonly PressingService _pressingService;
    private readonly int _employeActifId;
    private readonly CaisseService? _caisseService;
    private readonly Core.Modele.Interfaces.IPhotoArticleIndexeur? _photoIndexeur;
    private readonly Core.Modele.Interfaces.IServicePdfQr? _pdfService;
    private readonly Core.Modele.Interfaces.INotificateurEmail? _emailService;
    private readonly Func<int, Task<bool>>? _ouvrirEncaissement;
    private byte[]? _bytesPhotoTemp;
    private string? _cheminDernierPdf;
    private int _derniereCommandeId;
    private string? _statutEmailDernierDepot;

    private Client? _clientSelectionne;
    private TarifReference? _tarifSelectionne;
    private bool _estExpress;
    private ModeRestitution _modeRestitution = ModeRestitution.Comptoir;
    private string _fraisLivraisonTexte = "0";
    private string _acompteTexte = "0";

    private CategorieArticle _categorieArticle = CategorieArticle.Courant;
    private TypeTraitement _traitementSelectionne = TypeTraitement.LavageRepassage;
    private string _codeArticle = string.Empty;
    private string _designationArticle = string.Empty;
    private string _couleurArticle = string.Empty;
    private string _observationsArticle = string.Empty;
    private string _quantiteOuPoidsTexte = "1";
    private string _prixSaisieTexte = "1000";
    private string _coefficientTexte = "1.25";
    private string _matiereTexte = "Soie / Laine";

    private string? _cheminPhotoTemp;
    private string? _messageInfo;
    private bool _estErreur;
    private string? _dernierResumeTicket;

    public NewOrderViewModel() : this(
        DemoAppContext.Instance.ClientService,
        DemoAppContext.Instance.TarifService,
        DemoAppContext.Instance.PressingService)
    {
    }

    public NewOrderViewModel(
        ClientService clientService,
        TarifService tarifService,
        PressingService pressingService,
        int? employeActifId = null,
        CaisseService? caisseService = null,
        Core.Modele.Interfaces.IPhotoArticleIndexeur? photoIndexeur = null,
        Core.Modele.Interfaces.IServicePdfQr? pdfService = null,
        Core.Modele.Interfaces.INotificateurEmail? emailService = null,
        Func<int, Task<bool>>? ouvrirEncaissement = null)
    {
        _clientService = clientService;
        _tarifService = tarifService;
        _pressingService = pressingService;
        _employeActifId = employeActifId ?? DemoAppContext.Instance.EmployeActifId;
        _caisseService = caisseService;
        _photoIndexeur = photoIndexeur;
        _pdfService = pdfService;
        _emailService = emailService;
        _ouvrirEncaissement = ouvrirEncaissement;

        AjouterArticleCommand = new RelayCommand(_ => AjouterArticleAuPanier());
        RetirerArticleCommand = new RelayCommand(p => RetirerArticleDuPanier(p as PanierArticleRow));
        EnregistrerDepotCommand = new AsyncRelayCommand(_ => EnregistrerDepotAsync());
        OuvrirDernierPdfCommand = new RelayCommand(_ => OuvrirDernierPdf(), _ => !string.IsNullOrWhiteSpace(CheminDernierPdf));
        EncaisserDerniereCommandeCommand = new AsyncRelayCommand(_ => EncaisserDerniereCommandeAsync(), _ => DerniereCommandeId > 0 && _ouvrirEncaissement is not null);
    }

    public RelayCommand OuvrirDernierPdfCommand { get; }
    public AsyncRelayCommand EncaisserDerniereCommandeCommand { get; }

    public string? CheminDernierPdf
    {
        get => _cheminDernierPdf;
        private set => SetProperty(ref _cheminDernierPdf, value);
    }

    public int DerniereCommandeId
    {
        get => _derniereCommandeId;
        private set => SetProperty(ref _derniereCommandeId, value);
    }

    public string? StatutEmailDernierDepot
    {
        get => _statutEmailDernierDepot;
        private set => SetProperty(ref _statutEmailDernierDepot, value);
    }

    private void OuvrirDernierPdf()
    {
        if (string.IsNullOrWhiteSpace(CheminDernierPdf) || !System.IO.File.Exists(CheminDernierPdf)) return;
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(CheminDernierPdf) { UseShellExecute = true });
    }

    private async Task EncaisserDerniereCommandeAsync()
    {
        if (DerniereCommandeId <= 0 || _ouvrirEncaissement is null) return;
        await _ouvrirEncaissement(DerniereCommandeId);
    }

    public void DefinirPhotoCapturee(string cheminFichier, byte[] imageJpeg)
    {
        CheminPhotoTemp = cheminFichier;
        _bytesPhotoTemp = imageJpeg;
        DefinirMessage($"Photo capturée et prête pour l'indexation IA : {System.IO.Path.GetFileName(cheminFichier)}", false);
    }

    public ObservableCollection<Client> Clients { get; } = [];
    public ObservableCollection<TarifReference> Tarifs { get; } = [];
    public ObservableCollection<PanierArticleRow> Panier { get; } = [];

    public CategorieArticle[] CategoriesDisponibles { get; } = Enum.GetValues<CategorieArticle>();
    public TypeTraitement[] TraitementsDisponibles { get; } = Enum.GetValues<TypeTraitement>();
    public ModeRestitution[] ModesRestitution { get; } = Enum.GetValues<ModeRestitution>();

    public Client? ClientSelectionne
    {
        get => _clientSelectionne;
        set
        {
            if (SetProperty(ref _clientSelectionne, value))
            {
                OnPropertyChanged(nameof(PreferencesClientTexte));
                OnPropertyChanged(nameof(ConditionsClientTexte));
                RecalculerTotaux();
            }
        }
    }

    public string PreferencesClientTexte => ClientSelectionne is null
        ? "Sélectionnez un client pour afficher ses préférences de lavage."
        : (string.IsNullOrWhiteSpace(ClientSelectionne.PreferencesLavage)
            ? "Aucune préférence particulière enregistrée."
            : ClientSelectionne.PreferencesLavage);

    public string ConditionsClientTexte => ClientSelectionne switch
    {
        ClientParticulier p => $"Particulier · {p.PointsFidelite} pts · Remise fidélité : {p.CalculerTauxRemise():P0}",
        ClientProfessionnel pro => $"Pro ({pro.RaisonSociale}) · Remise : {pro.TauxRemiseNegocie:P0} · Plafond : {pro.PlafondCredit:N0} FCFA",
        _ => string.Empty
    };

    public TarifReference? TarifSelectionne
    {
        get => _tarifSelectionne;
        set
        {
            if (SetProperty(ref _tarifSelectionne, value) && value is not null)
            {
                CategorieArticle = value.Categorie;
                CodeArticle = value.Code;
                DesignationArticle = value.Designation;
                PrixSaisieTexte = value.PrixBase.ToString("0", CultureInfo.InvariantCulture);
                CoefficientTexte = value.CoefficientDefaut.ToString("0.##", CultureInfo.InvariantCulture);
            }
        }
    }

    public bool EstExpress
    {
        get => _estExpress;
        set
        {
            if (SetProperty(ref _estExpress, value))
            {
                OnPropertyChanged(nameof(DateRetraitPrevueTexte));
                RecalculerTotaux();
            }
        }
    }

    public ModeRestitution ModeRestitution
    {
        get => _modeRestitution;
        set
        {
            if (SetProperty(ref _modeRestitution, value))
            {
                if (value == ModeRestitution.Comptoir)
                    FraisLivraisonTexte = "0";
                OnPropertyChanged(nameof(EstModeLivraison));
                RecalculerTotaux();
            }
        }
    }

    public bool EstModeLivraison => ModeRestitution == ModeRestitution.Livraison;

    public string FraisLivraisonTexte
    {
        get => _fraisLivraisonTexte;
        set
        {
            if (SetProperty(ref _fraisLivraisonTexte, value))
                RecalculerTotaux();
        }
    }

    public string AcompteTexte
    {
        get => _acompteTexte;
        set
        {
            if (SetProperty(ref _acompteTexte, value))
                RecalculerTotaux();
        }
    }

    public CategorieArticle CategorieArticle
    {
        get => _categorieArticle;
        set
        {
            if (SetProperty(ref _categorieArticle, value))
            {
                OnPropertyChanged(nameof(EstDelicat));
                OnPropertyChanged(nameof(EstMaison));
                OnPropertyChanged(nameof(LibelleQuantiteOuPoids));
                OnPropertyChanged(nameof(LibellePrix));
            }
        }
    }

    public bool EstDelicat => CategorieArticle == CategorieArticle.Delicat;
    public bool EstMaison => CategorieArticle == CategorieArticle.Maison;
    public string LibelleQuantiteOuPoids => EstMaison ? "Poids (kg, min 1 kg) *" : "Quantité *";
    public string LibellePrix => EstMaison ? "Prix au kg (FCFA) *" : "Prix unitaire / base (FCFA) *";

    public TypeTraitement TraitementSelectionne
    {
        get => _traitementSelectionne;
        set => SetProperty(ref _traitementSelectionne, value);
    }

    public string CodeArticle
    {
        get => _codeArticle;
        set => SetProperty(ref _codeArticle, value);
    }

    public string DesignationArticle
    {
        get => _designationArticle;
        set => SetProperty(ref _designationArticle, value);
    }

    public string CouleurArticle
    {
        get => _couleurArticle;
        set => SetProperty(ref _couleurArticle, value);
    }

    public string ObservationsArticle
    {
        get => _observationsArticle;
        set => SetProperty(ref _observationsArticle, value);
    }

    public string QuantiteOuPoidsTexte
    {
        get => _quantiteOuPoidsTexte;
        set => SetProperty(ref _quantiteOuPoidsTexte, value);
    }

    public string PrixSaisieTexte
    {
        get => _prixSaisieTexte;
        set => SetProperty(ref _prixSaisieTexte, value);
    }

    public string CoefficientTexte
    {
        get => _coefficientTexte;
        set => SetProperty(ref _coefficientTexte, value);
    }

    public string MatiereTexte
    {
        get => _matiereTexte;
        set => SetProperty(ref _matiereTexte, value);
    }

    public string? CheminPhotoTemp
    {
        get => _cheminPhotoTemp;
        set => SetProperty(ref _cheminPhotoTemp, value);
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

    public string? DernierResumeTicket
    {
        get => _dernierResumeTicket;
        set => SetProperty(ref _dernierResumeTicket, value);
    }

    public string DateRetraitPrevueTexte
        => $"Retrait prévu : {Commande.CalculerDateRetraitPrevue(DateTime.Now, EstExpress):dd/MM/yyyy HH:mm} ({(EstExpress ? "Express 24h" : "Normal 48h")})";

    public decimal SousTotal => Panier.Sum(p => p.Montant);
    public decimal MajorationExpress => EstExpress ? decimal.Round(SousTotal * Commande.TauxMajorationExpress, 2, MidpointRounding.AwayFromZero) : 0m;
    public decimal TauxRemise => ClientSelectionne?.CalculerTauxRemise() ?? 0m;
    public decimal MontantRemise => decimal.Round((SousTotal + MajorationExpress) * TauxRemise, 2, MidpointRounding.AwayFromZero);
    public decimal FraisLivraison => EstModeLivraison && TryParseDecimal(FraisLivraisonTexte, out var f) && f > 0m ? f : 0m;
    public decimal MontantTotal => Math.Max(0m, SousTotal + MajorationExpress - MontantRemise + FraisLivraison);
    public decimal AcompteValide => TryParseDecimal(AcompteTexte, out var a) && a > 0m ? a : 0m;
    public decimal ResteAPayer => Math.Max(0m, MontantTotal - AcompteValide);

    public RelayCommand AjouterArticleCommand { get; }
    public RelayCommand RetirerArticleCommand { get; }
    public AsyncRelayCommand EnregistrerDepotCommand { get; }

    public async Task InitialiserAsync()
    {
        var clients = await _clientService.ListerClientsAsync();
        var tarifs = await _tarifService.ListerTarifsAsync();

        Clients.Clear();
        foreach (var c in clients)
            Clients.Add(c);

        Tarifs.Clear();
        foreach (var t in tarifs)
            Tarifs.Add(t);

        if (ClientSelectionne is null && Clients.Count > 0)
            ClientSelectionne = Clients[0];

        if (TarifSelectionne is null && Tarifs.Count > 0)
            TarifSelectionne = Tarifs[0];
    }

    public void AjouterArticleAuPanier()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(CodeArticle))
                throw new InvalidOperationException("Le code article est obligatoire.");
            if (string.IsNullOrWhiteSpace(DesignationArticle))
                throw new InvalidOperationException("La désignation de l'article est obligatoire.");
            if (!TryParseDecimal(PrixSaisieTexte, out var prix) || prix <= 0m)
                throw new InvalidOperationException("Le prix doit être un montant strictement positif.");

            ArticlePressing article;

            if (CategorieArticle == CategorieArticle.Maison)
            {
                if (!TryParseDecimal(QuantiteOuPoidsTexte, out var poids) || poids <= 0m)
                    throw new InvalidOperationException("Le poids en kg doit être un nombre strictement positif.");

                article = new LingeMaison
                {
                    Code = CodeArticle,
                    Designation = DesignationArticle,
                    Traitement = TraitementSelectionne,
                    Couleur = CouleurArticle,
                    Observations = ObservationsArticle,
                    PoidsKg = poids,
                    PrixAuKg = prix
                };
            }
            else if (CategorieArticle == CategorieArticle.Delicat)
            {
                if (!int.TryParse(QuantiteOuPoidsTexte.Trim(), out var qte) || qte <= 0)
                    throw new InvalidOperationException("La quantité doit être un entier strictement positif.");
                if (!TryParseDecimal(CoefficientTexte, out var coeff) || coeff <= 0m)
                    throw new InvalidOperationException("Le coefficient délicat doit être strictement positif.");
                if (string.IsNullOrWhiteSpace(MatiereTexte))
                    throw new InvalidOperationException("La matière est obligatoire pour un textile délicat.");

                article = new TextileDelicat
                {
                    Code = CodeArticle,
                    Designation = DesignationArticle,
                    Traitement = TraitementSelectionne,
                    Couleur = CouleurArticle,
                    Observations = ObservationsArticle,
                    Quantite = qte,
                    PrixBase = prix,
                    CoefficientDelicat = coeff,
                    Matiere = MatiereTexte
                };
            }
            else
            {
                if (!int.TryParse(QuantiteOuPoidsTexte.Trim(), out var qte) || qte <= 0)
                    throw new InvalidOperationException("La quantité doit être un entier strictement positif.");

                article = new VetementCourant
                {
                    Code = CodeArticle,
                    Designation = DesignationArticle,
                    Traitement = TraitementSelectionne,
                    Couleur = CouleurArticle,
                    Observations = ObservationsArticle,
                    Quantite = qte,
                    PrixUnitaire = prix
                };
            }

            Panier.Add(new PanierArticleRow(article));
            ObservationsArticle = string.Empty;
            CouleurArticle = string.Empty;
            DefinirMessage($"Article '{article.Designation}' ajouté au panier ({article.CalculerMontant():N0} FCFA).", false);
            RecalculerTotaux();
        }
        catch (Exception ex)
        {
            DefinirMessage(ex.Message, true);
        }
    }

    public void RetirerArticleDuPanier(PanierArticleRow? ligne)
    {
        if (ligne is null)
            return;

        Panier.Remove(ligne);
        RecalculerTotaux();
    }

    public async Task EnregistrerDepotAsync()
    {
        try
        {
            if (ClientSelectionne is null)
                throw new InvalidOperationException("Veuillez sélectionner un client.");
            if (Panier.Count == 0)
                throw new InvalidOperationException("Ajoutez au moins un article dans le panier avant d'enregistrer le dépôt.");

            if (!TryParseDecimal(FraisLivraisonTexte, out var frais) || frais < 0m)
                throw new InvalidOperationException("Les frais de livraison doivent être un montant positif ou nul.");
            if (!TryParseDecimal(AcompteTexte, out var acompte) || acompte < 0m)
                throw new InvalidOperationException("L'acompte doit être un montant positif ou nul.");

            var commande = await _pressingService.CreerCommandeAsync(
                ClientSelectionne.Id,
                Panier.Select(p => p.Article),
                EstExpress,
                ModeRestitution,
                EstModeLivraison ? frais : 0m,
                _employeActifId,
                acompte);

            var paiementsInitial = new List<Paiement>();
            if (acompte > 0m && _caisseService is not null)
            {
                var p = await _caisseService.EnregistrerPaiementAsync(commande.Id, acompte, ModePaiement.Especes, _employeActifId);
                paiementsInitial.Add(p);
            }

            string infoPhoto = string.Empty;
            if (_photoIndexeur is not null && !string.IsNullOrWhiteSpace(CheminPhotoTemp) && commande.Articles.Count > 0)
            {
                try
                {
                    var bytes = _bytesPhotoTemp ?? (System.IO.File.Exists(CheminPhotoTemp) ? await System.IO.File.ReadAllBytesAsync(CheminPhotoTemp) : null);
                    if (bytes is { Length: > 0 } && commande.Articles[0].Id > 0)
                    {
                        await _photoIndexeur.IndexerAsync(commande.Articles[0].Id, bytes, CheminPhotoTemp);
                        infoPhoto = " · Photo indexée IA";
                    }
                }
                catch
                {
                    infoPhoto = " · (Photo non indexée)";
                }
            }

            // Génération automatique du ticket / facture PDF professionnel avec QR Code HMAC-SHA256 + envoi e-mail pro
            DerniereCommandeId = commande.Id;
            CheminDernierPdf = null;
            StatutEmailDernierDepot = null;
            if (_pdfService is not null)
            {
                try
                {
                    var pdfBytes = await _pdfService.GenererFacturePdfAsync(commande, ClientSelectionne, paiementsInitial);
                    var dossierDocs = System.IO.Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "FreshCare", "Documents");
                    System.IO.Directory.CreateDirectory(dossierDocs);
                    var cheminPdf = System.IO.Path.Combine(dossierDocs, $"Facture_{commande.Numero}.pdf");
                    await System.IO.File.WriteAllBytesAsync(cheminPdf, pdfBytes);
                    CheminDernierPdf = cheminPdf;

                    if (_emailService is not null && !string.IsNullOrWhiteSpace(ClientSelectionne.Email))
                    {
                        var resMail = await _emailService.EnvoyerFactureAsync(ClientSelectionne, commande, pdfBytes);
                        StatutEmailDernierDepot = resMail.Succes
                            ? $"Copie PDF envoyée par e-mail à {ClientSelectionne.Email}."
                            : $"Facture PDF prête · E-mail non envoyé ({resMail.Message}).";
                    }
                    else
                    {
                        StatutEmailDernierDepot = "Facture PDF sécurisée (QR HMAC) prête à ouvrir / imprimer.";
                    }
                }
                catch (Exception exPdf)
                {
                    StatutEmailDernierDepot = $"Dépôt enregistré, mais génération PDF impossible : {exPdf.Message}";
                }
            }

            DernierResumeTicket = $"Ticket {commande.Numero} — {ClientSelectionne.ObtenirNomComplet()} · {commande.Articles.Count} article(s) · Total : {commande.MontantTotal:N0} FCFA · Reste à payer : {commande.ResteAPayer:N0} FCFA · Retrait prévu : {commande.DateRetraitPrevue:dd/MM/yyyy HH:mm}";
            DefinirMessage($"Dépôt {commande.Numero} enregistré ! Total : {commande.MontantTotal:N0} FCFA{infoPhoto}", false);

            Panier.Clear();
            AcompteTexte = "0";
            FraisLivraisonTexte = "0";
            CheminPhotoTemp = null;
            _bytesPhotoTemp = null;
            RecalculerTotaux();
        }
        catch (Exception ex)
        {
            DefinirMessage(ex.Message, true);
        }
    }

    private void RecalculerTotaux()
    {
        OnPropertyChanged(nameof(SousTotal));
        OnPropertyChanged(nameof(MajorationExpress));
        OnPropertyChanged(nameof(TauxRemise));
        OnPropertyChanged(nameof(MontantRemise));
        OnPropertyChanged(nameof(FraisLivraison));
        OnPropertyChanged(nameof(MontantTotal));
        OnPropertyChanged(nameof(ResteAPayer));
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
