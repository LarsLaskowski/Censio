namespace Censio.Server;

/// <summary>
/// The filters chosen on the trade routes page.
/// </summary>
public sealed class TradeRouteFilter
{
    #region Properties

    /// <summary>
    /// Gets or sets the chosen folders.
    /// </summary>
    public IReadOnlyList<RouteFilterOption<string>> Folders { get; set; } = [];

    /// <summary>
    /// Gets or sets the chosen stations.
    /// </summary>
    public IReadOnlyList<RouteFilterOption<IslandKey>> Stations { get; set; } = [];

    /// <summary>
    /// Gets or sets the chosen goods.
    /// </summary>
    public IReadOnlyList<RouteFilterOption<int>> Goods { get; set; } = [];

    /// <summary>
    /// Gets a value indicating whether anything is chosen.
    /// </summary>
    public bool IsSet => IsAnyChosen();

    #endregion // Properties

    #region Methods

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Removes every chosen option.
    /// </summary>
    public void Clear()
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Replaces each chosen option by the one of the same key in new options and keeps it when there is none.
    /// </summary>
    /// <param name="options">The new options</param>
    public void Refresh(TradeRouteFilterOptions options)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Gets the routes that meet the filters, in the given order.
    /// </summary>
    /// <param name="routes">The routes</param>
    /// <returns>The routes listed</returns>
    public IReadOnlyList<TradeRouteView> Apply(IReadOnlyList<TradeRouteView> routes)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

#pragma warning disable S2325, RH2003 // Skeleton: removed with the implementation
    /// <summary>
    /// Tells whether anything is chosen.
    /// </summary>
    /// <returns>Whether anything is chosen</returns>
    private bool IsAnyChosen()
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

    #endregion // Methods
}