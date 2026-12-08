namespace FreshCare.Core.Modele.Interfaces;

/// <summary>Persiste le mouvement et applique la variation de stock dans une même transaction.</summary>
public interface IMouvementsConsommablesRepository
{
    Task<decimal> EnregistrerMouvementAsync(MouvementConsommable mouvement);
    Task<List<MouvementConsommable>> ListerToutAsync();
}
