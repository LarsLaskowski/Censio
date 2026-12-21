using Censio.Contracts;
using Censio.Server.Data;

namespace Censio.Server;

/// <summary>
/// Builds the view of a profile from its state.
/// </summary>
public static class ProfileViewBuilder
{
    #region Methods

    /// <summary>
    /// Builds the view of a profile.
    /// </summary>
    /// <param name="state">The profile state</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <param name="island">The shown island, or <see langword="null"/> for none</param>
    /// <returns>The view</returns>
    public static ProfileView Build(StoredProfileState state, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, IslandKey? island)
    {
        return Build(state, catalog, missingIcons, island, false, null);
    }

    /// <summary>
    /// Builds the view of a profile.
    /// </summary>
    /// <param name="state">The profile state</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <param name="island">The shown island, or <see langword="null"/> for none</param>
    /// <param name="tradeRoutes">Whether the view carries the trade routes</param>
    /// <returns>The view</returns>
    public static ProfileView Build(StoredProfileState state, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, IslandKey? island, bool tradeRoutes)
    {
        return Build(state, catalog, missingIcons, island, tradeRoutes, null);
    }

    /// <summary>
    /// Builds the view of a profile.
    /// </summary>
    /// <param name="state">The profile state</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <param name="island">The shown island, or <see langword="null"/> for none</param>
    /// <param name="tradeRoutes">Whether the view carries the trade routes</param>
    /// <param name="balanceSession">A session GUID of the region whose balance the view carries, or <see langword="null"/> for none</param>
    /// <returns>The view</returns>
    public static ProfileView Build(StoredProfileState state, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, IslandKey? island, bool tradeRoutes, int? balanceSession)
    {
        return Build(state, catalog, missingIcons, island, tradeRoutes, balanceSession is { } session ? new RegionPageRequest(session, RegionPage.Balance) : null, null);
    }

    /// <summary>
    /// Builds the view of a profile.
    /// </summary>
    /// <param name="state">The profile state</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <param name="island">The shown island, or <see langword="null"/> for none</param>
    /// <param name="tradeRoutes">Whether the view carries the trade routes</param>
    /// <param name="region">The region page the view carries, or <see langword="null"/> for none</param>
    /// <param name="goods">The goods search the view carries, or <see langword="null"/> for none</param>
    /// <returns>The view</returns>
    public static ProfileView Build(StoredProfileState state, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, IslandKey? island, bool tradeRoutes, RegionPageRequest? region, GoodsRequest? goods)
    {
        var tick = state.LatestTick;
        var tickIslands = new Dictionary<IslandKey, ContractTickIsland>();
        var names = new Dictionary<IslandKey, string>();

        foreach (var stored in state.Islands)
        {
            names[new IslandKey(stored.SessionGuid, stored.IslandId, stored.AreaIndex)] = stored.Name;
        }

        foreach (var tickIsland in tick?.Islands ?? [])
        {
            var key = new IslandKey(tickIsland.SessionGuid, tickIsland.IslandId, tickIsland.AreaIndex);

            tickIslands[key] = tickIsland;
            names.TryAdd(key, tickIsland.Name);
        }

        var regions = CreateRegions(names, tickIslands, catalog);
        var requested = FindRegion(regions, region);
        var entries = island is { } shown && tickIslands.TryGetValue(shown, out var shownIsland)
                          ? ShownEntries.Of(shownIsland)
                          : [];

        return new ProfileView
               {
                   ProfileId = state.Profile.Id,
                   ProfileName = state.Profile.Name,
                   AsOf = tick?.ReceiveTime,
                   Regions = regions,
                   Island = island,
                   Rows = [.. entries.Take(ProfileView.MaxRows).Select(entry => CreateRow(entry, catalog, missingIcons))],
                   RowCount = entries.Count,
                   TradeRoutes = tradeRoutes ? CreateTradeRoutes(state.LatestTradeRoutes, names) : null,
                   Balance = BuildRegionPage(RegionPage.Balance, region, requested, shown => RegionBalanceBuilder.Build(shown, tickIslands, catalog, missingIcons)),
                   Efficiency = BuildRegionPage(RegionPage.Efficiency, region, requested, shown => RegionEfficiencyBuilder.Build(shown, tickIslands, catalog, missingIcons)),
                   Economics = BuildRegionPage(RegionPage.Economics, region, requested, shown => RegionEconomicsBuilder.Build(shown, tickIslands, catalog, missingIcons)),
                   Workforce = BuildRegionPage(RegionPage.Workforce, region, requested, shown => RegionWorkforceBuilder.Build(shown, tickIslands, catalog, missingIcons, region?.Selected)),
                   Goods = goods is null ? null : GoodsViewBuilder.Build(regions, tickIslands, catalog, missingIcons, goods)
               };
    }

    /// <summary>
    /// Groups the islands into regions, ordered by their smallest session GUID.
    /// </summary>
    /// <param name="names">The names of the islands</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <returns>The regions</returns>
    private static List<RegionView> CreateRegions(Dictionary<IslandKey, string> names, Dictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog)
    {
        var groups = new Dictionary<(bool IsSession, int Guid), List<IslandView>>();

        foreach (var (key, name) in names)
        {
            var group = (IsSession: true, Guid: key.SessionGuid);

            if (catalog?.Find(key.SessionGuid) is { Kind: CatalogEntryKind.Region, RegionGuid: { } regionGuid })
            {
                group = (false, regionGuid);
            }

            if (groups.TryGetValue(group, out var islands) == false)
            {
                islands = [];
                groups[group] = islands;
            }

            islands.Add(new IslandView
                        {
                            Key = key,
                            Name = name,
                            Figures = tickIslands.TryGetValue(key, out var found) ? Figure(found) : null
                        });
        }

        return [.. groups.Select(pair => CreateRegion(pair.Key.IsSession, pair.Key.Guid, pair.Value, catalog)).OrderBy(view => view.SessionGuids[0])];
    }

    /// <summary>
    /// Finds the region a request names.
    /// </summary>
    /// <param name="regions">The regions</param>
    /// <param name="request">The request, or <see langword="null"/> for none</param>
    /// <returns>The region holding the session of the request, or <see langword="null"/></returns>
    private static RegionView? FindRegion(List<RegionView> regions, RegionPageRequest? request)
    {
        return request is null
                   ? null
                   : regions.FirstOrDefault(candidate => candidate.SessionGuids.Contains(request.SessionGuid));
    }

    /// <summary>
    /// Builds the view of a region page when the request names that page and a region was found.
    /// </summary>
    /// <typeparam name="T">The type of the view</typeparam>
    /// <param name="page">The region page the view belongs to</param>
    /// <param name="request">The request, or <see langword="null"/> for none</param>
    /// <param name="requested">The region the request names, or <see langword="null"/> when none holds its session</param>
    /// <param name="build">Builds the view of the region</param>
    /// <returns>The view, or <see langword="null"/> when the request names another page or no region</returns>
    private static T? BuildRegionPage<T>(RegionPage page, RegionPageRequest? request, RegionView? requested, Func<RegionView, T> build)
        where T : class
    {
        return requested is not null && request?.Page == page
                   ? build(requested)
                   : null;
    }

    /// <summary>
    /// Creates the view of the trade routes, each stop named by the island name map.
    /// </summary>
    /// <param name="routes">The trade routes, or <see langword="null"/> when none are stored</param>
    /// <param name="names">The names of the islands</param>
    /// <returns>The view, or <see langword="null"/> when no trade routes are stored</returns>
    private static TradeRoutesView? CreateTradeRoutes(ContractTradeRoutes? routes, Dictionary<IslandKey, string> names)
    {
        if (routes is null)
        {
            return null;
        }

        return new TradeRoutesView
               {
                   AsOf = routes.ReceiveTime,
                   Routes = [
                                .. routes.Routes.Select(route => new TradeRouteView
                                                                 {
                                                                     Id = route.Id,
                                                                     Name = route.Name,
                                                                     Folder = route.Folder,
                                                                     MajorProblems = route.MajorProblems,
                                                                     MinorProblems = route.MinorProblems,
                                                                     Ships = route.Ships,
                                                                     LostShips = route.LostShips,
                                                                     Stations = [.. route.Stations.Select(station => CreateStop(station, names))]
                                                                 })
                            ]
               };
    }

    /// <summary>
    /// Creates a stop of a trade route.
    /// </summary>
    /// <param name="station">The station</param>
    /// <param name="names">The names of the islands</param>
    /// <returns>The stop</returns>
    private static TradeRouteStop CreateStop(ContractTradeRouteStation station, Dictionary<IslandKey, string> names)
    {
        var key = new IslandKey(station.SessionGuid, station.IslandId, station.AreaIndex);

        return new TradeRouteStop
               {
                   Island = key,
                   Name = names.GetValueOrDefault(key)
               };
    }

    /// <summary>
    /// Creates the view of a region.
    /// </summary>
    /// <param name="isSession">Whether the region is a session without a catalog region</param>
    /// <param name="regionGuid">The region GUID, or the session GUID of a session without a catalog region</param>
    /// <param name="islands">The islands of the region</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <returns>The region</returns>
    private static RegionView CreateRegion(bool isSession, int regionGuid, List<IslandView> islands, PageCatalog? catalog)
    {
        var sessions = islands.Select(island => island.Key.SessionGuid).Distinct().Order().ToList();
        var withFigures = islands.Select(island => island.Figures).OfType<KeyFigures>().ToList();

        return new RegionView
               {
                   RegionGuid = regionGuid,
                   IsSession = isSession,
                   SessionGuids = sessions,
                   Name = PageNames.Region(regionGuid, isSession, sessions[0], catalog),
                   Islands = [.. islands.OrderBy(island => island.Key.SessionGuid).ThenBy(island => island.Key.IslandId).ThenBy(island => island.Key.AreaIndex)],
                   Figures = withFigures.Count == 0
                                 ? null
                                 : new KeyFigures
                                   {
                                       Buildings = withFigures.Sum(figures => figures.Buildings),
                                       ProducedGoods = withFigures.Sum(figures => figures.ProducedGoods),
                                       GoodsInDeficit = withFigures.Sum(figures => figures.GoodsInDeficit)
                                   }
               };
    }

    /// <summary>
    /// Derives the key figures of an island of the latest tick.
    /// </summary>
    /// <param name="island">The island</param>
    /// <returns>The figures, or <see langword="null"/> when the island has no entries</returns>
    private static KeyFigures? Figure(ContractTickIsland island)
    {
        var entries = ShownEntries.Of(island);

        if (entries.Count == 0)
        {
            return null;
        }

        return new KeyFigures
               {
                   Buildings = entries.Sum(entry => (long)entry.BuildingCount),
                   ProducedGoods = entries.Count(entry => entry.BuildingCount > 0),
                   GoodsInDeficit = entries.Count(entry => entry.Delta is { } delta && PageFormat.Round(delta) < 0)
               };
    }

    /// <summary>
    /// Creates the row of an entry.
    /// </summary>
    /// <param name="entry">The entry</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <param name="missingIcons">The references of the icons not stored yet, or <see langword="null"/></param>
    /// <returns>The row</returns>
    private static GoodRow CreateRow(ContractTickEntry entry, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        return new GoodRow
               {
                   ProductGuid = entry.ProductGuid,
                   Name = PageNames.Good(entry.ProductGuid, catalog),
                   IconReference = PageNames.GoodIcon(entry.ProductGuid, catalog, missingIcons),
                   Production = entry.Generation,
                   Consumption = entry.Consumption,
                   Delta = entry.Delta,
                   Productivity = entry.AverageProductivity,
                   Buildings = entry.BuildingCount
               };
    }

    #endregion // Methods
}