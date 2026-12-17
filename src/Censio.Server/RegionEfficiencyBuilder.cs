using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Builds the efficiency of a region from the islands of the latest tick.
/// </summary>
public static class RegionEfficiencyBuilder
{
    #region Constants

#pragma warning disable RH2003 // Skeleton: removed with the implementation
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
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    #endregion // Methods
}