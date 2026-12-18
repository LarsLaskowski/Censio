namespace Censio.Server;

/// <summary>
/// The order the rows of a region page share after their own first keys.
/// </summary>
public static class RegionRowOrder
{
    #region Methods

    // Skeleton: removed with the implementation
#pragma warning disable RH2003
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
        throw new NotImplementedException();
    }
#pragma warning restore RH2003

    #endregion // Methods
}