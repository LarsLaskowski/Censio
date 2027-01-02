namespace Censio.Server;

/// <summary>
/// What a page asks the view of a profile to carry.
/// </summary>
public sealed class ProfileViewRequest
{
    #region Properties

    /// <summary>
    /// Gets the shown island, or <see langword="null"/> for none.
    /// </summary>
    public IslandKey? Island { get; init; }

    /// <summary>
    /// Gets a value that indicates whether the view carries the trade routes.
    /// </summary>
    public bool HasTradeRoutes { get; init; }

    /// <summary>
    /// Gets a value that indicates whether the view carries the coverage of deficits by trade routes.
    /// </summary>
    public bool HasCoverage { get; init; }

    /// <summary>
    /// Gets the region page the view carries, or <see langword="null"/> for none.
    /// </summary>
    public RegionPageRequest? Region { get; init; }

    /// <summary>
    /// Gets the goods search the view carries, or <see langword="null"/> for none.
    /// </summary>
    public GoodsRequest? Goods { get; init; }

    #endregion // Properties
}