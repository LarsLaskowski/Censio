using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Where the routes load and unload one good. Stations on unknown islands are left out, so they pass nothing on. The islands and
/// routes of the good are numbered once, so a search hashes no key.
/// </summary>
internal sealed class DeficitCoverageRoutes
{
    #region Fields

    /// <summary>
    /// The number of each island a route loads or unloads the good at.
    /// </summary>
    private readonly Dictionary<IslandKey, int> _numbers = [];

    /// <summary>
    /// For each island number the numbers of the routes that load the good there.
    /// </summary>
    private readonly List<List<int>> _loading = [];

    /// <summary>
    /// For each route number the numbers of the islands the route unloads the good at.
    /// </summary>
    private readonly List<List<int>> _unloading = [];

    /// <summary>
    /// The position in the counting routes of the route numbered last.
    /// </summary>
    private int _lastRoute = -1;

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
                    Of(goods, productGuid).AddLoad(island, route);
                }

                foreach (var productGuid in station.Unloads)
                {
                    Of(goods, productGuid).AddUnload(route, island);
                }
            }
        }

        return goods;
    }

    /// <summary>
    /// Gives for each supplier the consumers the good can be brought to, directly or over further islands.
    /// </summary>
    /// <param name="amounts">The suppliers and consumers of the good</param>
    /// <returns>For each supplier the positions of the consumers it reaches, each once</returns>
    public List<List<int>> Reach(DeficitCoverageAmounts amounts)
    {
        var consumerOf = new int[_loading.Count];

        Array.Fill(consumerOf, -1);

        for (var consumer = 0; consumer < amounts.Consumers.Count; consumer++)
        {
            if (_numbers.TryGetValue(amounts.Consumers[consumer].Island, out var number))
            {
                consumerOf[number] = consumer;
            }
        }

        var search = new DeficitCoverageSearch(_loading, _unloading, consumerOf);
        var reach = new List<List<int>>(amounts.Suppliers.Count);

        foreach (var (island, _) in amounts.Suppliers)
        {
            reach.Add(_numbers.TryGetValue(island, out var start) ? search.Find(start) : []);
        }

        return reach;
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
    /// Records that a route loads the good at an island.
    /// </summary>
    /// <param name="island">The island</param>
    /// <param name="route">The position of the route, not below that of an earlier call</param>
    private void AddLoad(IslandKey island, int route)
    {
        var number = NumberOf(island);

        _loading[number].Add(NumberOf(route));
    }

    /// <summary>
    /// Records that a route unloads the good at an island.
    /// </summary>
    /// <param name="route">The position of the route, not below that of an earlier call</param>
    /// <param name="island">The island</param>
    private void AddUnload(int route, IslandKey island)
    {
        var number = NumberOf(route);

        _unloading[number].Add(NumberOf(island));
    }

    /// <summary>
    /// Gives the number of an island, numbering it at the first use.
    /// </summary>
    /// <param name="island">The island</param>
    /// <returns>The number</returns>
    private int NumberOf(IslandKey island)
    {
        if (_numbers.TryGetValue(island, out var number) == false)
        {
            number = _loading.Count;
            _numbers.Add(island, number);
            _loading.Add([]);
        }

        return number;
    }

    /// <summary>
    /// Gives the number of a route, numbering it at the first use. The routes come one after another.
    /// </summary>
    /// <param name="route">The position of the route</param>
    /// <returns>The number</returns>
    private int NumberOf(int route)
    {
        if (route != _lastRoute)
        {
            _lastRoute = route;
            _unloading.Add([]);
        }

        return _unloading.Count - 1;
    }

    #endregion // Methods
}