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

    /// <summary>
    /// Gets a value that indicates whether a value is chosen in any field.
    /// </summary>
    public bool IsSet => Statuses.Count > 0 || Goods.Count > 0 || Islands.Count > 0;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Clears every choice.
    /// </summary>
    public void Clear()
    {
        Statuses = [];
        Goods = [];
        Islands = [];
    }

    /// <summary>
    /// Gives the chosen values their names of the offered options; a value not offered keeps its name.
    /// </summary>
    /// <param name="options">The offered options</param>
    public void Refresh(RegionFilterOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        Statuses = RouteFilterOptionLists.Replace(Statuses, options.Statuses);
        Goods = RouteFilterOptionLists.Replace(Goods, options.Goods);
        Islands = RouteFilterOptionLists.Replace(Islands, options.Islands);
    }

    /// <summary>
    /// Creates the filter of the chosen values.
    /// </summary>
    /// <returns>The filter</returns>
    public RegionFilter ToFilter()
    {
        return new RegionFilter
               {
                   Statuses = Statuses.Select(option => option.Key).ToHashSet(),
                   Goods = Goods.Select(option => option.Key).ToHashSet(),
                   Islands = Islands.Select(option => option.Key).ToHashSet()
               };
    }

    #endregion // Methods
}