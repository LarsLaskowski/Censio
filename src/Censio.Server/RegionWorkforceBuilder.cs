using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Builds the workforce of a region from the islands of the latest tick.
/// </summary>
public static class RegionWorkforceBuilder
{
    #region Constants

    /// <summary>
    /// The maximum number of workforce types shown.
    /// </summary>
    public const int MaxTypes = 50;

    /// <summary>
    /// The maximum number of rows of the drill-down shown.
    /// </summary>
    public const int MaxRows = 500;

    #endregion // Constants

    #region Methods

    /// <summary>
    /// Builds the workforce of a region.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <param name="selected">The selected cell, or <see langword="null"/> for none</param>
    /// <returns>The workforce</returns>
    public static RegionWorkforceView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, WorkforceCell? selected)
    {
        var islands = new List<(IslandView Island, Dictionary<int, long> Sums)>();
        var regionSums = new Dictionary<int, long>();
        var collected = new List<(ContractTickEntry Entry, int Amount)>();
        var current = default(Dictionary<int, long>);
        var currentIsland = default(IslandView);

        foreach (var candidate in RegionEntries.FirstEntries(region, tickIslands))
        {
            if (currentIsland is null || currentIsland.Key != candidate.Island.Key)
            {
                currentIsland = candidate.Island;
                current = [];
                islands.Add((currentIsland, current));
            }

            var isSelectedIsland = selected is { } cell && cell.Island == currentIsland.Key;

            foreach (var (workforceGuid, amount) in candidate.Entry.WorkforceAmounts)
            {
                current![workforceGuid] = current.GetValueOrDefault(workforceGuid) + amount;
                regionSums[workforceGuid] = regionSums.GetValueOrDefault(workforceGuid) + amount;

                if (isSelectedIsland && amount != 0 && selected!.Value.WorkforceGuid == workforceGuid)
                {
                    collected.Add((candidate.Entry, amount));
                }
            }
        }

        var shownGuids = islands.SelectMany(island => island.Sums.Where(pair => pair.Value != 0).Select(pair => pair.Key))
                                .Distinct()
                                .ToList();
        var types = shownGuids.Select(guid => (WorkforceGuid: guid, Total: regionSums[guid]))
                              .OrderByDescending(type => type.Total)
                              .ThenBy(type => type.WorkforceGuid)
                              .Take(MaxTypes)
                              .Select(type => new WorkforceType
                                              {
                                                  WorkforceGuid = type.WorkforceGuid,
                                                  Name = PageNames.Workforce(type.WorkforceGuid, catalog),
                                                  Total = type.Total
                                              })
                              .ToList();

        return new RegionWorkforceView
               {
                   Region = region,
                   HasValues = RegionEntries.HasValues(region, tickIslands),
                   Types = types,
                   TypeCount = shownGuids.Count,
                   Islands = [
                                 .. islands.Select(island => new WorkforceIsland
                                                             {
                                                                 Key = island.Island.Key,
                                                                 Name = island.Island.Name,
                                                                 Amounts = [.. types.Select(type => island.Sums.GetValueOrDefault(type.WorkforceGuid))]
                                                             })
                             ],
                   Selected = BuildDrillDown(selected, types, islands, collected, catalog, missingIcons)
               };
    }

    /// <summary>
    /// Builds the drill-down of the selected cell.
    /// </summary>
    /// <param name="selected">The selected cell, or <see langword="null"/> for none</param>
    /// <param name="types">The types shown</param>
    /// <param name="islands">The islands with their sums by workforce GUID</param>
    /// <param name="collected">The entries of the selected island with a non-zero amount of the selected workforce</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/></param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/></param>
    /// <returns>The drill-down, or <see langword="null"/> when the cell is not shown or its sum is 0</returns>
    private static WorkforceDrillDown? BuildDrillDown(WorkforceCell? selected, List<WorkforceType> types, List<(IslandView Island, Dictionary<int, long> Sums)> islands, List<(ContractTickEntry Entry, int Amount)> collected, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        if (selected is not { } cell
            || types.FirstOrDefault(type => type.WorkforceGuid == cell.WorkforceGuid) is not { } type
            || islands.FirstOrDefault(island => island.Island.Key == cell.Island) is not { Island: { } island, Sums: { } sums }
            || sums.GetValueOrDefault(cell.WorkforceGuid) == 0)
        {
            return null;
        }

        var rows = collected.OrderByDescending(item => item.Amount)
                            .ThenBy(item => item.Entry.ProductGuid)
                            .Take(MaxRows)
                            .Select(item => new WorkforceRow
                                            {
                                                ProductGuid = item.Entry.ProductGuid,
                                                Name = PageNames.Good(item.Entry.ProductGuid, catalog),
                                                IconReference = PageNames.GoodIcon(item.Entry.ProductGuid, catalog, missingIcons),
                                                Buildings = item.Entry.BuildingCount,
                                                Amount = item.Amount
                                            })
                            .ToList();

        return new WorkforceDrillDown
               {
                   Cell = cell,
                   WorkforceName = type.Name,
                   IslandName = island.Name,
                   Rows = rows,
                   RowCount = collected.Count
               };
    }

    #endregion // Methods
}