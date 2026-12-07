namespace Censio.Server;

/// <summary>
/// The islands of a region that carry a good.
/// </summary>
public sealed class GoodRegionView
{
    #region Properties

    /// <summary>
    /// Gets the region.
    /// </summary>
    public required RegionView Region { get; init; }

    /// <summary>
    /// Gets the islands of the region that carry the good.
    /// </summary>
    public required IReadOnlyList<GoodIslandRow> Islands { get; init; }

    /// <summary>
    /// Gets the sums over the islands of the region.
    /// </summary>
    public required GoodSums Sum { get; init; }

    #endregion // Properties
}