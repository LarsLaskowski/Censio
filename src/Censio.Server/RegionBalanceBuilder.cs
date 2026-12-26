using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Builds the balance of a region from the islands of the latest tick.
/// </summary>
public static class RegionBalanceBuilder
{
    #region Constants

    /// <summary>
    /// The maximum number of rows shown.
    /// </summary>
    public const int MaxRows = 500;

    /// <summary>
    /// The maximum number of islands shown per cell.
    /// </summary>
    public const int MaxIslands = 10;

    #endregion // Constants

    #region Methods

    /// <summary>
    /// Builds the balance of a region.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <returns>The balance</returns>
    public static RegionBalanceView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        return Build(region, tickIslands, catalog, missingIcons, RegionFilter.None);
    }

    /// <summary>
    /// Builds the balance of a region with the rows that pass a filter.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <param name="filter">The filter of the rows</param>
    /// <returns>The balance</returns>
    public static RegionBalanceView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, RegionFilter filter)
    {
        var goods = new Dictionary<int, BalanceAccumulator>();

        foreach (var (island, entry) in RegionEntries.FirstEntries(region, tickIslands))
        {
            if (goods.TryGetValue(entry.ProductGuid, out var accumulator) == false)
            {
                accumulator = new BalanceAccumulator(entry.ProductGuid);
                goods[entry.ProductGuid] = accumulator;
            }

            accumulator.Add(island.Key, island.Name, entry.Generation, entry.Consumption, entry.Delta);
        }

        var listed = goods.Values.Where(IsListed).Select(accumulator => (Accumulator: accumulator, Status: GetStatus(accumulator))).ToList();
        var matches = listed.Where(item => filter.ListsStatus(item.Status) && filter.ListsGood(item.Accumulator.ProductGuid)).ToList();
        var rows = matches.OrderBy(item => item.Status)
                          .ThenBy(item => item.Status == BalanceStatus.Deficit ? RoundedDelta(item.Accumulator) : -RoundedDelta(item.Accumulator))
                          .ThenBy(item => item.Accumulator.ProductGuid)
                          .Take(MaxRows)
                          .Select(item => CreateRow(item.Accumulator, item.Status, catalog, missingIcons))
                          .ToList();

        return new RegionBalanceView
               {
                   Region = region,
                   HasValues = RegionEntries.HasValues(region, tickIslands),
                   Rows = rows,
                   RowCount = matches.Count,
                   Filter = new RegionFilterView
                            {
                                IsSet = filter.IsSet,
                                TotalCount = listed.Count,
                                Options = RegionFilterOptionsBuilder.ForBalance(listed.CountBy(item => item.Status),
                                                                                listed.Select(item => item.Accumulator.ProductGuid),
                                                                                catalog,
                                                                                missingIcons)
                            }
               };
    }

    /// <summary>
    /// Determines whether a good is listed: it has an island in deficit or in surplus, or a region delta that does not round to zero.
    /// </summary>
    /// <param name="accumulator">The good</param>
    /// <returns><see langword="true"/> when the good is listed</returns>
    private static bool IsListed(BalanceAccumulator accumulator)
    {
        return accumulator.Deficits.Count > 0 || accumulator.Surpluses.Count > 0 || RoundedDelta(accumulator) != 0;
    }

    /// <summary>
    /// Gets the region delta of a good rounded once, after summing.
    /// </summary>
    /// <param name="accumulator">The good</param>
    /// <returns>The rounded delta, zero when no island carries one</returns>
    private static double RoundedDelta(BalanceAccumulator accumulator)
    {
        return accumulator.Delta is { } delta
                   ? PageFormat.Round(delta)
                   : 0;
    }

    /// <summary>
    /// Gets the status of a listed good.
    /// </summary>
    /// <param name="accumulator">The good</param>
    /// <returns>The status</returns>
    private static BalanceStatus GetStatus(BalanceAccumulator accumulator)
    {
        if (RoundedDelta(accumulator) < 0)
        {
            return BalanceStatus.Deficit;
        }

        return accumulator.Deficits.Count > 0
                   ? BalanceStatus.Coverable
                   : BalanceStatus.Surplus;
    }

    /// <summary>
    /// Creates the row of a good with its names and its islands limited to <see cref="MaxIslands"/> per cell.
    /// </summary>
    /// <param name="accumulator">The good</param>
    /// <param name="status">The status</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/></param>
    /// <returns>The row</returns>
    private static BalanceRow CreateRow(BalanceAccumulator accumulator, BalanceStatus status, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        return new BalanceRow
               {
                   ProductGuid = accumulator.ProductGuid,
                   Name = PageNames.Good(accumulator.ProductGuid, catalog),
                   IconReference = PageNames.GoodIcon(accumulator.ProductGuid, catalog, missingIcons),
                   Production = accumulator.Production,
                   Consumption = accumulator.Consumption,
                   Delta = accumulator.Delta,
                   Status = status,
                   Deficits = [.. accumulator.Deficits.OrderBy(island => PageFormat.Round(island.Delta)).ThenBy(island => island.Key.SessionGuid).ThenBy(island => island.Key.IslandId).ThenBy(island => island.Key.AreaIndex).Take(MaxIslands)],
                   DeficitCount = accumulator.Deficits.Count,
                   Surpluses = [.. accumulator.Surpluses.OrderByDescending(island => PageFormat.Round(island.Delta)).ThenBy(island => island.Key.SessionGuid).ThenBy(island => island.Key.IslandId).ThenBy(island => island.Key.AreaIndex).Take(MaxIslands)],
                   SurplusCount = accumulator.Surpluses.Count
               };
    }

    #endregion // Methods
}