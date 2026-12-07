namespace Censio.Server;

/// <summary>
/// The result of a good: the regions with an island that carries it and the total.
/// </summary>
public sealed class GoodResultView
{
    #region Properties

    /// <summary>
    /// Gets the good.
    /// </summary>
    public required GoodsItem Good { get; init; }

    /// <summary>
    /// Gets the regions with an island that carries the good.
    /// </summary>
    public required IReadOnlyList<GoodRegionView> Regions { get; init; }

    /// <summary>
    /// Gets the sums over all listed islands.
    /// </summary>
    public required GoodSums Total { get; init; }

    #endregion // Properties
}