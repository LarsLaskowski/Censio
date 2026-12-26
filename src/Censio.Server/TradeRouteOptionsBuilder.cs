namespace Censio.Server;

/// <summary>
/// Builds the options of the filter fields from the trade routes view.
/// </summary>
public static class TradeRouteOptionsBuilder
{
    #region Methods

    /// <summary>
    /// Builds the options.
    /// </summary>
    /// <param name="routes">The trade routes</param>
    /// <param name="language">The language that orders the options</param>
    /// <returns>The options</returns>
    public static TradeRouteFilterOptions Build(TradeRoutesView routes, UiLanguage language)
    {
        ArgumentNullException.ThrowIfNull(routes);

        return new TradeRouteFilterOptions
               {
                   Folders = BuildFolders(routes.Routes),
                   Stations = BuildStations(routes.Routes, language),
                   Goods = BuildGoods(routes, language)
               };
    }

    /// <summary>
    /// Builds the options of the folders, ordered ordinally with the empty folder first.
    /// </summary>
    /// <param name="routes">The routes</param>
    /// <returns>The options</returns>
    private static List<RouteFilterOption<string>> BuildFolders(IReadOnlyList<TradeRouteView> routes)
    {
        return [
                   .. routes.CountBy(route => route.Folder, StringComparer.Ordinal)
                            .OrderByDescending(folder => folder.Key.Length == 0)
                            .ThenBy(folder => folder.Key, StringComparer.Ordinal)
                            .Select(folder => new RouteFilterOption<string>
                                              {
                                                  Key = folder.Key,
                                                  Name = new ShownName
                                                         {
                                                             English = PageNames.Folder(folder.Key),
                                                             German = PageNames.Folder(folder.Key)
                                                         },
                                                  RouteCount = folder.Value
                                              })
               ];
    }

    /// <summary>
    /// Builds the options of the islands the routes stop at.
    /// </summary>
    /// <param name="routes">The routes</param>
    /// <param name="language">The language that orders the options</param>
    /// <returns>The options</returns>
    private static List<RouteFilterOption<IslandKey>> BuildStations(IReadOnlyList<TradeRouteView> routes, UiLanguage language)
    {
        var islands = routes.SelectMany(route => route.Stations.DistinctBy(stop => stop.Island))
                            .GroupBy(stop => stop.Island)
                            .Select(stops => new RouteFilterOption<IslandKey>
                                             {
                                                 Key = stops.Key,
                                                 Name = new ShownName
                                                        {
                                                            English = PageNames.Station(stops.First(), UiLanguage.English),
                                                            German = PageNames.Station(stops.First(), UiLanguage.German)
                                                        },
                                                 RouteCount = stops.Count()
                                             });

        return RouteFilterOptionLists.ArrangeIslands([.. islands], language);
    }

    /// <summary>
    /// Builds the options of the goods the routes carry.
    /// </summary>
    /// <param name="routes">The trade routes</param>
    /// <param name="language">The language that orders the options</param>
    /// <returns>The options</returns>
    private static List<RouteFilterOption<int>> BuildGoods(TradeRoutesView routes, UiLanguage language)
    {
        var counts = routes.Routes.SelectMany(route => route.Goods)
                                  .CountBy(product => product)
                                  .ToDictionary();
        var goods = routes.Goods.Select(good => new RouteFilterOption<int>
                                                {
                                                    Key = good.ProductGuid,
                                                    Name = good.Name,
                                                    IconReference = good.IconReference,
                                                    RouteCount = counts.GetValueOrDefault(good.ProductGuid)
                                                });

        return RouteFilterOptionLists.ArrangeGoods([.. goods], language);
    }

    #endregion // Methods
}