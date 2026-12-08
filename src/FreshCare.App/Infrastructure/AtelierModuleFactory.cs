using FreshCare.Core.Services;
using FreshCare.Infrastructure.Data;

namespace FreshCare.App.Infrastructure;

/// <summary>Composition des modules atelier sur le dépôt MySQL partagé de l'application.</summary>
internal sealed class AtelierModuleFactory
{
    public AtelierService Atelier { get; }
    public IncidentService Incidents { get; }
    public RessourcesService Ressources { get; }

    private AtelierModuleFactory(AtelierService atelier, IncidentService incidents, RessourcesService ressources)
    {
        Atelier = atelier; Incidents = incidents; Ressources = ressources;
    }

    public static AtelierModuleFactory Creer()
    {
        var connexion = MySqlConnectionFactory.ChargerDepuisFichier();
        var audit = new AuditService(new AuditRepositoryMySql(connexion));
        var incidents = new IncidentRepositoryMySql(connexion);
        return new AtelierModuleFactory(
            new AtelierService(new CommandeRepositoryMySql(connexion), incidents, audit),
            new IncidentService(incidents, audit),
            new RessourcesService(new MachineRepositoryMySql(connexion), new ConsommableRepositoryMySql(connexion),
                new MouvementConsommableRepositoryMySql(connexion), audit));
    }
}
