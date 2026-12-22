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
    public bool IsSet => Folders.Count > 0 || Stations.Count > 0 || Goods.Count > 0;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Removes every chosen option.
    /// </summary>
    public void Clear()
    {
        Folders = [];
        Stations = [];
        Goods = [];
    }

    /// <summary>
    /// Replaces each chosen option by the one of the same key in new options and keeps it when there is none.
    /// </summary>
    /// <param name="options">The new options</param>
    public void Refresh(TradeRouteFilterOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        Folders = Replace(Folders, options.Folders);
        Stations = Replace(Stations, options.Stations);
        Goods = Replace(Goods, options.Goods);
    }

    /// <summary>
    /// Gets the routes that meet the filters, in the given order.
    /// </summary>
    /// <param name="routes">The routes</param>
    /// <returns>The routes listed</returns>
    public IReadOnlyList<TradeRouteView> Apply(IReadOnlyList<TradeRouteView> routes)
    {
        return IsSet
                   ? [.. routes.Where(Meets)]
                   : routes;
    }

    /// <summary>
    /// Replaces each chosen option by the new one of the same key.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="chosen">The chosen options</param>
    /// <param name="options">The new options</param>
    /// <returns>The chosen options</returns>
    private static IReadOnlyList<RouteFilterOption<TKey>> Replace<TKey>(IReadOnlyList<RouteFilterOption<TKey>> chosen, IReadOnlyList<RouteFilterOption<TKey>> options)
        where TKey : notnull
    {
        if (chosen.Count == 0)
        {
            return chosen;
        }

        var byKey = options.ToDictionary(option => option.Key);

        return [.. chosen.Select(option => byKey.GetValueOrDefault(option.Key, option))];
    }

    /// <summary>
    /// Tells whether a route meets every chosen option.
    /// </summary>
    /// <param name="route">The route</param>
    /// <returns>Whether the route is listed</returns>
    private bool Meets(TradeRouteView route)
    {
        return Folders.All(folder => string.Equals(route.Folder, folder.Key, StringComparison.Ordinal))
               && Stations.All(station => route.Stations.Any(stop => stop.Island == station.Key))
               && Goods.All(good => route.Goods.Contains(good.Key));
    }

    #endregion // Methods
}