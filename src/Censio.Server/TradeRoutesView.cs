namespace Censio.Server;

/// <summary>
/// The trade routes of a profile as a page shows them.
/// </summary>
public sealed class TradeRoutesView
{
    #region Properties

    /// <summary>
    /// Gets the receive time of the trade routes.
    /// </summary>
    public required DateTimeOffset AsOf { get; init; }

    /// <summary>
    /// Gets the routes.
    /// </summary>
    public required IReadOnlyList<TradeRouteView> Routes { get; init; }

    /// <summary>
    /// Gets the goods the routes of the view carry.
    /// </summary>
    public IReadOnlyList<GoodsItem> Goods { get; init; } = [];

    /// <summary>
    /// Gets a value indicating whether any route of the profile carries a good.
    /// </summary>
    public bool HasGoods { get; init; }

    /// <summary>
    /// Gets the delivering routes by product GUID of the goods in deficit, or <see langword="null"/> when there are none to tell.
    /// </summary>
    public IReadOnlyDictionary<int, IReadOnlyList<RouteDelivery>>? Deliveries { get; init; }

    /// <summary>
    /// Gets the routes that take each shown good away by product GUID, or <see langword="null"/> when there are none to tell.
    /// </summary>
    public IReadOnlyDictionary<int, IReadOnlyList<RouteDelivery>>? OutgoingDeliveries { get; init; }

    #endregion // Properties
}