using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Builds the efficiency of a region from the islands of the latest tick.
/// </summary>
public static class RegionEfficiencyBuilder
{
    #region Constants

    /// <summary>
    /// The maximum number of rows shown.
    /// </summary>
    public const int MaxRows = 500;

    #endregion // Constants

    #region Methods

    /// <summary>
    /// Builds the efficiency of a region.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <returns>The efficiency</returns>
    public static RegionEfficiencyView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        return Build(region, tickIslands, catalog, missingIcons, RegionFilter.None);
    }

    /// <summary>
    /// Builds the efficiency of a region with the rows that pass a filter.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <param name="filter">The filter of the rows</param>
    /// <returns>The efficiency</returns>
    public static RegionEfficiencyView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, RegionFilter filter)
    {
        var candidates = new List<EfficiencyCandidate>();
        var islands = new List<(IslandView Island, EfficiencySum Sum)>();
        var regionSum = new EfficiencySum();
        var current = default(EfficiencySum);
        var currentKey = default(IslandKey?);

        foreach (var (island, entry) in RegionEntries.FirstEntries(region, tickIslands))
        {
            if (currentKey != island.Key)
            {
                current = new EfficiencySum();
                currentKey = island.Key;
                islands.Add((island, current));
            }

            current!.Add(entry);
            regionSum.Add(entry);
            candidates.Add(new EfficiencyCandidate(island, entry.ProductGuid, entry.Generation, entry.PerfectGeneration, GetEfficiency(entry), entry.AverageProductivity, entry.BuildingCount));
        }

        // FindAll instead of Where and ToList, because those leave buffers of the full row count in the shared array pool
        var matches = candidates.FindAll(candidate => filter.ListsGood(candidate.ProductGuid) && filter.ListsIsland(candidate.Island.Key));
        var rows = matches.OrderBy(candidate => candidate.Efficiency is null)
                          .ThenBy(candidate => candidate.Efficiency is { } efficiency ? PageFormat.RoundPercent(efficiency) : 0)
                          .ThenBy(candidate => candidate.Island.Key.SessionGuid)
                          .ThenBy(candidate => candidate.Island.Key.IslandId)
                          .ThenBy(candidate => candidate.Island.Key.AreaIndex)
                          .ThenBy(candidate => candidate.ProductGuid)
                          .Take(MaxRows)
                          .Select(candidate => CreateRow(candidate, catalog, missingIcons))
                          .ToList();

        return new RegionEfficiencyView
               {
                   Region = region,
                   HasValues = RegionEntries.HasValues(region, tickIslands),
                   Rows = rows,
                   RowCount = matches.Count,
                   Islands = [
                                 .. islands.Where(pair => filter.ListsIsland(pair.Island.Key))
                                           .Select(pair => new EfficiencyIsland
                                                           {
                                                               Key = pair.Island.Key,
                                                               Name = pair.Island.Name,
                                                               Productivity = pair.Sum.Value
                                                           })
                             ],
                   Productivity = regionSum.Value,
                   Filter = new RegionFilterView
                            {
                                IsSet = filter.IsSet,
                                TotalCount = candidates.Count,
                                Options = RegionFilterOptionsBuilder.ForRows(candidates.CountBy(candidate => candidate.ProductGuid),
                                                                             candidates.CountBy(candidate => candidate.Island),
                                                                             catalog,
                                                                             missingIcons)
                            }
               };
    }

    /// <summary>
    /// Gets the efficiency of an entry from its raw values.
    /// </summary>
    /// <param name="entry">The entry</param>
    /// <returns>The efficiency in percent, or <see langword="null"/> when no positive perfect generation or no generation is given</returns>
    private static double? GetEfficiency(ContractTickEntry entry)
    {
        return entry is { Generation: { } generation, PerfectGeneration: > 0 and { } perfect }
                   ? 100.0 * generation / perfect
                   : null;
    }

    /// <summary>
    /// Creates the row of a candidate with its names and icon.
    /// </summary>
    /// <param name="candidate">The candidate</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/></param>
    /// <returns>The row</returns>
    private static EfficiencyRow CreateRow(EfficiencyCandidate candidate, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        return new EfficiencyRow
               {
                   Island = candidate.Island.Key,
                   IslandName = candidate.Island.Name,
                   ProductGuid = candidate.ProductGuid,
                   Name = PageNames.Good(candidate.ProductGuid, catalog),
                   IconReference = PageNames.GoodIcon(candidate.ProductGuid, catalog, missingIcons),
                   Production = candidate.Production,
                   PerfectProduction = candidate.PerfectProduction,
                   Efficiency = candidate.Efficiency,
                   Productivity = candidate.Productivity,
                   Buildings = candidate.Buildings
               };
    }

    #endregion // Methods
}