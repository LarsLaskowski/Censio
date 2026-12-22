namespace Censio.Server;

/// <summary>
/// The options of the filter fields of the trade routes page.
/// </summary>
public sealed class TradeRouteFilterOptions
{
    #region Properties

    /// <summary>
    /// Gets the folders.
    /// </summary>
    public required IReadOnlyList<RouteFilterOption<string>> Folders { get; init; }

    /// <summary>
    /// Gets the stations.
    /// </summary>
    public required IReadOnlyList<RouteFilterOption<IslandKey>> Stations { get; init; }

    /// <summary>
    /// Gets the goods.
    /// </summary>
    public required IReadOnlyList<RouteFilterOption<int>> Goods { get; init; }

    #endregion // Properties
}