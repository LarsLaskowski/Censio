namespace Censio.Server;

/// <summary>
/// A trade route that delivers a good to an island, with the islands it loads the good at.
/// </summary>
public sealed class RouteDelivery
{
    #region Properties

    /// <summary>
    /// Gets the route.
    /// </summary>
    public required TradeRouteView Route { get; init; }

    /// <summary>
    /// Gets the other islands the route loads the good at, each once, in station order.
    /// </summary>
    public required IReadOnlyList<TradeRouteStop> Sources { get; init; }

    #endregion // Properties
}