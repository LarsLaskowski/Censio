using Censio.Contracts;

using static Censio.Server.Tests.RegionFilterTestData;

namespace Censio.Server.Tests;

/// <summary>
/// The regions and ticks, and the assertions, that the filter tests of the efficiency and economics builders share.
/// </summary>
internal static class RegionFilterRowsScenarios
{
    #region Methods

    /// <summary>
    /// Creates two islands with goods 1 to 3 and goods 1 and 3.
    /// </summary>
    /// <returns>The region and the tick</returns>
    public static (RegionView Region, Dictionary<IslandKey, ContractTickIsland> Tick) GoodsOverTwoIslands()
    {
        return (Region(Listed(1, "Isle 1"), Listed(2, "Isle 2")),
                Tick(Island(1, Entry(1), Entry(2), Entry(3)),
                     Island(2, Entry(1), Entry(3))));
    }

    /// <summary>
    /// Creates three islands, of which the third lacks good 1.
    /// </summary>
    /// <returns>The region and the tick</returns>
    public static (RegionView Region, Dictionary<IslandKey, ContractTickIsland> Tick) ThreeIslands()
    {
        return (Region(Listed(1, "Isle 1"), Listed(2, "Isle 2"), Listed(3, "Isle 3")),
                Tick(Island(1, Entry(1), Entry(2)),
                     Island(2, Entry(1), Entry(2)),
                     Island(3, Entry(2))));
    }

    /// <summary>
    /// Creates 600 rows: goods 1 to 400 on one island, goods 1 to 200 on another, and an island without entries.
    /// </summary>
    /// <returns>The region and the tick</returns>
    public static (RegionView Region, Dictionary<IslandKey, ContractTickIsland> Tick) ManyValues()
    {
        return (Region(Listed(1, "Isle 1"), Listed(2, "Isle 2"), Listed(3, "Isle 3")),
                Tick(Island(1, Entries(1, 400)),
                     Island(2, Entries(1, 200)),
                     Island(3)));
    }

    /// <summary>
    /// Creates one island with 501 goods, so the last is past the limit.
    /// </summary>
    /// <returns>The region and the tick</returns>
    public static (RegionView Region, Dictionary<IslandKey, ContractTickIsland> Tick) PastLimit()
    {
        return (Region(Listed(1, "Isle 1")), Tick(Island(1, Entries(1, 501))));
    }

    /// <summary>
    /// Creates an island with 501 goods and one with 100 goods that order before them on both pages.
    /// </summary>
    /// <returns>The region and the tick</returns>
    public static (RegionView Region, Dictionary<IslandKey, ContractTickIsland> Tick) MoreMatchesThanLimit()
    {
        return (Region(Listed(1, "Isle 1"), Listed(2, "Isle 2")),
                Tick(Island(1, Entries(1, 501)),
                     Island(2, Entries(1000, 100, 0.5f, -100))));
    }

    /// <summary>
    /// Asserts that goods 1 and 2 chosen list their rows and leave the table of islands and the figures of the region.
    /// </summary>
    /// <param name="unfiltered">The view without a filter</param>
    /// <param name="shown">The view with the goods chosen</param>
    public static void AssertGoodsListed(RegionFilterRowsSnapshot unfiltered, RegionFilterRowsSnapshot shown)
    {
        string[] expected = [Row(Key(1), 1), Row(Key(1), 2), Row(Key(2), 1)];

        Assert.AreSequenceEqual(expected, [.. shown.Rows], "Only the rows of the chosen goods should be listed");
        Assert.AreEqual(3, shown.RowCount, "The row count should count the matching rows");
        Assert.AreEqual(5, shown.Filter.TotalCount, "The total should count every row");
        Assert.IsTrue(shown.Filter.IsSet, "The view should say that the read was filtered");
        Assert.AreSequenceEqual([.. unfiltered.Islands], [.. shown.Islands], "The table of islands should not change");
        Assert.AreEqual(unfiltered.Figures, shown.Figures, "The figures of the region should not change");
    }

    /// <summary>
    /// Asserts that islands 1 and 3 chosen leave exactly them in the table of islands with unchanged figures.
    /// </summary>
    /// <param name="unfiltered">The view without a filter</param>
    /// <param name="shown">The view with the islands chosen</param>
    /// <param name="expectedRows">The expected rows</param>
    public static void AssertIslandsNarrowed(RegionFilterRowsSnapshot unfiltered, RegionFilterRowsSnapshot shown, string[] expectedRows)
    {
        string[] expectedIslands = [.. unfiltered.Islands.Where(line => line.StartsWith("2 ", StringComparison.Ordinal) == false)];

        Assert.AreSequenceEqual(expectedRows, [.. shown.Rows], "Only the rows that match every field should be listed");
        Assert.AreSequenceEqual(expectedIslands, [.. shown.Islands], "The table of islands should show the chosen islands with unchanged figures");
        Assert.AreEqual(unfiltered.Figures, shown.Figures, "The figures of the region should not change");
    }

    /// <summary>
    /// Asserts that every good and island with entries of <see cref="ManyValues"/> is offered with its number of rows.
    /// </summary>
    /// <param name="shown">The view</param>
    public static void AssertAllValuesOffered(RegionFilterRowsSnapshot shown)
    {
        var goods = shown.Filter.Options.Goods.ToDictionary(option => option.Key, option => option.RouteCount);
        string[] expectedIslands = [.. new[] { $"{Key(1)} Isle 1|Isle 1 x400", $"{Key(2)} Isle 2|Isle 2 x200" }.Order(StringComparer.Ordinal)];

        Assert.AreSequenceEqual([.. Enumerable.Range(1, 400)], [.. goods.Keys.Order()], "Every good should be offered once");
        Assert.AreSequenceEqual([.. Enumerable.Repeat(2, 200), .. Enumerable.Repeat(1, 200)], [.. goods.OrderBy(pair => pair.Key).Select(pair => pair.Value)], "Each good should count its rows of every island");
        Assert.AreSequenceEqual(expectedIslands, ByKey(shown.Filter.Options.Islands), "Every island with entries should be offered once with its number of rows");
        Assert.IsEmpty(shown.Filter.Options.Statuses, "Only the balance has a status filter");
    }

    /// <summary>
    /// Asserts that good 501 of <see cref="PastLimit"/> is found.
    /// </summary>
    /// <param name="shown">The view with the good chosen</param>
    public static void AssertRowPastLimitFound(RegionFilterRowsSnapshot shown)
    {
        string[] expected = [Row(Key(1), 501)];

        Assert.AreSequenceEqual(expected, [.. shown.Rows], "The row past the limit should be found");
        Assert.AreEqual(1, shown.RowCount, "The row count should count the matching rows");
        Assert.AreEqual(501, shown.Filter.TotalCount, "The total should count every row");
    }

    /// <summary>
    /// Asserts that island 1 of <see cref="MoreMatchesThanLimit"/> chosen shows the first 500 of its rows.
    /// </summary>
    /// <param name="shown">The view with the island chosen</param>
    public static void AssertMatchesCut(RegionFilterRowsSnapshot shown)
    {
        string[] expected = [.. Enumerable.Range(1, 500).Select(guid => Row(Key(1), guid))];

        Assert.AreSequenceEqual(expected, [.. shown.Rows], "The first 500 matching rows should be listed");
        Assert.AreEqual(501, shown.RowCount, "The row count should count every matching row");
        Assert.AreEqual(601, shown.Filter.TotalCount, "The total should count every row");
    }

    #endregion // Methods
}