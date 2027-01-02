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
        var request = new ProfileViewRequest
                      {
                          Island = island,
                          HasTradeRoutes = tradeRoutes,
                          Region = region,
                          Goods = goods
                      };

        return Build(state, catalog, missingIcons, request, DeficitCoverage.None);
    }

    /// <summary>
    /// Builds the view of a profile.
    /// </summary>
    /// <param name="state">The profile state</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <param name="request">What the view carries</param>
    /// <param name="coverage">The deficits the trade routes cover</param>
    /// <returns>The view</returns>
    public static ProfileView Build(StoredProfileState state, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, ProfileViewRequest request, DeficitCoverage coverage)
    {
        var island = request.Island;
        var region = request.Region;
        var goods = request.Goods;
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

        var regions = CreateRegions(names, tickIslands, catalog, CountRoutes(state.LatestTradeRoutes), coverage);
        var requested = FindRegion(regions, region);
        var filter = region?.Filter ?? RegionFilter.None;
        var entries = island is { } shown && tickIslands.TryGetValue(shown, out var shownIsland)
                          ? ShownEntries.Of(shownIsland)
                          : [];

        var rows = entries.Take(ProfileView.MaxRows).Select(entry => CreateRow(entry, catalog, missingIcons, island is { } key && coverage.IsCoveredDeficit(key, entry.ProductGuid, entry.Delta))).ToList();

        return new ProfileView
               {
                   ProfileId = state.Profile.Id,
                   ProfileName = state.Profile.Name,
                   AsOf = tick?.ReceiveTime,
                   Regions = regions,
                   Island = island,
                   Rows = rows,
                   RowCount = entries.Count,
                   TradeRoutes = request.HasTradeRoutes ? CreateTradeRoutes(state.LatestTradeRoutes, names, island, rows, catalog, missingIcons) : null,
                   Balance = BuildRegionPage(RegionPage.Balance, region, requested, shown => RegionBalanceBuilder.Build(shown, tickIslands, catalog, missingIcons, filter)),
                   Efficiency = BuildRegionPage(RegionPage.Efficiency, region, requested, shown => RegionEfficiencyBuilder.Build(shown, tickIslands, catalog, missingIcons, filter)),
                   Economics = BuildRegionPage(RegionPage.Economics, region, requested, shown => RegionEconomicsBuilder.Build(shown, tickIslands, catalog, missingIcons, filter)),
                   Workforce = BuildRegionPage(RegionPage.Workforce, region, requested, shown => RegionWorkforceBuilder.Build(shown, tickIslands, catalog, missingIcons, region?.Selected)),
                   Goods = goods is null ? null : GoodsViewBuilder.Build(regions, tickIslands, catalog, missingIcons, goods, coverage)
               };
    }

    /// <summary>
    /// Groups the islands into regions, ordered by their smallest session GUID.
    /// </summary>
    /// <param name="names">The names of the islands</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="routeCounts">The number of routes that stop at each island, or <see langword="null"/> without trade routes</param>
    /// <param name="coverage">The deficits the trade routes cover</param>
    /// <returns>The regions</returns>
    private static List<RegionView> CreateRegions(Dictionary<IslandKey, string> names, Dictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, Dictionary<IslandKey, int>? routeCounts, DeficitCoverage coverage)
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
                            Figures = tickIslands.TryGetValue(key, out var found) ? Figure(found, coverage) : null,
                            TradeRouteCount = routeCounts?.GetValueOrDefault(key)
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
    /// Counts for each island the distinct routes that stop at it.
    /// </summary>
    /// <param name="routes">The trade routes, or <see langword="null"/> when none are stored</param>
    /// <returns>The counts, or <see langword="null"/> when no trade routes are stored</returns>
    private static Dictionary<IslandKey, int>? CountRoutes(ContractTradeRoutes? routes)
    {
        if (routes is null)
        {
            return null;
        }

        var counts = new Dictionary<IslandKey, int>();
        var stops = new HashSet<IslandKey>();

        foreach (var route in routes.Routes)
        {
            stops.Clear();

            foreach (var key in route.Stations.Select(KeyOf).Where(stops.Add))
            {
                counts[key] = counts.GetValueOrDefault(key) + 1;
            }
        }

        return counts;
    }

    /// <summary>
    /// Gives the key of the island of a station.
    /// </summary>
    /// <param name="station">The station</param>
    /// <returns>The key</returns>
    private static IslandKey KeyOf(ContractTradeRouteStation station)
    {
        return new IslandKey(station.SessionGuid, station.IslandId, station.AreaIndex);
    }

    /// <summary>
    /// Creates the view of the trade routes, each stop named by the island name map and each route with the goods it carries.
    /// With a shown island it holds the routes that stop there, the deliveries of its goods in deficit and the routes that
    /// take its shown goods away, otherwise every route.
    /// </summary>
    /// <param name="routes">The trade routes, or <see langword="null"/> when none are stored</param>
    /// <param name="names">The names of the islands</param>
    /// <param name="island">The shown island, or <see langword="null"/> for none</param>
    /// <param name="rows">The shown goods of the island</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/></param>
    /// <returns>The view, or <see langword="null"/> when no trade routes are stored</returns>
    private static TradeRoutesView? CreateTradeRoutes(ContractTradeRoutes? routes,
                                                      Dictionary<IslandKey, string> names,
                                                      IslandKey? island,
                                                      IReadOnlyList<GoodRow> rows,
                                                      PageCatalog? catalog,
                                                      IReadOnlySet<string>? missingIcons)
    {
        if (routes is null)
        {
            return null;
        }

        var listed = island is { } shown
                         ? [.. routes.Routes.Where(route => route.Stations.Any(station => KeyOf(station) == shown))]
                         : routes.Routes;
        var views = listed.Select(route => CreateRoute(route, names)).ToList();
        var toldIsland = HasGoodsToTell(routes) ? island : null;

        return new TradeRoutesView
               {
                   AsOf = routes.ReceiveTime,
                   Routes = views,
                   Goods = [.. views.SelectMany(view => view.Goods).Distinct().Select(product => GoodsViewBuilder.CreateItem(product, catalog, missingIcons))],
                   HasGoods = routes.Routes.Any(route => CarriedGoods(route).Count > 0),
                   Deliveries = toldIsland is { } delivered
                                    ? CreateDeliveries(listed, views, delivered, [.. rows.Where(row => row.IsInDeficit).Select(row => row.ProductGuid)], station => station.Unloads, station => station.Loads)
                                    : null,
                   OutgoingDeliveries = toldIsland is { } taken
                                            ? CreateDeliveries(listed, views, taken, [.. rows.Select(row => row.ProductGuid)], station => station.Loads, station => station.Unloads)
                                            : null
               };
    }

    /// <summary>
    /// Tells whether the goods of a set say anything about deliveries: a set with routes and no good at all does not.
    /// </summary>
    /// <param name="routes">The trade routes</param>
    /// <returns><see langword="true"/> for a set without a route or with a good</returns>
    private static bool HasGoodsToTell(ContractTradeRoutes routes)
    {
        return routes.Routes.Count == 0
               || routes.Routes.Any(route => route.Stations.Any(station => station.Loads.Count > 0 || station.Unloads.Count > 0));
    }

    /// <summary>
    /// Creates the view of a trade route.
    /// </summary>
    /// <param name="route">The route</param>
    /// <param name="names">The names of the islands</param>
    /// <returns>The view</returns>
    private static TradeRouteView CreateRoute(ContractTradeRoute route, Dictionary<IslandKey, string> names)
    {
        return new TradeRouteView
               {
                   Id = route.Id,
                   Name = route.Name,
                   Folder = route.Folder,
                   MajorProblems = route.MajorProblems,
                   MinorProblems = route.MinorProblems,
                   Ships = route.Ships,
                   LostShips = route.LostShips,
                   Stations = [.. route.Stations.Select(station => CreateStop(station, names))],
                   Goods = CarriedGoods(route)
               };
    }

    /// <summary>
    /// Gets the distinct goods the stations of a route load or unload.
    /// </summary>
    /// <param name="route">The route</param>
    /// <returns>The product GUIDs in station order, without 0</returns>
    private static List<int> CarriedGoods(ContractTradeRoute route)
    {
        return [
                   .. route.Stations.SelectMany(station => station.Loads.Concat(station.Unloads))
                                    .Where(product => product != 0)
                                    .Distinct()
               ];
    }

    /// <summary>
    /// Finds the routes that handle each asked good at the shown island.
    /// </summary>
    /// <param name="routes">The routes that stop at the island</param>
    /// <param name="views">The views of the routes, in the same order, their stops in the order of the stations</param>
    /// <param name="island">The shown island</param>
    /// <param name="products">The product GUIDs asked for</param>
    /// <param name="handledHere">The goods of a station that count at the shown island</param>
    /// <param name="handledThere">The goods of a station that count at the other islands</param>
    /// <returns>The routes by product GUID; a good no route handles here is missing</returns>
    private static Dictionary<int, IReadOnlyList<RouteDelivery>> CreateDeliveries(IReadOnlyList<ContractTradeRoute> routes,
                                                                                  List<TradeRouteView> views,
                                                                                  IslandKey island,
                                                                                  HashSet<int> products,
                                                                                  Func<ContractTradeRouteStation, IEnumerable<int>> handledHere,
                                                                                  Func<ContractTradeRouteStation, IEnumerable<int>> handledThere)
    {
        var deliveries = new Dictionary<int, List<RouteDelivery>>();

        for (var index = 0; index < routes.Count; index++)
        {
            foreach (var (product, islands) in FindIslands(routes[index], views[index], island, products, handledHere, handledThere))
            {
                if (deliveries.TryGetValue(product, out var found) == false)
                {
                    found = [];
                    deliveries.Add(product, found);
                }

                found.Add(new RouteDelivery
                          {
                              Route = views[index],
                              Islands = islands
                          });
            }
        }

        return deliveries.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<RouteDelivery>)pair.Value);
    }

    /// <summary>
    /// Finds the asked goods a route handles at the shown island and the other islands it handles each at.
    /// </summary>
    /// <param name="route">The route</param>
    /// <param name="view">The view of the route</param>
    /// <param name="island">The shown island</param>
    /// <param name="products">The product GUIDs asked for</param>
    /// <param name="handledHere">The goods of a station that count at the shown island</param>
    /// <param name="handledThere">The goods of a station that count at the other islands</param>
    /// <returns>For each product handled here the stops at other islands, each island once in station order</returns>
    private static Dictionary<int, List<TradeRouteStop>> FindIslands(ContractTradeRoute route,
                                                                     TradeRouteView view,
                                                                     IslandKey island,
                                                                     HashSet<int> products,
                                                                     Func<ContractTradeRouteStation, IEnumerable<int>> handledHere,
                                                                     Func<ContractTradeRouteStation, IEnumerable<int>> handledThere)
    {
        var islands = route.Stations.Where(station => KeyOf(station) == island)
                                    .SelectMany(handledHere)
                                    .Where(products.Contains)
                                    .Distinct()
                                    .ToDictionary(product => product, _ => new List<TradeRouteStop>());
        var named = new HashSet<(int Product, IslandKey Island)>();

        for (var index = 0; index < route.Stations.Count; index++)
        {
            var key = KeyOf(route.Stations[index]);

            if (key == island)
            {
                continue;
            }

            foreach (var product in handledThere(route.Stations[index]))
            {
                if (islands.TryGetValue(product, out var stops) && named.Add((product, key)))
                {
                    stops.Add(view.Stations[index]);
                }
            }
        }

        return islands;
    }

    /// <summary>
    /// Creates a stop of a trade route.
    /// </summary>
    /// <param name="station">The station</param>
    /// <param name="names">The names of the islands</param>
    /// <returns>The stop</returns>
    private static TradeRouteStop CreateStop(ContractTradeRouteStation station, Dictionary<IslandKey, string> names)
    {
        var key = KeyOf(station);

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
    /// <param name="coverage">The deficits the trade routes cover, which the goods in deficit leave out</param>
    /// <returns>The figures, or <see langword="null"/> when the island has no entries</returns>
    private static KeyFigures? Figure(ContractTickIsland island, DeficitCoverage coverage)
    {
        var entries = ShownEntries.Of(island);

        if (entries.Count == 0)
        {
            return null;
        }

        var key = new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex);

        return new KeyFigures
               {
                   Buildings = entries.Sum(entry => (long)entry.BuildingCount),
                   ProducedGoods = entries.Count(entry => entry.BuildingCount > 0),
                   GoodsInDeficit = entries.Count(entry => PageFormat.IsDeficit(entry.Delta) && coverage.IsCovered(key, entry.ProductGuid) == false)
               };
    }

    /// <summary>
    /// Creates the row of an entry.
    /// </summary>
    /// <param name="entry">The entry</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <param name="missingIcons">The references of the icons not stored yet, or <see langword="null"/></param>
    /// <param name="isCovered">Whether the row is a deficit that trade routes cover</param>
    /// <returns>The row</returns>
    private static GoodRow CreateRow(ContractTickEntry entry, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, bool isCovered)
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
                   Buildings = entry.BuildingCount,
                   IsCovered = isCovered,
                   IsSufficientAtFullProduction = FullProductionRule.IsSufficient(entry)
               };
    }

    #endregion // Methods
}