using Censio.Contracts;

namespace Censio.Server;

/// <summary>
/// Builds the goods search of a profile view from its regions and the latest tick.
/// </summary>
public static class GoodsViewBuilder
{
    #region Methods

#pragma warning disable RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Builds the goods search.
    /// </summary>
    /// <param name="regions">The regions</param>
    /// <param name="tickIslands">The islands of the latest tick</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <param name="request">The request</param>
    /// <returns>The goods search</returns>
    public static GoodsView Build(IReadOnlyList<RegionView> regions,
                                  IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands,
                                  PageCatalog? catalog,
                                  IReadOnlySet<string>? missingIcons,
                                  GoodsRequest request)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003 // Skeleton: removed with the implementation

    #endregion // Methods
}