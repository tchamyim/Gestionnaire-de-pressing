// DÉMO LOCALE (Junior) — ne pas committer sur main : dépôt en mémoire pour lancer les écrans sans MySQL.
using System.Linq.Expressions;
using System.Reflection;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.App.Demo;

public sealed class RepositoryDemo<T> : IRepository<T> where T : class
{
    private static readonly PropertyInfo ProprieteId = typeof(T).GetProperty("Id")
        ?? throw new InvalidOperationException($"{typeof(T).Name} n'a pas de propriété Id.");

    private readonly List<T> _elements = [];
    private readonly Lock _verrou = new(); // C# 13 / .NET 9 : type Lock dédié
    private int _dernierId;

    public Task<T?> ObtenirParIdAsync(int id)
    {
        lock (_verrou)
        {
            return Task.FromResult(_elements.FirstOrDefault(e => LireId(e) == id));
        }
    }

    public Task<IReadOnlyList<T>> ObtenirTousAsync()
    {
        lock (_verrou)
        {
            return Task.FromResult<IReadOnlyList<T>>(_elements.ToList());
        }
    }

    public Task<IReadOnlyList<T>> RechercherAsync(Expression<Func<T, bool>> filtre)
    {
        Func<T, bool> predicat = filtre.Compile();
        lock (_verrou)
        {
            return Task.FromResult<IReadOnlyList<T>>(_elements.Where(predicat).ToList());
        }
    }

    public Task<T> AjouterAsync(T entite)
    {
        lock (_verrou)
        {
            if (LireId(entite) == 0)
            {
                ProprieteId.SetValue(entite, ++_dernierId);
            }
            else
            {
                _dernierId = Math.Max(_dernierId, LireId(entite));
            }

            _elements.Add(entite);
            return Task.FromResult(entite);
        }
    }

    /// <summary>Ajout synchrone, utilisé seulement pour remplir les données de démonstration.</summary>
    public T Ajouter(T entite) => AjouterAsync(entite).GetAwaiter().GetResult();

    public Task ModifierAsync(T entite)
    {
        lock (_verrou)
        {
            int index = _elements.FindIndex(e => LireId(e) == LireId(entite));
            if (index >= 0)
            {
                _elements[index] = entite;
            }

            return Task.CompletedTask;
        }
    }

    public Task SupprimerAsync(int id)
    {
        lock (_verrou)
        {
            _elements.RemoveAll(e => LireId(e) == id);
            return Task.CompletedTask;
        }
    }

    private static int LireId(T entite) => (int)ProprieteId.GetValue(entite)!;
}
