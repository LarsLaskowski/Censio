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
#pragma warning disable S1172, RH2003 // Skeleton: removed with the implementation
    public static RegionBalanceView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S1172, RH2003 // Skeleton: removed with the implementation

    #endregion // Methods
}