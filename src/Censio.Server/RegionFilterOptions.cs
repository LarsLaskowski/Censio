namespace Censio.Server;

/// <summary>
/// The values the filter fields of a region page offer.
/// </summary>
public sealed class RegionFilterOptions
{
    #region Properties

    /// <summary>
    /// Gets the statuses.
    /// </summary>
    public required IReadOnlyList<RouteFilterOption<BalanceStatus>> Statuses { get; init; }

    /// <summary>
    /// Gets the goods.
    /// </summary>
    public required IReadOnlyList<RouteFilterOption<int>> Goods { get; init; }

    /// <summary>
    /// Gets the islands.
    /// </summary>
    public required IReadOnlyList<RouteFilterOption<IslandKey>> Islands { get; init; }

    #endregion // Properties

    #region Methods

    // Skeleton: removed with the implementation
#pragma warning disable S2325, RH2003
    /// <summary>
    /// Orders the options and appends the key to equal names.
    /// </summary>
    /// <param name="language">The language that orders the options</param>
    /// <returns>The arranged options</returns>
    public RegionFilterOptions Arrange(UiLanguage language)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

    #endregion // Methods
}