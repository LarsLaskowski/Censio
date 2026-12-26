using System.Globalization;

using Censio.Contracts;

using static Censio.Server.Tests.RegionFilterTestData;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the filter of <see cref="RegionEconomicsBuilder" />.
/// </summary>
[TestClass]
public sealed class RegionEconomicsBuilderFilterTests
{
    #region Methods

    /// <summary>
    /// Chosen goods list exactly their rows; the table of islands and the figures of the region stay.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void RegionEconomicsBuilderFilterGoodsKeepIslandsAndTotal()
    {
        // Arrange
        var (region, tick) = RegionFilterRowsScenarios.GoodsOverTwoIslands();

        var unfiltered = Build(region, tick, RegionFilter.None);

        // Act
        var shown = Build(region, tick, Choose(goods: [1, 2]));

        // Assert
        RegionFilterRowsScenarios.AssertGoodsListed(unfiltered, shown);
    }

    /// <summary>
    /// Chosen islands list exactly their rows and leave exactly them in the table of islands, also with a chosen good one of them lacks.
    /// </summary>
    /// <param name="goods">The chosen product GUIDs</param>
    /// <param name="expected">The expected rows</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(new int[0], new[] { "10/1/0 1", "10/1/0 2", "10/3/0 2" })]
    [DataRow(new[] { 1 }, new[] { "10/1/0 1" })]
    public void RegionEconomicsBuilderFilterIslandsNarrowBothTables(int[] goods, string[] expected)
    {
        // Arrange
        var (region, tick) = RegionFilterRowsScenarios.ThreeIslands();

        var unfiltered = Build(region, tick, RegionFilter.None);

        // Act
        var shown = Build(region, tick, Choose(goods: goods, islands: [Key(1), Key(3)]));

        // Assert
        RegionFilterRowsScenarios.AssertIslandsNarrowed(unfiltered, shown, expected);
    }

    /// <summary>
    /// All goods and islands with entries are offered with their number of rows, whatever is chosen and past the limit.
    /// </summary>
    [TestMethod]
    [TestCategory("AC5")]
    [TestCategory("AC15")]
    public void RegionEconomicsBuilderFilterOffersAllValuesWithCounts()
    {
        // Arrange
        var (region, tick) = RegionFilterRowsScenarios.ManyValues();

        // Act
        var shown = Build(region, tick, Choose(islands: [Key(2)]));

        // Assert
        RegionFilterRowsScenarios.AssertAllValuesOffered(shown);
    }

    /// <summary>
    /// A row that the limit cuts without a filter is listed when the filter matches it.
    /// </summary>
    [TestMethod]
    [TestCategory("AC6")]
    public void RegionEconomicsBuilderFilterFindsRowPastLimit()
    {
        // Arrange
        var (region, tick) = RegionFilterRowsScenarios.PastLimit();

        // Act
        var shown = Build(region, tick, Choose(goods: [501]));

        // Assert
        RegionFilterRowsScenarios.AssertRowPastLimitFound(shown);
    }

    /// <summary>
    /// More than 500 matching rows show the first 500 of them in the order of the page.
    /// </summary>
    [TestMethod]
    [TestCategory("AC6")]
    [TestCategory("AC15")]
    public void RegionEconomicsBuilderFilterCutsMatchesToLimit()
    {
        // Arrange
        var (region, tick) = RegionFilterRowsScenarios.MoreMatchesThanLimit();

        // Act
        var shown = Build(region, tick, Choose(islands: [Key(1)]));

        // Assert
        RegionFilterRowsScenarios.AssertMatchesCut(shown);
    }

    /// <summary>
    /// Builds the view and gives what the shared assertions read.
    /// </summary>
    /// <param name="region">The region</param>
    /// <param name="tick">The islands of the tick</param>
    /// <param name="filter">The filter</param>
    /// <returns>The snapshot</returns>
    private static RegionFilterRowsSnapshot Build(RegionView region, Dictionary<IslandKey, ContractTickIsland> tick, RegionFilter filter)
    {
        var view = RegionEconomicsBuilder.Build(region, tick, null, null, filter);

        return new RegionFilterRowsSnapshot([.. view.Rows.Select(row => Row(row.Island, row.ProductGuid))],
                                            view.RowCount,
                                            view.Filter,
                                            [.. view.Islands.Select(island => string.Create(CultureInfo.InvariantCulture, $"{island.Key.IslandId} {island.Name} {island.Sums.Maintenance} {island.Sums.Income} {island.Sums.Profit}"))],
                                            string.Create(CultureInfo.InvariantCulture, $"{view.Total.Maintenance} {view.Total.Income} {view.Total.Profit}"));
    }

    #endregion // Methods
}