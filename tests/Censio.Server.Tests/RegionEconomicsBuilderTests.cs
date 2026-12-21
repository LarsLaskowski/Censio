using System.Globalization;

using Censio.Contracts;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="RegionEconomicsBuilder" />, over hand-built regions and islands of a latest tick.
/// </summary>
[TestClass]
public sealed class RegionEconomicsBuilderTests
{
    #region Constants

    /// <summary>
    /// The name of the first island of most tests.
    /// </summary>
    private const string IsleA = "Isle A";

    /// <summary>
    /// The name of the second island of most tests.
    /// </summary>
    private const string IsleB = "Isle B";

    /// <summary>
    /// The text of a value that is not there, in the descriptions.
    /// </summary>
    private const string NoValue = "null";

    #endregion // Constants

    #region Methods

    /// <summary>
    /// An entry of product GUID 0 is no row and adds nothing to an island's or the region's sums.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionEconomicsBuilderBuildZeroProductGuidIsNotListedOrSummed()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(0, 90, 50f, 70, 3), Entry(7, 20, 30f, 7, 1)));

        // Act
        var economics = RegionEconomicsBuilder.Build(region, tick, null, null);

        // Assert
        Assert.AreSequenceEqual(["10/1/0 7"], DescribeKeys(economics), "No row of product GUID 0 should be listed");
        Assert.AreEqual(1, economics.RowCount, "The row count should not count product GUID 0");
        Assert.AreEqual("maintenance 20 income 30 profit 7", DescribeSums(economics.Islands.Single().Sums), "The island's sums should leave product GUID 0 out");
        Assert.AreEqual("maintenance 20 income 30 profit 7", DescribeSums(economics.Total), "The region's sums should leave product GUID 0 out");
    }

    /// <summary>
    /// Each island's maintenance, income and profit sums, and the region total's, are the sums over its first entries, the
    /// income summed in <see cref="double" /> from the raw floats: <c>30.4f + 0.1f</c> is <c>30.49999962…</c>, where a sum
    /// in <see cref="float" /> would give <c>30.5</c>; an island of the region without entries has no sums and an island of
    /// another region counts for nothing.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionEconomicsBuilderBuildSumsIslandsAndRegion()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB), Listed(10, 3, "Isle C"));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 20, 30.4f, 7, 1), Entry(8, 15, 0.1f, -30, 2)),
                                     TickIsland(10, 2, IsleB, Entry(7, 40, 2.5f, 100, 1)),
                                     TickIsland(10, 3, "Isle C"),
                                     TickIsland(20, 1, "Other", Entry(7, 1000, 1000f, 1000, 1)));

        // Act
        var economics = RegionEconomicsBuilder.Build(region, tick, null, null);

        // Assert
        // Computed once in a scratch run: 30.4f + 0.1f widened to double is 30.49999962002039, plus 2.5f is 32.99999962002039.
        string[] expected = ["10/1/0 Isle A maintenance 35 income 30.49999962 profit -23", "10/2/0 Isle B maintenance 40 income 2.5 profit 100"];

        Assert.AreSequenceEqual(expected, DescribeIslands(economics), "Each island with entries should carry the sums of its first entries, the income from the raw values");
        Assert.AreEqual("maintenance 75 income 32.99999962 profit 77", DescribeSums(economics.Total), "The region total should carry the sums over all islands of the region only");
        Assert.IsTrue(economics.HasValues, "A region with entries should have values");
        Assert.AreEqual(3, economics.RowCount, "Every first entry of the region's islands should be counted");
    }

    /// <summary>
    /// The profit of a row, of an island and of the region is the game's value, never income minus maintenance: an entry with
    /// profit <c>7</c>, income <c>30.4</c> and maintenance <c>20</c> carries <c>7</c>, not <c>10</c>, and one with income no
    /// value and profit <c>-12</c> carries <c>-12</c>; the region total is <c>-5</c>.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionEconomicsBuilderBuildProfitIsGameValueNotRecomputed()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 20, 30.4f, 7, 1)), TickIsland(10, 2, IsleB, Entry(8, 5, null, -12, 1)));

        // Act
        var economics = RegionEconomicsBuilder.Build(region, tick, null, null);

        // Assert
        Assert.AreEqual("7 profit 7|8 profit -12", string.Join('|', OrderByKey(economics.Rows).Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.ProductGuid} profit {row.Profit}"))), "Each row should carry the game's profit");
        Assert.AreEqual("10/1/0 profit 7|10/2/0 profit -12", string.Join('|', OrderIslands(economics.Islands).Select(island => string.Create(CultureInfo.InvariantCulture, $"{DescribeKey(island.Key)} profit {island.Sums.Profit}"))), "Each island's profit sum should be the sum of the game's profits");
        Assert.AreEqual(-5L, economics.Total.Profit, "The region's profit sum should be the sum of the game's profits");
    }

    /// <summary>
    /// The sums cover every row, also those beyond the 500 kept: of 501 rows, the one with the highest profit (<c>1000</c>,
    /// maintenance <c>1000</c>, income <c>1000</c>) is not kept but counts for the island and the region.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionEconomicsBuilderBuildSumsCountRowsBeyondCap()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, [Entry(1, 1000, 1000f, 1000, 1), .. Enumerable.Range(2, 500).Select(guid => Entry(guid, 1, 0.5f, -1, 1))]));

        // Act
        var economics = RegionEconomicsBuilder.Build(region, tick, null, null);

        // Assert
        Assert.IsEmpty(economics.Rows.Where(row => row.ProductGuid == 1).ToList(), "The row with the highest profit should not be kept, or the test would prove less");
        Assert.AreEqual("maintenance 1500 income 1250 profit 500", DescribeSums(economics.Islands.Single().Sums), "The island's sums should count the row beyond the 500 kept");
        Assert.AreEqual("maintenance 1500 income 1250 profit 500", DescribeSums(economics.Total), "The region's sums should count the row beyond the 500 kept");
    }

    /// <summary>
    /// Maintenance and profit are summed without overflow: three entries of <see cref="int.MaxValue" /> maintenance and
    /// <see cref="int.MinValue" /> profit give <c>6442450941</c> and <c>-6442450944</c>.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionEconomicsBuilderBuildSumsDoNotOverflow()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(1, int.MaxValue, null, int.MinValue, 1), Entry(2, int.MaxValue, null, int.MinValue, 1), Entry(3, int.MaxValue, null, int.MinValue, 1)));

        // Act
        var economics = RegionEconomicsBuilder.Build(region, tick, null, null);

        // Assert
        Assert.AreEqual("maintenance 6442450941 income null profit -6442450944", DescribeSums(economics.Islands.Single().Sums), "The island's sums should be summed in 64 bits");
        Assert.AreEqual("maintenance 6442450941 income null profit -6442450944", DescribeSums(economics.Total), "The region's sums should be summed in 64 bits");
    }

    /// <summary>
    /// An island that carries a good twice counts with its first entry only, in the rows and in the sums.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionEconomicsBuilderBuildCountsFirstEntryOnly()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 40, 12.5f, -27, 1), Entry(7, 100, 50f, 300, 3)));

        // Act
        var economics = RegionEconomicsBuilder.Build(region, tick, null, null);

        // Assert
        string[] expected = ["10/1/0 Isle A 7 Good 7|Ware 7 icon null maintenance 40 income 12.5 profit -27 buildings 1"];

        Assert.AreSequenceEqual(expected, DescribeRows(economics), "The row should carry the first entry's values only");
        Assert.AreEqual(1, economics.RowCount, "The good should be counted once");
        Assert.AreEqual("maintenance 40 income 12.5 profit -27", DescribeSums(economics.Islands.Single().Sums), "The island's sums should count the first entry only");
        Assert.AreEqual("maintenance 40 income 12.5 profit -27", DescribeSums(economics.Total), "The region's sums should count the first entry only");
    }

    /// <summary>
    /// An entry whose income is no value keeps no income in its row and adds nothing to the income sums; its maintenance and
    /// profit still count.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void RegionEconomicsBuilderBuildIncomeWithoutValueAddsNothing()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 3, 1.5f, -2, 0), Entry(8, 4, null, 6, 2)));

        // Act
        var economics = RegionEconomicsBuilder.Build(region, tick, null, null);

        // Assert
        string[] expected = ["10/1/0 Isle A 7 Good 7|Ware 7 icon null maintenance 3 income 1.5 profit -2 buildings 0", "10/1/0 Isle A 8 Good 8|Ware 8 icon null maintenance 4 income null profit 6 buildings 2"];

        Assert.AreSequenceEqual(expected, DescribeRows(economics), "The row without income should keep no income, the row with 0 buildings its values");
        Assert.AreEqual("maintenance 7 income 1.5 profit 4", DescribeSums(economics.Islands.Single().Sums), "The income without value should add nothing to the island's income, its maintenance and profit should count");
        Assert.AreEqual("maintenance 7 income 1.5 profit 4", DescribeSums(economics.Total), "The income without value should add nothing to the region's income, its maintenance and profit should count");
    }

    /// <summary>
    /// An island none of whose entries has an income has no income sum, while another island's income is summed; a region
    /// none of whose entries has one has no income sum.
    /// </summary>
    /// <param name="otherIncome">The income of the other island's entry, or <see langword="null" /></param>
    /// <param name="expectedTotal">The description of the region total</param>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(2.5f, "maintenance 5 income 2.5 profit 3")]
    [DataRow(null, "maintenance 5 income null profit 3")]
    public void RegionEconomicsBuilderBuildIncomeSumWithoutValuesIsNull(float? otherIncome, string expectedTotal)
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 1, null, 1, 1), Entry(8, 1, null, 1, 1)), TickIsland(10, 2, IsleB, Entry(7, 3, otherIncome, 1, 1)));

        // Act
        var economics = RegionEconomicsBuilder.Build(region, tick, null, null);

        // Assert
        var islands = OrderIslands(economics.Islands).ToList();

        Assert.IsNull(islands[0].Sums.Income, "An island without any income value should have no income sum");
        Assert.AreEqual((double?)otherIncome, islands[1].Sums.Income, $"The other island's income sum should be its only income, {otherIncome?.ToString(CultureInfo.InvariantCulture) ?? NoValue}");
        Assert.AreEqual(expectedTotal, DescribeSums(economics.Total), "The region total should sum the incomes that have a value, or have none");
    }

    /// <summary>
    /// Of more than 500 rows the view keeps 500, chosen by profit, the lowest first, then island key and product GUID, never
    /// by name, and counts all: the row of profit <c>-5</c> on island <c>10/2</c> is kept, the row of profit <c>5</c> on
    /// <c>10/1</c> dropped, and of the 600 rows of profit <c>0</c> those of <c>10/1</c> (named <c>Zeta</c>) and GUIDs 1 to
    /// 199 of <c>10/2</c> (named <c>Alpha</c>); by island name, or by the fallback good names (<c>Good 1</c>, <c>Good 10</c>,
    /// <c>Good 100</c>, …), others would be kept.
    /// </summary>
    [TestMethod]
    [TestCategory("AC5")]
    [TestCategory("AC9")]
    public void RegionEconomicsBuilderBuildKeepsFiveHundredRowsByProfitKeyAndGuid()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, "Zeta"), Listed(10, 2, "Alpha"));
        var tick = CreateTickIslands(TickIsland(10, 1, "Zeta", [.. Enumerable.Range(1, 300).Select(guid => Entry(guid, 1, 1f, 0, 1)), Entry(999, 1, 1f, 5, 1)]),
                                     TickIsland(10, 2, "Alpha", [.. Enumerable.Range(1, 300).Select(guid => Entry(guid, 1, 1f, 0, 1)), Entry(1000, 1, 1f, -5, 1)]));

        // Act
        var economics = RegionEconomicsBuilder.Build(region, tick, null, null);

        // Assert
        List<string> expected = [.. Enumerable.Range(1, 300).Select(guid => $"10/1/0 {guid}"), .. Enumerable.Range(1, 199).Select(guid => $"10/2/0 {guid}"), "10/2/0 1000"];

        Assert.AreSequenceEqual(expected, DescribeKeys(economics), "The kept rows should be chosen by profit, island key and GUID");
        Assert.HasCount(RegionEconomicsBuilder.MaxRows, economics.Rows, "The view should hold at most 500 rows");
        Assert.AreEqual(602, economics.RowCount, "The row count should name every row of the region");
        Assert.HasCount(2, economics.Islands, "The view should hold one set of sums per island");
    }

    /// <summary>
    /// Creates a region of one session from its listed islands, in key order.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <returns>The region</returns>
    private static RegionView CreateRegion(params IslandView[] islands)
    {
        var sessions = islands.Select(island => island.Key.SessionGuid).Distinct().Order().ToList();

        return new RegionView
               {
                   RegionGuid = sessions[0],
                   IsSession = true,
                   SessionGuids = sessions,
                   Name = new ShownName
                          {
                              English = "Latium",
                              German = "Latium DE"
                          },
                   Islands = islands,
                   Figures = null
               };
    }

    /// <summary>
    /// Creates a listed island of a region in area 0, without figures.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="islandId">The island ID</param>
    /// <param name="name">The name</param>
    /// <returns>The island</returns>
    private static IslandView Listed(int sessionGuid, byte islandId, string name)
    {
        return new IslandView
               {
                   Key = new IslandKey(sessionGuid, islandId, 0),
                   Name = name,
                   Figures = null
               };
    }

    /// <summary>
    /// Gives the islands of a tick by key.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <returns>The islands by key</returns>
    private static Dictionary<IslandKey, ContractTickIsland> CreateTickIslands(params ContractTickIsland[] islands)
    {
        return islands.ToDictionary(island => new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex));
    }

    /// <summary>
    /// Creates an island of a tick in area 0.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="islandId">The island ID</param>
    /// <param name="name">The name</param>
    /// <param name="entries">The entries</param>
    /// <returns>The island</returns>
    private static ContractTickIsland TickIsland(int sessionGuid, byte islandId, string name, params ContractTickEntry[] entries)
    {
        return new ContractTickIsland
               {
                   SessionGuid = sessionGuid,
                   IslandId = islandId,
                   AreaIndex = 0,
                   SessionId = 1,
                   Name = name,
                   Entries = entries
               };
    }

    /// <summary>
    /// Creates an entry with a maintenance, an income, a profit and a building count.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="maintenance">The maintenance</param>
    /// <param name="income">The income, or <see langword="null" /></param>
    /// <param name="profit">The profit</param>
    /// <param name="buildings">The building count</param>
    /// <returns>The entry</returns>
    private static ContractTickEntry Entry(int productGuid, int maintenance, float? income, int profit, int buildings)
    {
        return new ContractTickEntry
               {
                   ProductGuid = productGuid,
                   Generation = 1f,
                   Consumption = 1f,
                   Delta = 0f,
                   PerfectGeneration = 1f,
                   PerfectConsumption = 1f,
                   BuildingCount = buildings,
                   Maintenance = maintenance,
                   Income = income,
                   Profit = profit,
                   SummedProductivity = 1f,
                   AverageProductivity = 100f,
                   WorkforceAmounts = new Dictionary<int, int>(),
                   BuildingAmounts = new Dictionary<int, int>()
               };
    }

    /// <summary>
    /// Describes the rows of a view, ordered by island key and product GUID: key, island name, GUID, names, icon and figures.
    /// </summary>
    /// <param name="economics">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeRows(RegionEconomicsView economics)
    {
        return [.. OrderByKey(economics.Rows).Select(row => string.Create(CultureInfo.InvariantCulture, $"{DescribeKey(row.Island)} {row.IslandName} {row.ProductGuid} {row.Name.English}|{row.Name.German} icon {row.IconReference ?? NoValue} maintenance {row.Maintenance} income {row.Income?.ToString(CultureInfo.InvariantCulture) ?? NoValue} profit {row.Profit} buildings {row.Buildings}"))];
    }

    /// <summary>
    /// Describes the rows of a view by island key and product GUID, ordered by both.
    /// </summary>
    /// <param name="economics">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeKeys(RegionEconomicsView economics)
    {
        return [.. OrderByKey(economics.Rows).Select(row => string.Create(CultureInfo.InvariantCulture, $"{DescribeKey(row.Island)} {row.ProductGuid}"))];
    }

    /// <summary>
    /// Describes the islands of a view, ordered by key: key, name and sums.
    /// </summary>
    /// <param name="economics">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeIslands(RegionEconomicsView economics)
    {
        return [.. OrderIslands(economics.Islands).Select(island => $"{DescribeKey(island.Key)} {island.Name} {DescribeSums(island.Sums)}")];
    }

    /// <summary>
    /// Describes sums, the income rounded to eight decimals so that the order of the additions is not pinned.
    /// </summary>
    /// <param name="sums">The sums</param>
    /// <returns>The text</returns>
    private static string DescribeSums(EconomicsSums sums)
    {
        var income = sums.Income is { } value
                         ? Math.Round(value, 8, MidpointRounding.AwayFromZero).ToString("R", CultureInfo.InvariantCulture)
                         : NoValue;

        return string.Create(CultureInfo.InvariantCulture, $"maintenance {sums.Maintenance} income {income} profit {sums.Profit}");
    }

    /// <summary>
    /// Orders rows by island key and product GUID.
    /// </summary>
    /// <param name="rows">The rows</param>
    /// <returns>The ordered rows</returns>
    private static IEnumerable<EconomicsRow> OrderByKey(IEnumerable<EconomicsRow> rows)
    {
        return rows.OrderBy(row => row.Island.SessionGuid).ThenBy(row => row.Island.IslandId).ThenBy(row => row.Island.AreaIndex).ThenBy(row => row.ProductGuid);
    }

    /// <summary>
    /// Orders islands by key.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <returns>The ordered islands</returns>
    private static IEnumerable<EconomicsIsland> OrderIslands(IEnumerable<EconomicsIsland> islands)
    {
        return islands.OrderBy(island => island.Key.SessionGuid).ThenBy(island => island.Key.IslandId).ThenBy(island => island.Key.AreaIndex);
    }

    /// <summary>
    /// Describes an island key as <c>session/island/area</c>.
    /// </summary>
    /// <param name="key">The key</param>
    /// <returns>The text</returns>
    private static string DescribeKey(IslandKey key)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{key.SessionGuid}/{key.IslandId}/{key.AreaIndex}");
    }

    #endregion // Methods
}