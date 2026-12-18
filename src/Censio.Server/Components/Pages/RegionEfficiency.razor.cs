namespace Censio.Server.Components.Pages;

/// <summary>
/// The efficiency of a region.
/// </summary>
public partial class RegionEfficiency
{
    #region Properties

    /// <summary>
    /// Gets the heading of the page: the efficiency once it is shown.
    /// </summary>
    private string Heading => Mode == PageMode.Ready
                                  ? Texts.Efficiency
                                  : Texts.RegionsEntry;

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Orders the islands by rounded productivity (without productivity last), shown name and key.
    /// </summary>
    /// <param name="efficiency">The efficiency</param>
    /// <returns>The islands</returns>
    private IEnumerable<EfficiencyIsland> OrderedIslands(RegionEfficiencyView efficiency)
    {
        return efficiency.Islands.OrderBy(island => island.Productivity is null)
                                 .ThenBy(island => island.Productivity is { } productivity ? PageFormat.RoundPercent(productivity) : 0)
                                 .ThenBy(island => PageNames.Island(island.Name, Language), StringComparer.OrdinalIgnoreCase)
                                 .ThenBy(island => island.Key.SessionGuid)
                                 .ThenBy(island => island.Key.IslandId)
                                 .ThenBy(island => island.Key.AreaIndex);
    }

    /// <summary>
    /// Orders the rows by rounded efficiency (without efficiency last), island and good name as shown, island key and product GUID.
    /// </summary>
    /// <param name="efficiency">The efficiency</param>
    /// <returns>The rows</returns>
    private IEnumerable<EfficiencyRow> OrderedRows(RegionEfficiencyView efficiency)
    {
        return efficiency.Rows.OrderBy(row => row.Efficiency is null)
                              .ThenBy(row => row.Efficiency is { } ratio ? PageFormat.RoundPercent(ratio) : 0)
                              .ThenByIslandAndGood(Language);
    }

    #endregion // Methods

    #region RegionPageBase

    /// <inheritdoc />
    protected override RegionPage Page => RegionPage.Efficiency;

    #endregion // RegionPageBase
}