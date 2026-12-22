using System.Globalization;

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

        return Arrange([.. islands],
                       language,
                       key => ((long)key.SessionGuid << 16) | ((long)key.IslandId << 8) | key.AreaIndex,
                       key => string.Create(CultureInfo.InvariantCulture, $"{key.SessionGuid}/{key.IslandId}/{key.AreaIndex}"));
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

        return Arrange([.. goods], language, product => product, product => product.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Orders options by their name in a language ignoring letter case, then by the number of their key, and then appends the
    /// key to the names that are equal ignoring letter case, in each language on its own.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="options">The options with their names without addition</param>
    /// <param name="language">The language that orders the options</param>
    /// <param name="number">The number that orders options of equal names</param>
    /// <param name="keyText">The text of a key</param>
    /// <returns>The ordered options</returns>
    private static List<RouteFilterOption<TKey>> Arrange<TKey>(List<RouteFilterOption<TKey>> options,
                                                               UiLanguage language,
                                                               Func<TKey, long> number,
                                                               Func<TKey, string> keyText)
        where TKey : notnull
    {
        var english = EqualNames(options.Select(option => option.Name.English));
        var german = EqualNames(options.Select(option => option.Name.German));

        return [
                   .. options.OrderBy(option => option.Name.For(language), StringComparer.OrdinalIgnoreCase)
                             .ThenBy(option => number(option.Key))
                             .Select(option => WithKey(option, english, german, keyText))
               ];
    }

    /// <summary>
    /// Finds the names that occur more than once, letter case ignored.
    /// </summary>
    /// <param name="names">The names</param>
    /// <returns>The equal names</returns>
    private static HashSet<string> EqualNames(IEnumerable<string> names)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return names.Where(name => seen.Add(name) == false).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Appends the key to each name of an option that is equal to another one.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="option">The option</param>
    /// <param name="english">The equal English names</param>
    /// <param name="german">The equal German names</param>
    /// <param name="keyText">The text of a key</param>
    /// <returns>The option</returns>
    private static RouteFilterOption<TKey> WithKey<TKey>(RouteFilterOption<TKey> option, HashSet<string> english, HashSet<string> german, Func<TKey, string> keyText)
        where TKey : notnull
    {
        var appendsEnglish = english.Contains(option.Name.English);
        var appendsGerman = german.Contains(option.Name.German);

        if (appendsEnglish == false && appendsGerman == false)
        {
            return option;
        }

        var shownEnglish = appendsEnglish ? $"{option.Name.English} ({keyText(option.Key)})" : option.Name.English;
        string shownGerman;

        if (appendsGerman == false)
        {
            shownGerman = option.Name.German;
        }
        else if (appendsEnglish && string.Equals(option.Name.English, option.Name.German, StringComparison.Ordinal))
        {
            // One text for both languages: the retained memory of long equal island names would double otherwise
            shownGerman = shownEnglish;
        }
        else
        {
            shownGerman = $"{option.Name.German} ({keyText(option.Key)})";
        }

        return new RouteFilterOption<TKey>
               {
                   Key = option.Key,
                   Name = new ShownName
                          {
                              English = shownEnglish,
                              German = shownGerman
                          },
                   IconReference = option.IconReference,
                   RouteCount = option.RouteCount
               };
    }

    #endregion // Methods
}