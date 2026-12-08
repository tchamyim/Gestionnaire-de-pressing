using System.Collections.ObjectModel;
using FreshCare.App.Configuration;
using FreshCare.Infrastructure.Vision;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.App.ViewModels;

public interface IPhotoSearchCandidateProvider
{
    /// <summary>Retourne uniquement les articles des commandes non livrées.</summary>
    Task<List<CandidatPhotoArticle>> ListerCandidatsActifsAsync();
}

public sealed class PhotoSearchViewModel : ViewModelBase
{
    private readonly IServiceVision _vision;
    private readonly IPhotoSearchCandidateProvider _candidats;
    private string _message = "Prenez une photo du vêtement ou importez-en une.";
    private bool _estOccupe;
    private PhotoCaptureResult? _derniereCapture;

    public ObservableCollection<ResultatRecherchePhoto> Resultats { get; } = [];
    public string? PhotoStorageDirectory { get; } = PhotoStorageSettings.ResolveDirectory();
    public string Message { get => _message; private set => SetProperty(ref _message, value); }
    public bool EstOccupe { get => _estOccupe; private set => SetProperty(ref _estOccupe, value); }
    public PhotoCaptureResult? DerniereCapture { get => _derniereCapture; private set => SetProperty(ref _derniereCapture, value); }
    public AsyncRelayCommand RechercherCommand { get; }

    public PhotoSearchViewModel(IServiceVision vision, IPhotoSearchCandidateProvider candidats)
    {
        _vision = vision ?? throw new ArgumentNullException(nameof(vision));
        _candidats = candidats ?? throw new ArgumentNullException(nameof(candidats));
        RechercherCommand = new AsyncRelayCommand(RechercherAsync, () => DerniereCapture is not null && !EstOccupe);
    }

    public void DefinirCapture(PhotoCaptureResult capture)
    {
        DerniereCapture = capture ?? throw new ArgumentNullException(nameof(capture));
        Resultats.Clear();
        Message = "Photo prête pour la recherche.";
        RechercherCommand.NotifyCanExecuteChanged();
    }

    private async Task RechercherAsync()
    {
        if (DerniereCapture is null)
            return;

        EstOccupe = true;
        Resultats.Clear();
        try
        {
            var candidats = await _candidats.ListerCandidatsActifsAsync();
            var resultats = await _vision.RechercherParPhotoAsync(DerniereCapture.ImageJpeg, candidats);
            foreach (var resultat in resultats.Take(3))
                Resultats.Add(resultat);
            Message = Resultats.Count == 0
                ? "Aucune correspondance trouvée parmi les commandes actives."
                : $"{Resultats.Count} correspondance(s), moteur {Resultats[0].MoteurUtilise}.";
        }
        catch (Exception ex)
        {
            Message = $"Recherche impossible : {ex.Message}";
        }
        finally
        {
            EstOccupe = false;
            RechercherCommand.NotifyCanExecuteChanged();
        }
    }
}
