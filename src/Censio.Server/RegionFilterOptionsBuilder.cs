namespace Censio.Server;

/// <summary>
/// Builds the values the filter fields of a region page offer.
/// </summary>
public static class RegionFilterOptionsBuilder
{
    #region Methods

    // Skeleton: removed with the implementation
#pragma warning disable RH2003
    /// <summary>
    /// Builds the options of the balance.
    /// </summary>
    /// <param name="statuses">The number of listed goods per status</param>
    /// <param name="products">The product GUIDs of the listed goods</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <returns>The options</returns>
    public static RegionFilterOptions ForBalance(IEnumerable<KeyValuePair<BalanceStatus, int>> statuses, IEnumerable<int> products, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    // Skeleton: removed with the implementation
#pragma warning disable RH2003
    /// <summary>
    /// Builds the options of a page whose rows are goods of islands.
    /// </summary>
    /// <param name="goods">The number of rows per product GUID</param>
    /// <param name="islands">The number of rows per island</param>
    /// <param name="catalog">The catalog lookup, or <see langword="null"/> when none is usable</param>
    /// <param name="missingIcons">The references of the icons not stored, or <see langword="null"/> when unknown</param>
    /// <returns>The options</returns>
    public static RegionFilterOptions ForRows(IEnumerable<KeyValuePair<int, int>> goods, IEnumerable<KeyValuePair<IslandView, int>> islands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)
    {
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    #endregion // Methods
}