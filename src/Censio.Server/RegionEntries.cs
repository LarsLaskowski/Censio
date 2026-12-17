using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Walks the entries of the islands of a region in the latest tick.
/// </summary>
internal static class RegionEntries
{
    #region Methods

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Determines whether an island of a region has entries in the latest tick.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <returns><see langword="true"/> when an island of the region has entries</returns>
    public static bool HasValues(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Gives the first entry of each product on each island of a region that has entries.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tickIslands">The islands of the latest tick by key</param>
    /// <returns>The entries in the order of the islands and their entries</returns>
    public static IEnumerable<RegionEntry> FirstEntries(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    #endregion // Methods
}