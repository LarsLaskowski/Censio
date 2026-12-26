using static Censio.Server.Tests.RegionFilterTestData;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the filter of <see cref="RegionBalanceBuilder" />.
/// </summary>
[TestClass]
public sealed class RegionBalanceBuilderFilterTests
{
    #region Methods

    /// <summary>
    /// Chosen statuses list exactly the goods with one of them, and the view names the number of goods without a filter.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void RegionBalanceBuilderFilterStatusesListOnlyThoseGoods()
    {
        // Arrange
        var region = Region(Listed(1, "Isle 1"), Listed(2, "Isle 2"));
        var tick = Tick(Island(1, Entry(1, -1f), Entry(2, -1f), Entry(3)),
                        Island(2, Entry(2, 2f)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null, Choose([BalanceStatus.Deficit, BalanceStatus.Surplus]));

        // Assert
        Assert.AreSequenceEqual([1, 3], [.. balance.Rows.Select(row => row.ProductGuid)], "Only the goods in deficit and in surplus should be listed, not the coverable one");
        Assert.AreEqual(2, balance.RowCount, "The row count should count the matching goods");
        Assert.AreEqual(3, balance.Filter.TotalCount, "The total should count every listed good");
        Assert.IsTrue(balance.Filter.IsSet, "The view should say that the read was filtered");
    }

    /// <summary>
    /// The field offers the three statuses in the order of the enum in both languages, each with its number of goods, zero
    /// included, whatever is chosen.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void RegionBalanceBuilderFilterOffersThreeStatusesWithCounts()
    {
        // Arrange
        var region = Region(Listed(1, "Isle 1"));
        var tick = Tick(Island(1, Entry(1, -1f), Entry(2, -1f), Entry(3)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null, Choose([BalanceStatus.Surplus]));

        // Assert
        string[] expected = ["Deficit Deficit|Defizit x2", "Coverable Coverable|Ausgleichbar x0", "Surplus Surplus|Überschuss x1"];

        Assert.AreSequenceEqual(expected, [.. balance.Filter.Options.Arrange(UiLanguage.German).Statuses.Select(Describe)], "Every status should be offered in order with its number of goods");
    }

    /// <summary>
    /// Chosen goods list exactly those goods, together with a status only those that also have it.
    /// </summary>
    /// <param name="statuses">The chosen statuses</param>
    /// <param name="expected">The expected product GUIDs</param>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(new BalanceStatus[0], new[] { 1, 3 })]
    [DataRow(new[] { BalanceStatus.Deficit }, new[] { 1 })]
    public void RegionBalanceBuilderFilterGoodsAndStatusNarrowTogether(BalanceStatus[] statuses, int[] expected)
    {
        // Arrange
        var region = Region(Listed(1, "Isle 1"));
        var tick = Tick(Island(1, Entry(1, -1f), Entry(2, -1f), Entry(3), Entry(4)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null, Choose(statuses, [1, 3]));

        // Assert
        Assert.AreSequenceEqual(expected, [.. balance.Rows.Select(row => row.ProductGuid)], "Only the chosen goods of a chosen status should be listed");
        Assert.AreEqual(4, balance.Filter.TotalCount, "The total should count every listed good");
    }

    /// <summary>
    /// The goods offered are all listed goods, also those past the 500 shown, each once, whatever is chosen.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    [TestCategory("AC15")]
    public void RegionBalanceBuilderFilterOffersGoodsPastLimit()
    {
        // Arrange
        var region = Region(Listed(1, "Isle 1"), Listed(2, "Isle 2"));
        var tick = Tick(Island(1, Entries(1, 600)),
                        Island(2, Entries(1, 3)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null, Choose(goods: [1]));

        // Assert
        Assert.AreSequenceEqual([.. Enumerable.Range(1, 600)], [.. balance.Filter.Options.Goods.Select(option => option.Key).Order()], "Every listed good should be offered once");
        Assert.IsEmpty(balance.Filter.Options.Islands, "The balance has no island filter");
    }

    /// <summary>
    /// A good that the limit cuts without a filter is listed when the filter matches it.
    /// </summary>
    [TestMethod]
    [TestCategory("AC6")]
    public void RegionBalanceBuilderFilterFindsRowPastLimit()
    {
        // Arrange
        var region = Region(Listed(1, "Isle 1"));
        var tick = Tick(Island(1, Entries(1, 501)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null, Choose(goods: [501]));

        // Assert
        Assert.AreSequenceEqual([501], [.. balance.Rows.Select(row => row.ProductGuid)], "The good past the limit should be found");
        Assert.AreEqual(1, balance.RowCount, "The row count should count the matching goods");
        Assert.AreEqual(501, balance.Filter.TotalCount, "The total should count every listed good");
    }

    /// <summary>
    /// More than 500 matching goods show the first 500 of the matching ones in the order of the page.
    /// </summary>
    [TestMethod]
    [TestCategory("AC6")]
    [TestCategory("AC15")]
    public void RegionBalanceBuilderFilterCutsMatchesToLimit()
    {
        // Arrange
        var region = Region(Listed(1, "Isle 1"));
        var tick = Tick(Island(1, [.. Entries(1, 501), .. Enumerable.Range(1000, 100).Select(guid => Entry(guid, -1f))]));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null, Choose([BalanceStatus.Surplus]));

        // Assert
        Assert.AreSequenceEqual([.. Enumerable.Range(1, 500)], [.. balance.Rows.Select(row => row.ProductGuid)], "The first 500 matching goods should be listed");
        Assert.AreEqual(501, balance.RowCount, "The row count should count every matching good");
        Assert.AreEqual(601, balance.Filter.TotalCount, "The total should count every listed good");
    }

    #endregion // Methods
}