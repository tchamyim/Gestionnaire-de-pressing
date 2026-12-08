using FreshCare.Core.Exceptions;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Core.Services;

/// <summary>
/// Gère l'authentification BCrypt, le blocage anti-brute-force (5 échecs = 15 min)
/// et la vérification des permissions RBAC côté logique métier.
/// </summary>
public sealed class AuthService(
    IRepository<Employe> depotEmployes,
    AuditService auditService,
    Func<DateTime>? horloge = null)
{
    private readonly Func<DateTime> _maintenant = horloge ?? (() => DateTime.Now);

    public Employe? EmployeConnecte { get; private set; }

    public static string HacherMotDePasse(string motDePasseClair)
    {
        if (string.IsNullOrWhiteSpace(motDePasseClair) || motDePasseClair.Length < 6)
            throw new ArgumentException("Le mot de passe doit contenir au moins 6 caractères.", nameof(motDePasseClair));

        return BCrypt.Net.BCrypt.HashPassword(motDePasseClair, workFactor: 11);
    }

    public static bool VerifierMotDePasse(string motDePasseClair, string hash)
    {
        if (string.IsNullOrWhiteSpace(motDePasseClair) || string.IsNullOrWhiteSpace(hash))
            return false;
        return BCrypt.Net.BCrypt.Verify(motDePasseClair, hash);
    }

    /// <summary>
    /// Crée un employé avec mot de passe haché BCrypt et trace dans l'audit.
    /// </summary>
    public async Task<Employe> CreerEmployeAsync(
        string matricule, string nom, string prenom, string telephone,
        string? email, string login, string motDePasseClair, RoleEmploye role)
    {
        var existants = await depotEmployes.ListerToutAsync();
        if (existants.Any(e => e.Login.Equals(login.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new AuthentificationException($"L'identifiant '{login}' est déjà utilisé.");

        var emp = new Employe
        {
            Matricule = matricule,
            Nom = nom,
            Prenom = prenom,
            Telephone = telephone,
            Email = email,
            Login = login,
            Role = role,
            EstActif = true
        };
        emp.DefinirMotDePasseHash(HacherMotDePasse(motDePasseClair));

        await depotEmployes.AjouterAsync(emp);
        await auditService.EnregistrerAsync(EmployeConnecte?.Id, "MODIF_EMPLOYE",
            $"Création employé {emp.ObtenirNomComplet()} (Rôle : {emp.Role}).");

        return emp;
    }

    /// <summary>
    /// Authentifie un employé (vérifie actif, verrouillage, BCrypt) et trace l'audit.
    /// </summary>
    public async Task<Employe> ConnecterAsync(string login, string motDePasseClair)
    {
        var maintenant = _maintenant();
        var tous = await depotEmployes.ListerToutAsync();
        var emp = tous.FirstOrDefault(e => e.Login.Equals(login.Trim(), StringComparison.OrdinalIgnoreCase));

        if (emp is null)
        {
            await auditService.EnregistrerAsync(null, "LOGIN_ECHEC", $"Login inconnu : '{login}'.");
            throw new AuthentificationException("Identifiant ou mot de passe incorrect.");
        }

        if (!emp.EstActif)
        {
            await auditService.EnregistrerAsync(emp.Id, "LOGIN_ECHEC", "Tentative sur un compte désactivé.");
            throw new AuthentificationException("Ce compte employé est désactivé. Contactez l'administrateur.");
        }

        if (emp.EstVerrouille(maintenant))
        {
            var reste = Math.Ceiling((emp.VerrouilleJusqua!.Value - maintenant).TotalMinutes);
            await auditService.EnregistrerAsync(emp.Id, "LOGIN_ECHEC", "Compte verrouillé (trop d'échecs).");
            throw new AuthentificationException($"Compte verrouillé. Réessayez dans {reste} minute(s).");
        }

        if (!VerifierMotDePasse(motDePasseClair, emp.MotDePasseHash))
        {
            emp.EnregistrerEchecConnexion(maintenant);
            await depotEmployes.MettreAJourAsync(emp);
            await auditService.EnregistrerAsync(emp.Id, "LOGIN_ECHEC",
                $"Mot de passe incorrect (tentative {emp.TentativesEchouees}/{Employe.MaxTentativesAvantBlocage}).");
            throw new AuthentificationException("Identifiant ou mot de passe incorrect.");
        }

        emp.ReinitialiserTentatives();
        await depotEmployes.MettreAJourAsync(emp);
        EmployeConnecte = emp;

        await auditService.EnregistrerAsync(emp.Id, "LOGIN_OK", $"Connexion réussie ({emp.Role}).");
        return emp;
    }

    public async Task DeconnecterAsync()
    {
        if (EmployeConnecte is not null)
        {
            await auditService.EnregistrerAsync(EmployeConnecte.Id, "LOGOUT", "Déconnexion volontaire.");
            EmployeConnecte = null;
        }
    }

    /// <summary>
    /// Vérifie qu'un employé est connecté et possède la permission demandée (RBAC).
    /// </summary>
    public void ExigerPermission(string permission)
    {
        if (EmployeConnecte is null)
            throw new AuthentificationException("Aucun utilisateur connecté.");

        if (!EmployeConnecte.ADroit(permission))
            throw new AccesRefuseException(EmployeConnecte.Role, permission);
    }
}