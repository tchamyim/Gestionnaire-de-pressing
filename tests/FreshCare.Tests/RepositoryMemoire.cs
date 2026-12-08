using System.Reflection;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.Tests;

/// <summary>
/// Faux dépôt en mémoire partagé par les 5 membres pour exécuter les tests xUnit
/// en quelques millisecondes sans dépendre de MySQL XAMPP.
/// </summary>
public sealed class RepositoryMemoire<T> : IRepository<T>
    where T : class
{
    private readonly Func<T, int> _obtenirId;
    private readonly Action<T, int> _definirId;
    private readonly List<T> _elements = [];
    private int _prochainId = 1;

    public RepositoryMemoire(Func<T, int> obtenirId, Action<T, int> definirId)
    {
        _obtenirId = obtenirId;
        _definirId = definirId;
    }

    public RepositoryMemoire()
    {
        PropertyInfo prop = typeof(T).GetProperty("Id")
            ?? throw new InvalidOperationException($"{typeof(T).Name} n'a pas de propriété Id.");
        _obtenirId = e => Convert.ToInt32(prop.GetValue(e));
        _definirId = (e, id) =>
        {
            if (prop.CanWrite)
                prop.SetValue(e, Convert.ChangeType(id, prop.PropertyType));
        };
    }

    public Task<T?> ObtenirParIdAsync(int id)
        => Task.FromResult(_elements.FirstOrDefault(e => _obtenirId(e) == id));

    public Task<List<T>> ListerToutAsync()
        => Task.FromResult(_elements.ToList());

    public Task<List<T>> ObtenirTousAsync() => ListerToutAsync();

    public Task<int> AjouterAsync(T entite)
    {
        var id = _obtenirId(entite);
        if (id <= 0)
        {
            id = _prochainId++;
            _definirId(entite, id);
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
        var id = _obtenirId(entite);
        var index = _elements.FindIndex(e => _obtenirId(e) == id);
        if (index >= 0)
            _elements[index] = entite;
        return Task.CompletedTask;
    }

    public Task SupprimerAsync(int id)
    {
        _elements.RemoveAll(e => _obtenirId(e) == id);
        return Task.CompletedTask;
    }
}
