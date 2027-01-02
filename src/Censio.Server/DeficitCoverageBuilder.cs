using Censio.Contracts;
using Censio.Server.Data;

namespace Censio.Server;

/// <summary>
/// Derives which deficits of a profile the trade routes cover.
/// </summary>
public static class DeficitCoverageBuilder
{
    #region Methods

    /// <summary>
    /// Derives the coverage from a stored profile state.
    /// </summary>
    /// <param name="state">The stored state of the profile</param>
    /// <returns>The coverage</returns>
    public static DeficitCoverage Build(StoredProfileState state)
    {
        var routes = state.LatestTradeRoutes?.Routes.Where(IsCounting).ToList() ?? [];

        if (routes.Count == 0)
        {
            return DeficitCoverage.None;
        }

        var tickIslands = new Dictionary<IslandKey, ContractTickIsland>();

        foreach (var island in state.LatestTick?.Islands ?? [])
        {
            tickIslands[new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex)] = island;
        }

        var known = state.Islands.Select(island => new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex))
                                 .Concat(tickIslands.Keys)
                                 .ToHashSet();
        var goodRoutes = DeficitCoverageRoutes.Collect(routes, known);
        var covered = new List<(IslandKey Island, int ProductGuid)>();

        foreach (var (productGuid, amounts) in DeficitCoverageAmounts.Collect(tickIslands))
        {
            if (amounts.IsJudged && goodRoutes.TryGetValue(productGuid, out var carrying))
            {
                covered.AddRange(Judge(amounts, carrying).Select(island => (island, productGuid)));
            }
        }

        return new DeficitCoverage(covered);
    }

    /// <summary>
    /// Tells whether a route supplies anything: it has a ship that is not lost.
    /// </summary>
    /// <param name="route">The route</param>
    /// <returns><see langword="true" /> when the route counts</returns>
    private static bool IsCounting(ContractTradeRoute route)
    {
        return route.Ships > 0 && route.Ships > route.LostShips;
    }

    /// <summary>
    /// Gives the islands whose deficit of one good is covered.
    /// </summary>
    /// <param name="amounts">The needs and surpluses of the good</param>
    /// <param name="routes">The routes that carry the good</param>
    /// <returns>The covered islands</returns>
    private static IEnumerable<IslandKey> Judge(DeficitCoverageAmounts amounts, DeficitCoverageRoutes routes)
    {
        var consumers = new Dictionary<IslandKey, int>();

        foreach (var (island, _) in amounts.Consumers)
        {
            consumers.Add(island, consumers.Count);
        }

        var reach = amounts.Suppliers.Select(supplier => routes.Reach(supplier.Island)
                                                               .Where(consumers.ContainsKey)
                                                               .Select(island => consumers[island])
                                                               .ToList())
                                     .ToList();
        var flow = new DeficitFlow([.. amounts.Suppliers.Select(supplier => supplier.Surplus)], [.. amounts.Consumers.Select(consumer => consumer.Need)], reach);
        var covered = flow.FindCovered();

        return amounts.Consumers.Where((_, index) => covered[index]).Select(consumer => consumer.Island);
    }

    #endregion // Methods
}