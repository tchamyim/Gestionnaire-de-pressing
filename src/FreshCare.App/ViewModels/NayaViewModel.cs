using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.App.ViewModels;

/// <summary>Prépare, confirme ou annule les actions de l'assistante Naya.</summary>
public sealed class NayaViewModel : ViewModelBase
{
    private static readonly HashSet<string> ActionsAutorisees =
    ["VERIFIER_COMMANDE", "ENVOYER_MAIL_PRETE", "STATS_RETARDS", "CA_JOUR"];

    private readonly IServiceVocalNaya _serviceVocal;
    private readonly ICaptureMicrophone _microphone;
    private readonly INayaActionExecutor _executeur;
    private readonly INayaAuditSink _audit;
    private readonly int _employeId;
    private string _texteSaisi = "";
    private string _message = "Saisissez une demande ou enregistrez votre voix.";
    private IntentionVocale? _intentionEnAttente;
    private bool _estOccupe;

    public string TexteSaisi { get => _texteSaisi; set => SetProperty(ref _texteSaisi, value); }
    public string Message { get => _message; private set => SetProperty(ref _message, value); }
    public IntentionVocale? IntentionEnAttente
    {
        get => _intentionEnAttente;
        private set
        {
            if (SetProperty(ref _intentionEnAttente, value))
                ConfirmerCommand.NotifyCanExecuteChanged();
        }
    }
    public bool EstOccupe
    {
        get => _estOccupe;
        private set
        {
            if (SetProperty(ref _estOccupe, value))
            {
                InterpreterTexteCommand.NotifyCanExecuteChanged();
                EnregistrerVoixCommand.NotifyCanExecuteChanged();
                ConfirmerCommand.NotifyCanExecuteChanged();
                AnnulerCommand.NotifyCanExecuteChanged();
            }
        }
    }
    public string ResumeIntention => IntentionEnAttente is { } intention
        ? $"{intention.Action} · {intention.NumeroCommande ?? intention.NomClient ?? "sans référence"} · confiance {intention.Confiance:P0} ({intention.MoteurUtilise})"
        : "Aucune action en attente.";

    public AsyncRelayCommand InterpreterTexteCommand { get; }
    public AsyncRelayCommand EnregistrerVoixCommand { get; }
    public AsyncRelayCommand ConfirmerCommand { get; }
    public AsyncRelayCommand AnnulerCommand { get; }

    public NayaViewModel(
        IServiceVocalNaya serviceVocal,
        ICaptureMicrophone microphone,
        INayaActionExecutor executeur,
        INayaAuditSink audit,
        int employeId)
    {
        _serviceVocal = serviceVocal ?? throw new ArgumentNullException(nameof(serviceVocal));
        _microphone = microphone ?? throw new ArgumentNullException(nameof(microphone));
        _executeur = executeur ?? throw new ArgumentNullException(nameof(executeur));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        if (employeId <= 0)
            throw new ArgumentOutOfRangeException(nameof(employeId));
        _employeId = employeId;

        InterpreterTexteCommand = new AsyncRelayCommand(InterpreterTexteAsync, () => !EstOccupe);
        EnregistrerVoixCommand = new AsyncRelayCommand(EnregistrerEtInterpreterAsync, () => !EstOccupe);
        ConfirmerCommand = new AsyncRelayCommand(ConfirmerAsync, PeutConfirmer);
        AnnulerCommand = new AsyncRelayCommand(AnnulerAsync, () => !EstOccupe && IntentionEnAttente is not null);
    }

    private async Task InterpreterTexteAsync()
    {
        if (string.IsNullOrWhiteSpace(TexteSaisi))
        {
            Message = "Saisissez une commande avant de lancer l'interprétation.";
            return;
        }
        await InterpreterAsync(null, TexteSaisi.Trim());
    }

    private async Task EnregistrerEtInterpreterAsync()
    {
        EstOccupe = true;
        try
        {
            Message = "Écoute en cours…";
            var audio = await _microphone.EnregistrerAsync(TimeSpan.FromSeconds(6));
            await InterpreterInterneAsync(audio, null);
        }
        catch (Exception ex)
        {
            IntentionEnAttente = null;
            Message = ex.Message;
        }
        finally
        {
            EstOccupe = false;
        }
    }

    private async Task InterpreterAsync(byte[]? audio, string? transcription)
    {
        EstOccupe = true;
        try
        {
            await InterpreterInterneAsync(audio, transcription);
        }
        catch (Exception ex)
        {
            IntentionEnAttente = null;
            Message = $"Interprétation impossible : {ex.Message}";
        }
        finally
        {
            EstOccupe = false;
        }
    }

    private async Task InterpreterInterneAsync(byte[]? audio, string? transcription)
    {
        IntentionEnAttente = null;
        var intention = await _serviceVocal.InterpreterCommandeVocaleAsync(audio, transcription);
        OnPropertyChanged(nameof(ResumeIntention));
        if (!ActionsAutorisees.Contains(intention.Action))
        {
            Message = "Je n'ai pas reconnu une action autorisée. Reformulez votre demande.";
            return;
        }

        IntentionEnAttente = intention;
        OnPropertyChanged(nameof(ResumeIntention));
        Message = intention.Confiance < 0.75
            ? "La demande reste incertaine. Annulez et reformulez-la avant toute action."
            : "Vérifiez l'action proposée. Rien ne sera exécuté sans votre confirmation.";
    }

    private async Task ConfirmerAsync()
    {
        if (!PeutConfirmer())
            return;

        var intention = IntentionEnAttente!;
        EstOccupe = true;
        try
        {
            var detail = $"Action {intention.Action}; commande {intention.NumeroCommande ?? "non précisée"}.";
            // L'audit d'approbation précède l'action : sans trace écrite, l'action n'est pas lancée.
            await _audit.EnregistrerAsync(_employeId, "ACTION_NAYA", $"Confirmation explicite; {detail}");
            var resultat = await _executeur.ExecuterAsync(_employeId, intention);
            IntentionEnAttente = null;
            Message = string.IsNullOrWhiteSpace(resultat) ? "Action terminée." : resultat;
            try
            {
                await _audit.EnregistrerAsync(_employeId, "ACTION_NAYA_EXECUTEE", detail);
            }
            catch (Exception exAudit)
            {
                Message += $" (Audit de résultat non confirmé : {exAudit.Message})";
            }
            try
            {
                _serviceVocal.Parler(Message);
            }
            catch
            {
                Message += " (réponse vocale indisponible)";
            }
        }
        catch (Exception ex)
        {
            try
            {
                await _audit.EnregistrerAsync(_employeId, "ACTION_NAYA_ECHEC", $"Action {intention.Action}; {ex.GetType().Name}.");
            }
            catch
            {
                // L'erreur principale reste visible; la couche d'audit doit signaler son propre échec en production.
            }
            Message = $"Action non exécutée : {ex.Message}";
        }
        finally
        {
            EstOccupe = false;
        }
    }

    private async Task AnnulerAsync()
    {
        if (IntentionEnAttente is not { } intention)
            return;
        EstOccupe = true;
        try
        {
            await _audit.EnregistrerAsync(_employeId, "ACTION_NAYA_ANNULEE", $"Action {intention.Action}; commande {intention.NumeroCommande ?? "non précisée"}.");
            IntentionEnAttente = null;
            OnPropertyChanged(nameof(ResumeIntention));
            Message = "Action annulée et enregistrée.";
        }
        catch (Exception ex)
        {
            Message = $"Annulation effectuée, mais audit impossible : {ex.Message}";
        }
        finally
        {
            EstOccupe = false;
        }
    }

    private bool PeutConfirmer()
        => !EstOccupe && IntentionEnAttente is { Confiance: >= 0.75 } intention && ActionsAutorisees.Contains(intention.Action);
}
