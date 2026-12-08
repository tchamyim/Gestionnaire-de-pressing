using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>Gestion du parc machine et des consommables de l'atelier.</summary>
public sealed class RessourcesService(
    IRepository<Machine> machines,
    IRepository<Consommable> consommables,
    IMouvementsConsommablesRepository mouvements,
    AuditService audit)
{
    public Task<List<Machine>> ObtenirMachinesAsync() => machines.ListerToutAsync();
    public async Task<List<Machine>> ObtenirMachinesEnPanne()
        => (await machines.ListerToutAsync()).Where(m => m.Etat == EtatMachine.EnPanne).ToList();
    public async Task<List<Consommable>> ObtenirConsommablesAsync()
        => (await consommables.ListerToutAsync()).OrderBy(c => c.Nom).ToList();
    public async Task<List<Consommable>> ObtenirAlertesStock()
        => (await consommables.ListerToutAsync()).Where(c => c.EstEnAlerte).OrderBy(c => c.QuantiteStock).ToList();

    public async Task<Machine> CreerMachineAsync(Machine machine, Employe employe)
    {
        machine.Id = await machines.AjouterAsync(machine);
        await audit.EnregistrerAsync(IdAudit(employe), "MACHINE_CREEE", $"Machine {machine.Reference} enregistrée.");
        return machine;
    }

    public async Task ModifierMachineAsync(Machine machine, string nom, TypeMachine type, decimal capaciteKg, Employe employe)
    {
        machine.Modifier(nom, type, capaciteKg);
        await machines.MettreAJourAsync(machine);
        await audit.EnregistrerAsync(IdAudit(employe), "MACHINE_MODIFIEE", $"Machine {machine.Reference} modifiée.");
    }

    public Task SignalerPanneAsync(int id, Employe employe)
        => ModifierEtatMachineAsync(id, employe, m => m.SignalerPanne(), "PANNE_MACHINE");
    public Task DemarrerMachineAsync(int id, Employe employe)
        => ModifierEtatMachineAsync(id, employe, m => m.Demarrer(), "MACHINE_DEMARREE");
    public Task MettreEnMaintenanceAsync(int id, Employe employe)
        => ModifierEtatMachineAsync(id, employe, m => m.MettreEnMaintenance(), "MAINTENANCE_MACHINE");
    public Task RemettreEnServiceAsync(int id, Employe employe)
        => ModifierEtatMachineAsync(id, employe, m => m.RemettreEnService(), "MACHINE_REMISE_EN_SERVICE");

    public async Task<Consommable> CreerConsommableAsync(Consommable consommable, Employe employe)
    {
        consommable.Id = await consommables.AjouterAsync(consommable);
        await audit.EnregistrerAsync(IdAudit(employe), "CONSOMMABLE_CREE", $"Consommable {consommable.Nom} enregistré.");
        return consommable;
    }

    public async Task ModifierConsommableAsync(Consommable consommable, string nom, string unite, decimal seuilAlerte, Employe employe)
    {
        consommable.Modifier(nom, unite, seuilAlerte);
        await consommables.MettreAJourAsync(consommable);
        await audit.EnregistrerAsync(IdAudit(employe), "CONSOMMABLE_MODIFIE", $"Consommable {consommable.Nom} modifié.");
    }

    public Task<decimal> EnregistrerEntreeAsync(int id, decimal quantite, string motif, Employe employe)
        => EnregistrerMouvementAsync(id, quantite, motif, employe, TypeMouvementConsommable.Entree);

    public Task<decimal> EnregistrerSortieAsync(int id, decimal quantite, string motif, Employe employe)
        => EnregistrerMouvementAsync(id, quantite, motif, employe, TypeMouvementConsommable.Sortie);

    public Task<List<MouvementConsommable>> ObtenirMouvementsAsync() => mouvements.ListerToutAsync();

    private async Task ModifierEtatMachineAsync(int id, Employe employe, Action<Machine> action, string typeAudit)
    {
        var machine = await machines.ObtenirParIdAsync(id) ?? throw new KeyNotFoundException($"Machine #{id} introuvable.");
        action(machine);
        await machines.MettreAJourAsync(machine);
        await audit.EnregistrerAsync(IdAudit(employe), typeAudit, $"Machine {machine.Reference} : état {machine.Etat}.");
    }

    private async Task<decimal> EnregistrerMouvementAsync(int id, decimal quantite, string motif, Employe employe,
        TypeMouvementConsommable type)
    {
        if (employe.Id <= 0) throw new ArgumentException("L'employé doit être enregistré.", nameof(employe));
        if (string.IsNullOrWhiteSpace(motif)) throw new ArgumentException("Le motif est obligatoire.", nameof(motif));
        var consommable = await consommables.ObtenirParIdAsync(id)
            ?? throw new KeyNotFoundException($"Consommable #{id} introuvable.");
        if (type == TypeMouvementConsommable.Sortie && quantite > consommable.QuantiteStock)
            throw new StockInsuffisantException(consommable.Nom, consommable.QuantiteStock, quantite);
        if (quantite <= 0) throw new ArgumentOutOfRangeException(nameof(quantite));

        var mouvement = new MouvementConsommable(0, id, employe.Id, type, quantite, DateTime.Now, motif.Trim());
        var nouvelleQuantite = await mouvements.EnregistrerMouvementAsync(mouvement);
        consommable.RestaurerQuantite(nouvelleQuantite);
        await audit.EnregistrerAsync(IdAudit(employe), "MOUVEMENT_STOCK",
            $"{type} de {quantite} {consommable.Unite} pour {consommable.Nom} : {motif.Trim()}.");
        return nouvelleQuantite;
    }

    private static int? IdAudit(Employe employe) => employe.Id > 0 ? employe.Id : null;
}
