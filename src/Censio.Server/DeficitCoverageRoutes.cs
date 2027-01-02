using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Where the routes load and unload one good. Stations on unknown islands are left out, so they pass nothing on.
/// </summary>
internal sealed class DeficitCoverageRoutes
{
    #region Fields

    /// <summary>
    /// The routes that load the good at each island.
    /// </summary>
    private readonly Dictionary<IslandKey, List<int>> _loading = [];

    /// <summary>
    /// The islands each route unloads the good at.
    /// </summary>
    private readonly Dictionary<int, List<IslandKey>> _unloading = [];

    #endregion // Fields

    #region Methods

    /// <summary>
    /// Collects the routes of every good.
    /// </summary>
    /// <param name="routes">The counting routes</param>
    /// <param name="known">The known islands</param>
    /// <returns>The routes by product GUID</returns>
    public static Dictionary<int, DeficitCoverageRoutes> Collect(IReadOnlyList<ContractTradeRoute> routes, IReadOnlySet<IslandKey> known)
    {
        var goods = new Dictionary<int, DeficitCoverageRoutes>();

        for (var route = 0; route < routes.Count; route++)
        {
            foreach (var station in routes[route].Stations)
            {
                var island = new IslandKey(station.SessionGuid, station.IslandId, station.AreaIndex);

                if (known.Contains(island) == false)
                {
                    continue;
                }

                foreach (var productGuid in station.Loads)
                {
                    Add(Of(goods, productGuid)._loading, island, route);
                }

                foreach (var productGuid in station.Unloads)
                {
                    Add(Of(goods, productGuid)._unloading, route, island);
                }
            }
        }

        return goods;
    }

    /// <summary>
    /// Gives the islands the good of an island can be brought to, directly or over further islands.
    /// </summary>
    /// <param name="start">The island the good comes from</param>
    /// <returns>Each reached island once, without the start</returns>
    public IEnumerable<IslandKey> Reach(IslandKey start)
    {
        var islands = new HashSet<IslandKey>
                      {
                          start
                      };
        var routes = new HashSet<int>();
        var pending = new Queue<IslandKey>();

        pending.Enqueue(start);

        while (pending.TryDequeue(out var island))
        {
            foreach (var route in _loading.GetValueOrDefault(island, []).Where(routes.Add))
            {
                foreach (var next in _unloading.GetValueOrDefault(route, []).Where(islands.Add))
                {
                    pending.Enqueue(next);

                    yield return next;
                }
            }
        }
    }

    /// <summary>
    /// Gives the routes of a good, creating them at the first use.
    /// </summary>
    /// <param name="goods">The routes by product GUID</param>
    /// <param name="productGuid">The product GUID</param>
    /// <returns>The routes of the good</returns>
    private static DeficitCoverageRoutes Of(Dictionary<int, DeficitCoverageRoutes> goods, int productGuid)
    {
        if (goods.TryGetValue(productGuid, out var routes) == false)
        {
            routes = new DeficitCoverageRoutes();
            goods.Add(productGuid, routes);
        }

        return routes;
    }

    /// <summary>
    /// Adds a value to the list of a key.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <typeparam name="TValue">The type of the value</typeparam>
    /// <param name="lists">The lists by key</param>
    /// <param name="key">The key</param>
    /// <param name="value">The value</param>
    private static void Add<TKey, TValue>(Dictionary<TKey, List<TValue>> lists, TKey key, TValue value)
        where TKey : notnull
    {
        if (lists.TryGetValue(key, out var list) == false)
        {
            list = [];
            lists.Add(key, list);
        }

        list.Add(value);
    }

    #endregion // Methods
}