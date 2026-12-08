namespace FreshCare.Core.Modele.Interfaces;

/// <summary>
/// Interface générique de persistance asynchrone (Inversion de dépendance).
/// Implémentée par RepositoryMySql en production et RepositoryMemoire dans xUnit.
/// </summary>
public interface IRepository<T> where T : class
{
    Task<T?> ObtenirParIdAsync(int id);
    Task<List<T>> ListerToutAsync();
    Task<int> AjouterAsync(T entite);
    Task MettreAJourAsync(T entite);
    Task SupprimerAsync(int id);

    // Alias de compatibilité (Module 4 — Junior)
    Task<List<T>> ObtenirTousAsync() => ListerToutAsync();
    async Task<List<T>> RechercherAsync(Func<T, bool> predicat)
        => (await ListerToutAsync()).Where(predicat).ToList();
}
