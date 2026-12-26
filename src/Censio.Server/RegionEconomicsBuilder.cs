using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Builds the economics of a region from the islands of the latest tick.
/// </summary>
public static class RegionEconomicsBuilder
{
    #region Constants

    /// <summary>
    /// The maximum number of rows shown.
    /// </summary>
    public const int MaxRows = 500;

    #endregion // Constants

    #region Methods

    /// <summary>
    /// Builds the economics of a region.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <returns>The economics</returns>
    public static RegionEconomicsView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        return Build(region, tickIslands, catalog, missingIcons, RegionFilter.None);
    }

    /// <summary>
    /// Builds the economics of a region with the rows that pass a filter.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <param name="filter">The filter of the rows</param>
    /// <returns>The economics</returns>
    public static RegionEconomicsView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, RegionFilter filter)
    {
        var candidates = new List<RegionEntry>();
        var islands = new List<EconomicsIsland>();
        var regionSums = new EconomicsAccumulator();
        var current = new EconomicsAccumulator();
        var currentIsland = default(IslandView);

        foreach (var candidate in RegionEntries.FirstEntries(region, tickIslands))
        {
            if (currentIsland is null || currentIsland.Key != candidate.Island.Key)
            {
                AddIsland(islands, currentIsland, current);
                currentIsland = candidate.Island;
                current = new EconomicsAccumulator();
            }

            current.Add(candidate.Entry);
            regionSums.Add(candidate.Entry);
            candidates.Add(candidate);
        }

        AddIsland(islands, currentIsland, current);

        // FindAll instead of Where and ToList, because those leave buffers of the full row count in the shared array pool
        var matches = candidates.FindAll(candidate => filter.ListsGood(candidate.Entry.ProductGuid) && filter.ListsIsland(candidate.Island.Key));
        var rows = matches.OrderBy(candidate => candidate.Entry.Profit)
                          .ThenBy(candidate => candidate.Island.Key.SessionGuid)
                          .ThenBy(candidate => candidate.Island.Key.IslandId)
                          .ThenBy(candidate => candidate.Island.Key.AreaIndex)
                          .ThenBy(candidate => candidate.Entry.ProductGuid)
                          .Take(MaxRows)
                          .Select(candidate => CreateRow(candidate, catalog, missingIcons))
                          .ToList();

        return new RegionEconomicsView
               {
                   Region = region,
                   HasValues = RegionEntries.HasValues(region, tickIslands),
                   Rows = rows,
                   RowCount = matches.Count,
                   Islands = [.. islands.Where(island => filter.ListsIsland(island.Key))],
                   Total = regionSums.ToSums(),
                   Filter = new RegionFilterView
                            {
                                IsSet = filter.IsSet,
                                TotalCount = candidates.Count,
                                Options = RegionFilterOptionsBuilder.ForRows(candidates.CountBy(candidate => candidate.Entry.ProductGuid),
                                                                             candidates.CountBy(candidate => candidate.Island),
                                                                             catalog,
                                                                             missingIcons)
                            }
               };
    }

    /// <summary>
    /// Adds the island that was just walked, if any, to the islands.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <param name="island">The island walked, or <see langword="null"/> when none was</param>
    /// <param name="sums">The sums of the island</param>
    private static void AddIsland(List<EconomicsIsland> islands, IslandView? island, EconomicsAccumulator sums)
    {
        if (island is not null)
        {
            islands.Add(new EconomicsIsland
                        {
                            Key = island.Key,
                            Name = island.Name,
                            Sums = sums.ToSums()
                        });
        }
    }

    /// <summary>
    /// Creates the row of a candidate with its names and icon.
    /// </summary>
    /// <param name="candidate">The candidate</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/></param>
    /// <returns>The row</returns>
    private static EconomicsRow CreateRow(RegionEntry candidate, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        var entry = candidate.Entry;

        return new EconomicsRow
               {
                   Island = candidate.Island.Key,
                   IslandName = candidate.Island.Name,
                   ProductGuid = entry.ProductGuid,
                   Name = PageNames.Good(entry.ProductGuid, catalog),
                   IconReference = PageNames.GoodIcon(entry.ProductGuid, catalog, missingIcons),
                   Maintenance = entry.Maintenance,
                   Income = entry.Income,
                   Profit = entry.Profit,
                   Buildings = entry.BuildingCount
               };
    }

    #endregion // Methods
}