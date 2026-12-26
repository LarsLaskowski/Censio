using System.Collections.Frozen;

namespace Censio.Server;

/// <summary>
/// The filter of the rows of a region page: the values chosen per field, where an empty set lets every row pass.
/// </summary>
public sealed class RegionFilter
{
    #region Properties

    /// <summary>
    /// Gets the filter without a chosen value.
    /// </summary>
    public static RegionFilter None { get; } = new()
                                               {
                                                   Statuses = FrozenSet<BalanceStatus>.Empty,
                                                   Goods = FrozenSet<int>.Empty,
                                                   Islands = FrozenSet<IslandKey>.Empty
                                               };

    /// <summary>
    /// Gets the chosen statuses.
    /// </summary>
    public required IReadOnlySet<BalanceStatus> Statuses { get; init; }

    /// <summary>
    /// Gets the product GUIDs of the chosen goods.
    /// </summary>
    public required IReadOnlySet<int> Goods { get; init; }

    /// <summary>
    /// Gets the keys of the chosen islands.
    /// </summary>
    public required IReadOnlySet<IslandKey> Islands { get; init; }

    /// <summary>
    /// Gets a value that indicates whether a value is chosen in any field.
    /// </summary>
    public bool IsSet => Statuses.Count > 0 || Goods.Count > 0 || Islands.Count > 0;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Determines whether rows of a status pass the filter.
    /// </summary>
    /// <param name="status">The status</param>
    /// <returns><see langword="true"/> when the status is chosen or no status is</returns>
    public bool ListsStatus(BalanceStatus status)
    {
        return Statuses.Count == 0 || Statuses.Contains(status);
    }

    /// <summary>
    /// Determines whether rows of a good pass the filter.
    /// </summary>
    /// <param name="productGuid">The product GUID of the good</param>
    /// <returns><see langword="true"/> when the good is chosen or no good is</returns>
    public bool ListsGood(int productGuid)
    {
        return Goods.Count == 0 || Goods.Contains(productGuid);
    }

    /// <summary>
    /// Determines whether rows of an island pass the filter.
    /// </summary>
    /// <param name="island">The key of the island</param>
    /// <returns><see langword="true"/> when the island is chosen or no island is</returns>
    public bool ListsIsland(IslandKey island)
    {
        return Islands.Count == 0 || Islands.Contains(island);
    }

    #endregion // Methods
}