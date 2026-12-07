namespace Censio.Server;

/// <summary>
/// The goods search of a profile view: the goods the latest tick carries and the result of the requested good.
/// </summary>
public sealed class GoodsView
{
    #region Properties

    /// <summary>
    /// Gets the request the view was built for.
    /// </summary>
    public required GoodsRequest Request { get; init; }

    /// <summary>
    /// Gets the goods the latest tick carries on any island.
    /// </summary>
    public required IReadOnlyList<GoodsItem> Goods { get; init; }

    /// <summary>
    /// Gets the result of the requested good, or <see langword="null"/> when the request names none.
    /// </summary>
    public required GoodResultView? Result { get; init; }

    #endregion // Properties
}