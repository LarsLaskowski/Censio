namespace Censio.Server.Components.Pages;

/// <summary>
/// The economics of a region.
/// </summary>
public partial class RegionEconomics
{
    #region Properties

    /// <summary>
    /// Gets the heading of the page: the economics once it is shown.
    /// </summary>
    private string Heading => Mode == PageMode.Ready
                                  ? Texts.Economics
                                  : Texts.RegionsEntry;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Gives the CSS class of a profit.
    /// </summary>
    /// <param name="profit">The profit</param>
    /// <returns>The error text class for a negative profit, otherwise <see langword="null"/></returns>
    public static string? ProfitClass(long profit)
    {
        return profit < 0 ? "mud-error-text" : null;
    }

    /// <summary>
    /// Gets the status message of the filters, from the view so that it belongs to the shown rows.
    /// </summary>
    /// <param name="economics">The economics</param>
    /// <returns>The text, empty without a filter</returns>
    private string FilterMessage(RegionEconomicsView economics)
    {
        return economics.Filter.IsSet
                   ? PageNames.FilteredRows(economics.RowCount, economics.Filter.TotalCount, Language)
                   : string.Empty;
    }

    /// <summary>
    /// Orders the islands by profit sum, shown name and key.
    /// </summary>
    /// <param name="economics">The economics</param>
    /// <returns>The islands</returns>
    private IEnumerable<EconomicsIsland> OrderedIslands(RegionEconomicsView economics)
    {
        return economics.Islands.OrderBy(island => island.Sums.Profit)
                                .ThenBy(island => PageNames.Island(island.Name, Language), StringComparer.OrdinalIgnoreCase)
                                .ThenBy(island => island.Key.SessionGuid)
                                .ThenBy(island => island.Key.IslandId)
                                .ThenBy(island => island.Key.AreaIndex);
    }

    /// <summary>
    /// Orders the rows by profit, island and good name as shown, island key and product GUID.
    /// </summary>
    /// <param name="economics">The economics</param>
    /// <returns>The rows</returns>
    private IEnumerable<EconomicsRow> OrderedRows(RegionEconomicsView economics)
    {
        return economics.Rows.OrderBy(row => row.Profit).ThenByIslandAndGood(Language);
    }

    #endregion // Methods

    #region RegionPageBase

    /// <inheritdoc />
    protected override RegionPage Page => RegionPage.Economics;

    #endregion // RegionPageBase
}