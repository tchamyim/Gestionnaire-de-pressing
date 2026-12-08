namespace FreshCare.Core.Modele;

/// <summary>
/// Entrée immuable du journal d'audit (table journal_audit en ajout seul — RG-19).
/// Trace chaque action sensible avec date, employé, nom du poste et détails.
/// </summary>
public record JournalAudit(
    long Id,
    DateTime DateAction,
    int? EmployeId,
    string NomPoste,
    string TypeAction,
    string Details)
{
    public override string ToString()
        => $"[{DateAction:dd/MM/yyyy HH:mm:ss}] ({NomPoste}) {TypeAction} : {Details}";
}