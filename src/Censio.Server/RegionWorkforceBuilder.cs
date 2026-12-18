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
#pragma warning disable RH2003 // Skeleton: removed with the implementation
        throw new NotImplementedException();
#pragma warning restore RH2003
    }

    #endregion // Methods
}