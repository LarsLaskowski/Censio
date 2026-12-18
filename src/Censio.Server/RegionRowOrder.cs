namespace Censio.Server;

/// <summary>
/// The order the rows of a region page share after their own first keys.
/// </summary>
public static class RegionRowOrder
{
    #region Methods

    /// <summary>
    /// Orders rows further by island name and good name as shown, island key and product GUID.
    /// </summary>
    /// <typeparam name="T">The row type</typeparam>
    /// <param name="rows">The rows ordered by their own first keys</param>
    /// <param name="language">The language of the shown names</param>
    /// <returns>The ordered rows</returns>
    public static IOrderedEnumerable<T> ThenByIslandAndGood<T>(this IOrderedEnumerable<T> rows, UiLanguage language)
        where T : IRegionRow
    {
        return rows.ThenBy(row => PageNames.Island(row.IslandName, language), StringComparer.OrdinalIgnoreCase)
                   .ThenBy(row => row.Name.For(language), StringComparer.OrdinalIgnoreCase)
                   .ThenBy(row => row.Island.SessionGuid)
                   .ThenBy(row => row.Island.IslandId)
                   .ThenBy(row => row.Island.AreaIndex)
                   .ThenBy(row => row.ProductGuid);
    }

    #endregion // Methods
}