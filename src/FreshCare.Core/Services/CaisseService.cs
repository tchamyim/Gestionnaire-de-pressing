// [T4.2] Junior — Module 4 : Service Caisse & Paiements (Espèces vs Électronique)
using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>
/// Caisse Fresh &amp; Care : encaissements, tiroir espèces et rapport Z.
/// Règle d'or : seules les ESPÈCES (et les entrées/sorties manuelles) changent le tiroir-caisse.
/// Mobile Money, Carte et Virement soldent l'impayé du client sans toucher au tiroir.
/// La table paiements est la source unique de vérité du « déjà payé ».
/// </summary>
public sealed class CaisseService(
    IRepository<Commande> commandes,
    IRepository<Paiement> paiements,
    IRepository<MouvementCaisse> mouvements,
    AuditService audit,
    ISignatureHmac signature,
    TimeProvider? horloge = null)
{
    // TimeProvider (.NET 8+) : l'heure est injectable, donc les tests sont reproductibles.
    private readonly TimeProvider _horloge = horloge ?? TimeProvider.System;

    // ─────────────────────────── Paiements ───────────────────────────

    /// <summary>
    /// Encaisse un paiement sur une commande. Règle : 0 &lt; montant &lt;= reste à payer.
    /// Calcule aussi la signature HMAC du futur QR code du reçu.
    /// </summary>
    /// <exception cref="PaiementInvalideException">Commande introuvable/annulée/soldée ou montant hors limites (le refus est tracé dans l'audit).</exception>
    public async Task<Paiement> EnregistrerPaiementAsync(int commandeId, decimal montant, ModePaiement mode, int employeId)
    {
        Commande commande = await commandes.ObtenirParIdAsync(commandeId)
            ?? throw new PaiementInvalideException($"Commande n°{commandeId} introuvable.");

        decimal reste = commande.MontantTotal - await CalculerMontantPayeAsync(commandeId);

        string? motifRefus =
            commande.Statut == StatutCommande.Annulee ? "Impossible d'encaisser une commande annulée."
            : reste <= 0 ? "Cette commande est déjà entièrement payée."
            : montant <= 0 ? "Le montant doit être supérieur à 0 FCFA."
            : montant > reste ? $"Le montant ({montant.EnFcfa}) dépasse le reste à payer ({reste.EnFcfa})."
            : null;

        if (motifRefus is not null)
        {
            await audit.EnregistrerAsync(employeId, "PAIEMENT_REFUSE",
                $"{commande.Numero} : {montant.EnFcfa} en {mode.Libelle} refusé — {motifRefus}");
            throw new PaiementInvalideException(motifRefus);
        }

        // 1) Brouillon sans signature (Id = 0 : MySQL attribuera le vrai Id).
        var brouillon = new Paiement(0, commandeId, employeId, MaintenantALaSeconde(), montant, mode, "");

        // 2) Signature HMAC du contenu du QR code qui sera imprimé sur le reçu.
        string signatureQr = signature.GenererSignatureHmac(ContenuQr.PourRecu(brouillon, commande.Numero).Payload);

        // 3) « with » crée une copie du record avec la signature (le record reste immuable).
        var aEnregistrer = brouillon with { SignatureQrHmac = signatureQr };
        int idPaiement = await paiements.AjouterAsync(aEnregistrer);
        Paiement paiement = aEnregistrer with { Id = idPaiement };

        await audit.EnregistrerAsync(employeId, "PAIEMENT",
            $"{commande.Numero} : {montant.EnFcfa} en {mode.Libelle} — reste {(reste - montant).EnFcfa}");

        return paiement;
    }

    /// <summary>Somme de tous les paiements déjà enregistrés pour la commande.</summary>
    public async Task<decimal> CalculerMontantPayeAsync(int commandeId)
    {
        var paiementsCommande = await paiements.RechercherAsync(p => p.CommandeId == commandeId);
        return paiementsCommande.Sum(p => p.Montant);
    }

    /// <summary>Reste à payer = total de la commande − paiements en base (jamais négatif).</summary>
    public async Task<decimal> CalculerResteAPayerAsync(int commandeId)
    {
        Commande commande = await commandes.ObtenirParIdAsync(commandeId)
            ?? throw new PaiementInvalideException($"Commande n°{commandeId} introuvable.");

        return Math.Max(0m, commande.MontantTotal - await CalculerMontantPayeAsync(commandeId));
    }

    /// <summary>Historique des paiements d'une commande (acomptes puis solde), du plus ancien au plus récent.</summary>
    public async Task<IReadOnlyList<Paiement>> ObtenirPaiementsCommandeAsync(int commandeId)
    {
        var paiementsCommande = await paiements.RechercherAsync(p => p.CommandeId == commandeId);
        return paiementsCommande.OrderBy(p => p.DatePaiement).ToList();
    }

    // ─────────────────────────── Tiroir espèces ───────────────────────────

    /// <summary>Entrée (fond de caisse, appoint) ou sortie (achat, versement banque) d'espèces.</summary>
    /// <exception cref="MouvementCaisseInvalideException">Montant &lt;= 0, motif trop court ou sortie supérieure au tiroir.</exception>
    public async Task<MouvementCaisse> EnregistrerMouvementCaisseAsync(TypeMouvementCaisse type, decimal montant,
        string? motif, int employeId)
    {
        string motifPropre = (motif ?? "").Trim();

        if (montant <= 0)
        {
            throw new MouvementCaisseInvalideException("Le montant doit être supérieur à 0 FCFA.");
        }

        if (motifPropre.Length < 3)
        {
            throw new MouvementCaisseInvalideException("Indiquez un motif (au moins 3 caractères).");
        }

        if (type == TypeMouvementCaisse.Sortie)
        {
            decimal solde = await CalculerSoldeEspecesAsync();
            if (montant > solde)
            {
                await audit.EnregistrerAsync(employeId, "CAISSE_REFUS",
                    $"Sortie de {montant.EnFcfa} refusée ({motifPropre}) — tiroir : {solde.EnFcfa}");
                throw new MouvementCaisseInvalideException(
                    $"Sortie impossible : il n'y a que {solde.EnFcfa} dans le tiroir.");
            }
        }

        var mouvement = new MouvementCaisse(0, employeId, MaintenantALaSeconde(), type, montant, motifPropre);
        int idMouvement = await mouvements.AjouterAsync(mouvement);
        MouvementCaisse enregistre = mouvement with { Id = idMouvement };

        await audit.EnregistrerAsync(employeId,
            type == TypeMouvementCaisse.Entree ? "CAISSE_ENTREE" : "CAISSE_SORTIE",
            $"{montant.EnFcfa} — {motifPropre}");

        return enregistre;
    }

    /// <summary>Solde théorique actuel du tiroir : paiements en ESPÈCES + entrées − sorties.</summary>
    public async Task<decimal> CalculerSoldeEspecesAsync()
    {
        var paiementsEspeces = await paiements.RechercherAsync(p => p.Mode == ModePaiement.Especes);
        var tousMouvements = await mouvements.ObtenirTousAsync();
        return CalculerSoldeEspeces(paiementsEspeces, tousMouvements);
    }

    /// <summary>
    /// Calcul « pur » du solde espèces (LINQ, sans base de données) : utilisé par le service et par les tests.
    /// Les paiements Mobile Money / Carte / Virement sont ignorés : ils n'entrent pas dans le tiroir.
    /// </summary>
    public static decimal CalculerSoldeEspeces(IEnumerable<Paiement> lesPaiements, IEnumerable<MouvementCaisse> lesMouvements) =>
        lesPaiements.Where(p => p.EstEnEspeces).Sum(p => p.Montant)
        + lesMouvements.Sum(m => m.MontantSigne);

    /// <summary>Les derniers mouvements manuels (panneau « Caisse espèces » du dashboard).</summary>
    public async Task<IReadOnlyList<MouvementCaisse>> ObtenirDerniersMouvementsAsync(int nombre = 5)
    {
        var tousMouvements = await mouvements.ObtenirTousAsync();
        return tousMouvements.OrderByDescending(m => m.DateMouvement).Take(nombre).ToList();
    }

    // ─────────────────────────── Rapport Z ───────────────────────────

    /// <summary>Clôture de caisse d'une journée : totaux par mode, mouvements, soldes d'ouverture et de clôture.</summary>
    public async Task<RapportCaisseZ> GenererRapportZAsync(DateTime jour)
    {
        DateTime debut = jour.Date;
        DateTime fin = debut.AddDays(1);

        var paiementsDuJour = await paiements.RechercherAsync(p => p.DatePaiement >= debut && p.DatePaiement < fin);
        var mouvementsDuJour = await mouvements.RechercherAsync(m => m.DateMouvement >= debut && m.DateMouvement < fin);

        // Solde d'ouverture = tout ce qui est entré/sorti du tiroir AVANT ce jour.
        var especesAvant = await paiements.RechercherAsync(p => p.Mode == ModePaiement.Especes && p.DatePaiement < debut);
        var mouvementsAvant = await mouvements.RechercherAsync(m => m.DateMouvement < debut);
        decimal soldeOuverture = CalculerSoldeEspeces(especesAvant, mouvementsAvant);

        return ConstruireRapportZ(DateOnly.FromDateTime(debut), _horloge.GetLocalNow().DateTime,
            paiementsDuJour, mouvementsDuJour, soldeOuverture);
    }

    /// <summary>
    /// Assemble le rapport Z en LINQ : GroupBy par mode de paiement, puis on complète avec les modes
    /// sans paiement (0 FCFA) pour que le rapport affiche toujours les 4 lignes.
    /// </summary>
    public static RapportCaisseZ ConstruireRapportZ(DateOnly jour, DateTime dateGeneration,
        IEnumerable<Paiement> paiementsDuJour, IEnumerable<MouvementCaisse> mouvementsDuJour, decimal soldeOuverture)
    {
        var totauxParMode = paiementsDuJour
            .GroupBy(p => p.Mode)
            .ToDictionary(g => g.Key, g => new LigneRapportZ(g.Key, g.Count(), g.Sum(p => p.Montant)));

        List<LigneRapportZ> lignes = Enum.GetValues<ModePaiement>()
            .Select(mode => totauxParMode.GetValueOrDefault(mode) ?? new LigneRapportZ(mode, 0, 0m))
            .ToList();

        List<MouvementCaisse> mouvementsTries = mouvementsDuJour.OrderBy(m => m.DateMouvement).ToList();

        return new RapportCaisseZ(jour, dateGeneration, lignes, mouvementsTries, soldeOuverture);
    }

    // ─────────────────────────── Outils ───────────────────────────

    /// <summary>
    /// Heure actuelle arrondie à la seconde. MySQL (DATETIME) ne garde pas les millisecondes :
    /// sans cet arrondi, le QR d'un reçu réimprimé ne correspondrait plus à sa signature.
    /// </summary>
    private DateTime MaintenantALaSeconde()
    {
        DateTime t = _horloge.GetLocalNow().DateTime;
        return new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, t.Second, t.Kind);
    }
}
