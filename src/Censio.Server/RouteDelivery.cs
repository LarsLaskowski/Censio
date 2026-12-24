namespace Censio.Server;

/// <summary>
/// A trade route that delivers a good to an island or takes it away, with the other islands it handles the good at.
/// </summary>
public sealed class RouteDelivery
{
    #region Properties

    /// <summary>
    /// Gets the route.
    /// </summary>
    public required TradeRouteView Route { get; init; }

    /// <summary>
    /// Gets the other islands the route loads the good at for a delivery, or unloads it at for a good taken away, each once, in station order.
    /// </summary>
    public required IReadOnlyList<TradeRouteStop> Islands { get; init; }

    #endregion // Properties
}