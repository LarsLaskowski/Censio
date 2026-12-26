namespace Censio.Server;

/// <summary>
/// The values chosen in the filter fields of a region page.
/// </summary>
public sealed class RegionFilterChoices
{
    #region Properties

    /// <summary>
    /// Gets or sets the chosen statuses.
    /// </summary>
    public IReadOnlyList<RouteFilterOption<BalanceStatus>> Statuses { get; set; } = [];

    /// <summary>
    /// Gets or sets the chosen goods.
    /// </summary>
    public IReadOnlyList<RouteFilterOption<int>> Goods { get; set; } = [];

    /// <summary>
    /// Gets or sets the chosen islands.
    /// </summary>
    public IReadOnlyList<RouteFilterOption<IslandKey>> Islands { get; set; } = [];

    // Skeleton: removed with the implementation
#pragma warning disable S2325
    /// <summary>
    /// Gets a value that indicates whether a value is chosen in any field.
    /// </summary>
    public bool IsSet => false;
#pragma warning restore S2325

    #endregion // Properties

    #region Methods

    // Skeleton: removed with the implementation
#pragma warning disable S2325, RH2003
    /// <summary>
    /// Clears every choice.
    /// </summary>
    public void Clear()
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

    // Skeleton: removed with the implementation
#pragma warning disable S2325, RH2003
    /// <summary>
    /// Gives the chosen values their names of the offered options; a value not offered keeps its name.
    /// </summary>
    /// <param name="options">The offered options</param>
    public void Refresh(RegionFilterOptions options)
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

    // Skeleton: removed with the implementation
#pragma warning disable S2325, RH2003
    /// <summary>
    /// Creates the filter of the chosen values.
    /// </summary>
    /// <returns>The filter</returns>
    public RegionFilter ToFilter()
    {
        throw new NotImplementedException();
    }
#pragma warning restore S2325, RH2003

    #endregion // Methods
}