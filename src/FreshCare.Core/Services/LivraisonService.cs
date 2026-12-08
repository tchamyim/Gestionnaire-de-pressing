using System.Globalization;
using System.Text.RegularExpressions;
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>
/// Règles métier des missions de collecte et de livraison.
/// Les ports injectés seront raccordés aux dépôts MySQL et aux services communs du projet.
/// </summary>
public sealed class LivraisonService
{
    private static readonly Regex FormatCreneau = new(
        @"^(?<debut>(?:[01]\d|2[0-3]):[0-5]\d)\s*-\s*(?<fin>(?:[01]\d|2[0-3]):[0-5]\d)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly IRepository<Livraison> _livraisons;
    private readonly IEmployeActiviteProvider _employes;
    private readonly ICommandeLivraisonGateway _commandes;
    private readonly ILivraisonAuditSink _audit;
    private readonly Func<DateTime> _maintenant;

    public LivraisonService(
        IRepository<Livraison> livraisons,
        IEmployeActiviteProvider employes,
        ICommandeLivraisonGateway commandes,
        ILivraisonAuditSink audit,
        Func<DateTime>? maintenant = null)
    {
        _livraisons = livraisons ?? throw new ArgumentNullException(nameof(livraisons));
        _employes = employes ?? throw new ArgumentNullException(nameof(employes));
        _commandes = commandes ?? throw new ArgumentNullException(nameof(commandes));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _maintenant = maintenant ?? (() => DateTime.Now);
    }

    public async Task<Livraison> PlanifierMissionAsync(Livraison mission)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ValiderDateEtCreneau(mission.DateLivraisonPrevue, mission.CreneauHoraire);

        if (!await _employes.EstLivreurActifAsync(mission.LivreurId))
            throw new MissionLivraisonInvalideException($"Le livreur #{mission.LivreurId} n'existe pas ou n'est pas actif.");

        if (mission.TypeMission == TypeMissionLivraison.Livraison)
        {
            var etat = await _commandes.ObtenirEtatLivraisonAsync(mission.CommandeId!.Value)
                ?? throw new CommandeIntrouvableException($"#{mission.CommandeId.Value}");
            if (etat.Statut != StatutCommande.Prete)
                throw new MissionLivraisonInvalideException($"La commande '{etat.NumeroCommande}' doit être prête avant sa planification.");
        }

        var id = await _livraisons.AjouterAsync(mission);
        await _audit.EnregistrerAsync(mission.LivreurId, "MISSION_LIVRAISON_PLANIFIEE",
            $"Mission #{id}, type {mission.TypeMission}, client #{mission.ClientId}, date {mission.DateLivraisonPrevue:yyyy-MM-dd}, créneau {mission.CreneauHoraire}.");
        return mission;
    }

    public async Task<List<Livraison>> ListerMissionsParLivreurAsync(int livreurId, DateTime? date = null)
    {
        if (livreurId <= 0)
            throw new ArgumentOutOfRangeException(nameof(livreurId));

        var missions = await _livraisons.ListerToutAsync();
        var resultat = missions
            .Where(m => m.LivreurId == livreurId && (date is null || m.DateLivraisonPrevue.Date == date.Value.Date))
            .OrderBy(m => ObtenirHeureDebut(m.CreneauHoraire))
            .ThenBy(m => m.Id)
            .ToList();
        return resultat;
    }

    public async Task<List<Livraison>> ListerMissionsAsync(DateTime? date = null)
    {
        var missions = await _livraisons.ListerToutAsync();
        return missions
            .Where(m => date is null || m.DateLivraisonPrevue.Date == date.Value.Date)
            .OrderBy(m => m.DateLivraisonPrevue.Date)
            .ThenBy(m => ObtenirHeureDebut(m.CreneauHoraire))
            .ThenBy(m => m.LivreurId)
            .ToList();
    }

    public async Task DemarrerMissionAsync(int livraisonId, int livreurId)
    {
        var mission = await ObtenirMissionAsync(livraisonId);
        VerifierLivreurAssigne(mission, livreurId);

        mission.Demarrer();
        if (mission.TypeMission == TypeMissionLivraison.Livraison)
            await _commandes.DemarrerLivraisonAsync(mission);
        else
            await _livraisons.MettreAJourAsync(mission);
        await _audit.EnregistrerAsync(livreurId, "MISSION_LIVRAISON_DEMARREE",
            $"Mission #{mission.Id}, type {mission.TypeMission}, client #{mission.ClientId}.");
    }

    public async Task ConfirmerLivraisonAsync(int livraisonId, int livreurId, string? preuveOuCommentaire = null)
    {
        var mission = await ObtenirMissionAsync(livraisonId);
        VerifierLivreurAssigne(mission, livreurId);
        if (mission.Statut != StatutLivraison.EnCours)
            throw new MissionLivraisonInvalideException("La mission doit être en cours avant sa confirmation.");

        var maintenant = _maintenant();
        if (mission.TypeMission == TypeMissionLivraison.Livraison)
        {
            var commandeId = mission.CommandeId!.Value;
            var etat = await _commandes.ObtenirEtatLivraisonAsync(commandeId)
                ?? throw new CommandeIntrouvableException($"#{commandeId}");
            if (!etat.PeutEtreLivree)
                throw new RetraitImpossibleException(etat.NumeroCommande, etat.ResteAPayer);

            // Le dépôt de commandes doit revérifier le solde/crédit et passer la commande à Livree
            // dans la même transaction pour résister aux mises à jour concurrentes.
            mission.Confirmer(maintenant, preuveOuCommentaire);
            if (!await _commandes.ConfirmerLivraisonAsync(mission, maintenant))
                throw new RetraitImpossibleException(etat.NumeroCommande, etat.ResteAPayer);
        }
        else
        {
            mission.Confirmer(maintenant, preuveOuCommentaire);
            await _livraisons.MettreAJourAsync(mission);
        }
        await _audit.EnregistrerAsync(livreurId, "MISSION_LIVRAISON_CONFIRMEE",
            $"Mission #{mission.Id}, commande #{mission.CommandeId?.ToString(CultureInfo.InvariantCulture) ?? "aucune"}, preuve: {mission.PreuveOuCommentaire ?? "non fournie"}.");
    }

    public async Task SignalerEchecClientAbsentAsync(int livraisonId, int livreurId, string commentaire)
    {
        var mission = await ObtenirMissionAsync(livraisonId);
        VerifierLivreurAssigne(mission, livreurId);
        if (mission.Statut != StatutLivraison.EnCours)
            throw new MissionLivraisonInvalideException("La mission doit être en cours avant de signaler l'absence du client.");
        if (string.IsNullOrWhiteSpace(commentaire))
            throw new ArgumentException("Un commentaire est obligatoire.", nameof(commentaire));

        mission.SignalerClientAbsent(_maintenant(), commentaire);
        if (mission.TypeMission == TypeMissionLivraison.Livraison)
            await _commandes.RemettrePreteAsync(mission);
        else
            await _livraisons.MettreAJourAsync(mission);
        await _audit.EnregistrerAsync(livreurId, "MISSION_LIVRAISON_ECHEC",
            $"Mission #{mission.Id}, commande #{mission.CommandeId?.ToString(CultureInfo.InvariantCulture) ?? "aucune"}, motif: {commentaire.Trim()}.");
    }

    private async Task<Livraison> ObtenirMissionAsync(int livraisonId)
    {
        if (livraisonId <= 0)
            throw new ArgumentOutOfRangeException(nameof(livraisonId));
        return await _livraisons.ObtenirParIdAsync(livraisonId)
            ?? throw new LivraisonIntrouvableException(livraisonId);
    }

    private static void VerifierLivreurAssigne(Livraison mission, int livreurId)
    {
        if (livreurId <= 0 || mission.LivreurId != livreurId)
            throw new MissionLivraisonInvalideException("Seul le livreur assigné peut mettre à jour cette mission.");
    }

    private void ValiderDateEtCreneau(DateTime date, string creneau)
    {
        var maintenant = _maintenant();
        if (date.Date < maintenant.Date)
            throw new MissionLivraisonInvalideException("La date prévue ne peut pas être dans le passé.");

        var match = FormatCreneau.Match(creneau);
        if (!match.Success ||
            !TimeSpan.TryParseExact(match.Groups["debut"].Value, "hh\\:mm", CultureInfo.InvariantCulture, out var debut) ||
            !TimeSpan.TryParseExact(match.Groups["fin"].Value, "hh\\:mm", CultureInfo.InvariantCulture, out var fin) ||
            debut >= fin)
            throw new MissionLivraisonInvalideException("Le créneau doit respecter le format HH:mm-HH:mm et avoir une heure de fin après le début.");

        if (date.Date == maintenant.Date && debut <= maintenant.TimeOfDay)
            throw new MissionLivraisonInvalideException("Le début du créneau doit encore être à venir aujourd'hui.");
    }

    private static TimeSpan ObtenirHeureDebut(string creneau)
    {
        var match = FormatCreneau.Match(creneau);
        return match.Success && TimeSpan.TryParseExact(match.Groups["debut"].Value, "hh\\:mm", CultureInfo.InvariantCulture, out var heure)
            ? heure
            : TimeSpan.MaxValue;
    }
}
