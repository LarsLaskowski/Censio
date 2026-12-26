using System.Globalization;

using Censio.Server.Data;

namespace Censio.Server;

/// <summary>
/// The names the pages show.
/// </summary>
public static class PageNames
{
    #region Constants

    /// <summary>
    /// The number of characters of a profile identity that tell equal names apart.
    /// </summary>
    private const int IdentityCharacters = 8;

    /// <summary>
    /// The mark of an empty folder.
    /// </summary>
    private const string EmptyMark = "–";

    #endregion // Constants

    #region Methods

    /// <summary>
    /// Gets the name of a good.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <returns>The name</returns>
    public static ShownName Good(int productGuid, PageCatalog? catalog)
    {
        var entry = catalog?.Find(productGuid);

        return Pick(entry,
                    string.Format(CultureInfo.InvariantCulture, UiTexts.For(UiLanguage.English).GoodFallbackFormat, productGuid),
                    string.Format(CultureInfo.InvariantCulture, UiTexts.For(UiLanguage.German).GoodFallbackFormat, productGuid));
    }

    /// <summary>
    /// Gets the text of the number of listed goods.
    /// </summary>
    /// <param name="count">The number of goods</param>
    /// <param name="language">The language</param>
    /// <returns>The text</returns>
    public static string GoodsCount(int count, UiLanguage language)
    {
        var texts = UiTexts.For(language);

        return string.Format(CultureInfo.InvariantCulture,
                             count == 1 ? texts.GoodsCountOneFormat : texts.GoodsCountFormat,
                             PageFormat.Number(count, language));
    }

    /// <summary>
    /// Gets the name of a workforce.
    /// </summary>
    /// <param name="workforceGuid">The workforce GUID</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <returns>The name</returns>
    public static ShownName Workforce(int workforceGuid, PageCatalog? catalog)
    {
        var entry = catalog?.Find(workforceGuid);

        return Pick(entry,
                    string.Format(CultureInfo.InvariantCulture, UiTexts.For(UiLanguage.English).WorkforceFallbackFormat, workforceGuid),
                    string.Format(CultureInfo.InvariantCulture, UiTexts.For(UiLanguage.German).WorkforceFallbackFormat, workforceGuid));
    }

    /// <summary>
    /// Gets the name of a region.
    /// </summary>
    /// <param name="regionGuid">The region GUID</param>
    /// <param name="isSession">Whether the region is a session without a catalog region</param>
    /// <param name="smallestSession">The smallest session GUID of the region</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <returns>The name</returns>
    public static ShownName Region(int regionGuid, bool isSession, int smallestSession, PageCatalog? catalog)
    {
        var fallback = string.Create(CultureInfo.InvariantCulture, $"Region {(isSession ? smallestSession : regionGuid)}");

        return Pick(isSession ? null : catalog?.Find(smallestSession), fallback, fallback);
    }

    /// <summary>
    /// Gets the shown form of an island name.
    /// </summary>
    /// <param name="name">The stored name</param>
    /// <param name="language">The language</param>
    /// <returns>The shown name</returns>
    public static string Island(string name, UiLanguage language)
    {
        if (string.IsNullOrEmpty(name) == false)
        {
            return name;
        }

        return UiTexts.For(language).UnnamedIsland;
    }

    /// <summary>
    /// Gets the profiles to list, with their shown names.
    /// </summary>
    /// <param name="profiles">The profiles</param>
    /// <param name="language">The language</param>
    /// <param name="limit">The maximum number of entries</param>
    /// <returns>The identities with their shown names</returns>
    public static IReadOnlyList<KeyValuePair<Guid, string>> Profiles(IReadOnlyList<StoredProfile> profiles, UiLanguage language, int limit)
    {
        var unnamed = UiTexts.For(language).UnnamedProfile;
        var named = profiles.Select(profile => (profile.Id, Name: string.IsNullOrEmpty(profile.Name) ? unnamed : profile.Name)).ToList();
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var name in named.Select(profile => profile.Name))
        {
            counts[name] = counts.GetValueOrDefault(name) + 1;
        }

        return [
                   .. named.OrderBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase)
                           .ThenBy(profile => profile.Id.ToString(), StringComparer.Ordinal)
                           .Take(limit)
                           .Select(profile => new KeyValuePair<Guid, string>(profile.Id, counts[profile.Name] > 1 ? $"{profile.Name} ({profile.Id.ToString()[..IdentityCharacters]})" : profile.Name))
               ];
    }

    /// <summary>
    /// Orders the regions for a language.
    /// </summary>
    /// <param name="regions">The regions</param>
    /// <param name="language">The language</param>
    /// <returns>The ordered regions</returns>
    public static IReadOnlyList<RegionView> OrderRegions(IReadOnlyList<RegionView> regions, UiLanguage language)
    {
        return OrderRegions(regions, region => region, language);
    }

    /// <summary>
    /// Orders items by the name of their region in a language, then by the region GUID.
    /// </summary>
    /// <typeparam name="T">The type of the items</typeparam>
    /// <param name="items">The items</param>
    /// <param name="region">The region of an item</param>
    /// <param name="language">The language</param>
    /// <returns>The ordered items</returns>
    public static IReadOnlyList<T> OrderRegions<T>(IEnumerable<T> items, Func<T, INamedRegion> region, UiLanguage language)
    {
        return [.. items.OrderBy(item => region(item).Name.For(language), StringComparer.OrdinalIgnoreCase).ThenBy(item => region(item).RegionGuid)];
    }

    /// <summary>
    /// Gets the icon reference of a good that a page shows.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <param name="missingIcons">The references of the icons not stored yet, or <see langword="null"/></param>
    /// <returns>The icon reference, or <see langword="null"/> when there is none or it is not stored</returns>
    public static string? GoodIcon(int productGuid, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        var icon = catalog?.Find(productGuid)?.IconReference;

        return icon is not null && missingIcons?.Contains(icon) != true ? icon : null;
    }

    /// <summary>
    /// Orders items by the shown name of their island in a language, then by the island key.
    /// </summary>
    /// <typeparam name="T">The type of the items</typeparam>
    /// <param name="items">The items</param>
    /// <param name="key">The island key of an item</param>
    /// <param name="name">The island name of an item</param>
    /// <param name="language">The language</param>
    /// <returns>The ordered items</returns>
    public static IReadOnlyList<T> OrderIslands<T>(IEnumerable<T> items, Func<T, IslandKey> key, Func<T, string> name, UiLanguage language)
    {
        return [
                   .. items.OrderBy(item => Island(name(item), language), StringComparer.OrdinalIgnoreCase)
                           .ThenBy(item => key(item).SessionGuid)
                           .ThenBy(item => key(item).IslandId)
                           .ThenBy(item => key(item).AreaIndex)
               ];
    }

    /// <summary>
    /// Gets the text of a region in a list of regions.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="regions">All regions</param>
    /// <param name="language">The language</param>
    /// <returns>The text</returns>
    public static string RegionText(INamedRegion region, IReadOnlyList<INamedRegion> regions, UiLanguage language)
    {
        var name = region.Name.For(language);
        var equal = regions.Count(other => string.Equals(other.Name.For(language), name, StringComparison.OrdinalIgnoreCase));

        return equal > 1
                   ? string.Create(CultureInfo.InvariantCulture, $"{name} ({region.RegionGuid})")
                   : name;
    }

    /// <summary>
    /// Gives the shown name of a trade route.
    /// </summary>
    /// <param name="name">The name of the route</param>
    /// <param name="language">The language</param>
    /// <returns>The shown name</returns>
    public static string TradeRoute(string name, UiLanguage language)
    {
        return string.IsNullOrEmpty(name) ? UiTexts.For(language).UnnamedRoute : name;
    }

    /// <summary>
    /// Gives the shown name of a trade route's folder.
    /// </summary>
    /// <param name="folder">The folder of the route</param>
    /// <returns>The shown name</returns>
    public static string Folder(string folder)
    {
        return string.IsNullOrEmpty(folder) ? EmptyMark : folder;
    }

    /// <summary>
    /// Gives the shown name of a stop of a trade route.
    /// </summary>
    /// <param name="stop">The stop</param>
    /// <param name="language">The language</param>
    /// <returns>The shown name</returns>
    public static string Station(TradeRouteStop stop, UiLanguage language)
    {
        ArgumentNullException.ThrowIfNull(stop);

        return stop.Name is null
                   ? string.Format(CultureInfo.InvariantCulture, UiTexts.For(language).StationFallbackFormat, stop.Island.SessionGuid, stop.Island.IslandId, stop.Island.AreaIndex)
                   : Island(stop.Name, language);
    }

    /// <summary>
    /// Orders the trade routes for a page: the major problems, minor problems and lost ships descending, then the shown
    /// name ignoring case, the folder and the ID.
    /// </summary>
    /// <param name="routes">The routes</param>
    /// <param name="language">The language</param>
    /// <returns>The ordered routes</returns>
    public static IReadOnlyList<TradeRouteView> OrderTradeRoutes(IReadOnlyList<TradeRouteView> routes, UiLanguage language)
    {
        return OrderByRoute(routes, route => route, language);
    }

    /// <summary>
    /// Orders the routes that deliver a good or take it away as the trade routes page orders its routes.
    /// </summary>
    /// <param name="deliveries">The deliveries</param>
    /// <param name="language">The language</param>
    /// <returns>The ordered deliveries</returns>
    public static IReadOnlyList<RouteDelivery> OrderDeliveries(IReadOnlyList<RouteDelivery> deliveries, UiLanguage language)
    {
        return OrderByRoute(deliveries, delivery => delivery.Route, language);
    }

    /// <summary>
    /// Gives the summary of the trade routes: the sentence and the two figures with their labels.
    /// </summary>
    /// <param name="routes">The routes</param>
    /// <param name="language">The language</param>
    /// <returns>The summary</returns>
    public static TradeRoutesSummaryView TradeRoutesSummary(IReadOnlyList<TradeRouteView> routes, UiLanguage language)
    {
        var texts = UiTexts.For(language);
        var routeCount = PageFormat.Number(routes.Count, language);

        return CreateSummary(routes,
                             routeCount,
                             routes.Count,
                             problemCount => string.Format(CultureInfo.InvariantCulture,
                                                           routes.Count == 1 ? texts.TradeRoutesSummaryOneFormat : texts.TradeRoutesSummaryFormat,
                                                           routeCount,
                                                           problemCount),
                             language);
    }

    /// <summary>
    /// Gives the summary of the trade routes while a filter is set.
    /// </summary>
    /// <param name="listed">The routes listed</param>
    /// <param name="total">The number of all routes</param>
    /// <param name="language">The language</param>
    /// <returns>The summary</returns>
    public static TradeRoutesSummaryView FilteredTradeRoutesSummary(IReadOnlyList<TradeRouteView> listed, int total, UiLanguage language)
    {
        ArgumentNullException.ThrowIfNull(listed);

        var texts = UiTexts.For(language);
        var listedCount = PageFormat.Number(listed.Count, language);
        var totalCount = PageFormat.Number(total, language);

        return CreateSummary(listed,
                             string.Format(CultureInfo.InvariantCulture, texts.FilteredFigureFormat, listedCount, totalCount),
                             total,
                             problemCount => string.Format(CultureInfo.InvariantCulture,
                                                           total == 1 ? texts.FilteredSummaryOneFormat : texts.FilteredSummaryFormat,
                                                           listedCount,
                                                           totalCount,
                                                           problemCount),
                             language);
    }

    /// <summary>
    /// Gets the text of the number of listed routes while a filter is set.
    /// </summary>
    /// <param name="listed">The number of listed routes</param>
    /// <param name="total">The number of all routes</param>
    /// <param name="language">The language</param>
    /// <returns>The text</returns>
    public static string FilteredTradeRoutesCount(int listed, int total, UiLanguage language)
    {
        var texts = UiTexts.For(language);

        return string.Format(CultureInfo.InvariantCulture,
                             total == 1 ? texts.FilteredRoutesOneFormat : texts.FilteredRoutesFormat,
                             PageFormat.Number(listed, language),
                             PageFormat.Number(total, language));
    }

    /// <summary>
    /// Gets the text of the number of listed goods while a filter is set, or the text of no match when none is listed.
    /// </summary>
    /// <param name="listed">The number of listed goods</param>
    /// <param name="total">The number of all goods</param>
    /// <param name="language">The language</param>
    /// <returns>The text</returns>
    public static string FilteredGoods(int listed, int total, UiLanguage language)
    {
        var texts = UiTexts.For(language);

        if (listed == 0)
        {
            return texts.NoFilteredGood;
        }

        return string.Format(CultureInfo.InvariantCulture,
                             total == 1 ? texts.FilteredGoodsOneFormat : texts.FilteredGoodsFormat,
                             PageFormat.Number(listed, language),
                             PageFormat.Number(total, language));
    }

    /// <summary>
    /// Gets the text of the number of listed rows while a filter is set, or the text of no match when none is listed.
    /// </summary>
    /// <param name="listed">The number of listed rows</param>
    /// <param name="total">The number of all rows</param>
    /// <param name="language">The language</param>
    /// <returns>The text</returns>
    public static string FilteredRows(int listed, int total, UiLanguage language)
    {
        var texts = UiTexts.For(language);

        if (listed == 0)
        {
            return texts.NoFilteredRow;
        }

        return string.Format(CultureInfo.InvariantCulture,
                             total == 1 ? texts.FilteredRowsOneFormat : texts.FilteredRowsFormat,
                             PageFormat.Number(listed, language),
                             PageFormat.Number(total, language));
    }

    /// <summary>
    /// Creates a summary of trade routes.
    /// </summary>
    /// <param name="routes">The routes whose problems are counted</param>
    /// <param name="routeCount">The text of the route figure</param>
    /// <param name="labelledCount">The number that decides the number of the route label</param>
    /// <param name="sentence">Gives the sentence for the text of the problem figure</param>
    /// <param name="language">The language</param>
    /// <returns>The summary</returns>
    private static TradeRoutesSummaryView CreateSummary(IReadOnlyList<TradeRouteView> routes,
                                                        string routeCount,
                                                        int labelledCount,
                                                        Func<string, string> sentence,
                                                        UiLanguage language)
    {
        var texts = UiTexts.For(language);
        var problemTotal = routes.Count(route => route.HasProblem);
        var problemCount = PageFormat.Number(problemTotal, language);

        return new TradeRoutesSummaryView
               {
                   Sentence = sentence(problemCount),
                   RouteCount = routeCount,
                   RouteLabel = labelledCount == 1 ? texts.TradeRoutesFigureOneLabel : texts.TradeRoutesFigureLabel,
                   ProblemCount = problemCount,
                   ProblemLabel = texts.TradeRoutesProblemsFigureLabel,
                   HasProblems = problemTotal > 0
               };
    }

    /// <summary>
    /// Takes the names of a catalog entry, the other language's for a language the entry lacks, or the fallbacks.
    /// </summary>
    /// <param name="entry">The entry, or <see langword="null"/></param>
    /// <param name="englishFallback">The English name when the entry names nothing</param>
    /// <param name="germanFallback">The German name when the entry names nothing</param>
    /// <returns>The name</returns>
    private static ShownName Pick(PageCatalogEntry? entry, string englishFallback, string germanFallback)
    {
        var english = string.IsNullOrEmpty(entry?.English) ? null : entry.English;
        var german = string.IsNullOrEmpty(entry?.German) ? null : entry.German;

        if (english is null && german is null)
        {
            return new ShownName
                   {
                       English = englishFallback,
                       German = germanFallback
                   };
        }

        return new ShownName
               {
                   English = english ?? german!,
                   German = german ?? english!
               };
    }

    /// <summary>
    /// Orders items by their trade route, in the order of the trade routes page.
    /// </summary>
    /// <typeparam name="T">The type of the items</typeparam>
    /// <param name="items">The items</param>
    /// <param name="route">The route of an item</param>
    /// <param name="language">The language</param>
    /// <returns>The ordered items</returns>
    private static IReadOnlyList<T> OrderByRoute<T>(IEnumerable<T> items, Func<T, TradeRouteView> route, UiLanguage language)
    {
        return [
                   .. items.OrderByDescending(item => route(item).MajorProblems)
                           .ThenByDescending(item => route(item).MinorProblems)
                           .ThenByDescending(item => route(item).LostShips)
                           .ThenBy(item => TradeRoute(route(item).Name, language), StringComparer.OrdinalIgnoreCase)
                           .ThenBy(item => route(item).Folder, StringComparer.Ordinal)
                           .ThenBy(item => route(item).Id)
               ];
    }

    #endregion // Methods
}