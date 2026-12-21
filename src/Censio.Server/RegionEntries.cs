using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Walks the entries of the islands of a region in the latest tick.
/// </summary>
internal static class RegionEntries
{
    #region Methods

    /// <summary>
    /// Determines whether an island of a region has entries in the latest tick.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <returns><see langword="true"/> when an island of the region has entries</returns>
    public static bool HasValues(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands)
    {
        return region.Islands.Any(island => tickIslands.TryGetValue(island.Key, out var tickIsland) && tickIsland.Entries.Any(ShownEntries.IsShown));
    }

    /// <summary>
    /// Gives the first entry of each product on each island of a region that has entries.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <returns>The entries in the order of the islands and their entries</returns>
    public static IEnumerable<RegionEntry> FirstEntries(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands)
    {
        foreach (var island in region.Islands)
        {
            if (tickIslands.TryGetValue(island.Key, out var tickIsland) == false || tickIsland.Entries.Any(ShownEntries.IsShown) == false)
            {
                continue;
            }

            var seen = new HashSet<int>();

            foreach (var entry in tickIsland.Entries.Where(candidate => ShownEntries.IsShown(candidate) && seen.Add(candidate.ProductGuid)))
            {
                yield return new RegionEntry(island, entry);
            }
        }
    }

    #endregion // Methods
}