using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Tests;

/// <summary>
/// Faux dépôt en mémoire partagé par les 5 membres pour exécuter les tests xUnit
/// en quelques millisecondes sans dépendre de MySQL XAMPP.
/// </summary>
public sealed class RepositoryMemoire<T>(Func<T, int> obtenirId, Action<T, int> definirId) : IRepository<T>
    where T : class
{
    private readonly List<T> _elements = [];
    private int _prochainId = 1;

    public Task<T?> ObtenirParIdAsync(int id)
        => Task.FromResult(_elements.FirstOrDefault(e => obtenirId(e) == id));

    public Task<List<T>> ListerToutAsync()
        => Task.FromResult(_elements.ToList());

    public Task<int> AjouterAsync(T entite)
    {
        var id = obtenirId(entite);
        if (id <= 0)
        {
            id = _prochainId++;
            definirId(entite, id);
        }
        else if (id >= _prochainId)
        {
            _prochainId = id + 1;
        }

        _elements.Add(entite);
        return Task.FromResult(id);
    }

    public Task MettreAJourAsync(T entite)
    {
        var id = obtenirId(entite);
        var index = _elements.FindIndex(e => obtenirId(e) == id);
        if (index >= 0)
            _elements[index] = entite;
        return Task.CompletedTask;
    }

    public Task SupprimerAsync(int id)
    {
        _elements.RemoveAll(e => obtenirId(e) == id);
        return Task.CompletedTask;
    }
}
