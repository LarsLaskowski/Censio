using System.Globalization;

using Censio.Contracts;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="RegionBalanceBuilder" />, over hand-built regions and islands of a latest tick.
/// </summary>
[TestClass]
public sealed class RegionBalanceBuilderTests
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
    /// The region's production, consumption and delta of a good are the sums of the islands' raw values widened to
    /// <see cref="double" />, each island counting with its first entry of the good only (a second entry adds nothing and
    /// decides no cell); the sums are kept raw, not rounded.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionBalanceBuilderBuildSumsRawValuesOfFirstEntries()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 0.1f, 0.2f, -0.1f), Entry(7, 100f, 100f, 50f)),
                                     TickIsland(10, 2, IsleB, Entry(7, 0.2f, 0.5f, 0.3f)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        // Computed once in a scratch run: the floats 0.1 and 0.2 widened to double sum to 0.30000000447034836 (their float
        // sum would be 0.30000001192092896), 0.2 and 0.5 to 0.7000000029802322, -0.1 and 0.3 to 0.20000001043081284.
        string[] expected = ["7 Coverable production 0.30000000447034836 consumption 0.7000000029802322 delta 0.20000001043081284 deficits [1] Isle A (-0.1) surpluses [1] Isle B (0.3)"];

        Assert.AreSequenceEqual(expected, DescribeRows(balance), "The row should carry the raw sums of the islands' first entries, and the cells their first entries' deltas");
        Assert.AreEqual(1, balance.RowCount, "The good should be counted once");
    }

    /// <summary>
    /// An entry of product GUID 0 is no good: it is no row and adds nothing to a region sum or a cell, though its delta is
    /// not zero.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionBalanceBuilderBuildZeroProductGuidIsNotListed()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(0, 5f, 9f, -4f), Entry(7, 1f, 2f, -1f)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        string[] expected = ["7 Deficit production 1 consumption 2 delta -1 deficits [1] Isle A (-1) surpluses [0] "];

        Assert.AreSequenceEqual(expected, DescribeRows(balance), "The balance should list no row of product GUID 0");
        Assert.AreEqual(1, balance.RowCount, "The row count should not count product GUID 0");
    }

    /// <summary>
    /// A region whose islands carry only entries of product GUID 0 has no values.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionBalanceBuilderBuildOnlyZeroProductGuidHasNoValues()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(0, 5f, 9f, -4f)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        Assert.IsFalse(balance.HasValues, "A region with only entries of product GUID 0 should have no values");
        Assert.IsEmpty(balance.Rows, "No row should be listed for product GUID 0");
    }

    /// <summary>
    /// A good no island is in deficit or in surplus for is listed when its raw region delta rounds to a value that is not
    /// zero: three islands at <c>-0.004</c> sum to <c>-0.012</c>, shown <c>-0.01</c>, and the row has no island in either cell.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionBalanceBuilderBuildListsGoodWhoseRoundedRegionDeltaIsNotZero()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB), Listed(10, 3, "Isle C"));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 1f, 1f, -0.004f)),
                                     TickIsland(10, 2, IsleB, Entry(7, 1f, 1f, -0.004f)),
                                     TickIsland(10, 3, "Isle C", Entry(7, 1f, 1f, -0.004f)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        // Computed once in a scratch run: three floats -0.004 widened to double sum to -0.012000000569969416, rounded -0.01.
        string[] expected = ["7 Deficit production 3 consumption 3 delta -0.012000000569969416 deficits [0]  surpluses [0] "];

        Assert.AreSequenceEqual(expected, DescribeRows(balance), "The good should be listed as a deficit with no island in either cell");
        Assert.AreEqual("-0.01", PageFormat.Delta(balance.Rows.Single().Delta, UiLanguage.English), "The region delta should show as -0.01");
    }

    /// <summary>
    /// A good with no island in deficit or in surplus and a region delta that rounds to zero is not listed: islands at
    /// <c>+0.004</c> and <c>-0.004</c>, and islands at <c>0</c>.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionBalanceBuilderBuildLeavesBalancedGoodOut()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(1, 1f, 1f, 0.004f), Entry(2, 1f, 1f, 0f), Entry(4, 1f, 2f, -1f)),
                                     TickIsland(10, 2, IsleB, Entry(1, 1f, 1f, -0.004f), Entry(2, 1f, 1f, 0f)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        Assert.AreSequenceEqual([4], [.. balance.Rows.Select(row => row.ProductGuid)], "Only the good in deficit should be listed");
        Assert.AreEqual(1, balance.RowCount, "The balanced goods should not be counted");
        Assert.IsTrue(balance.HasValues, "The region's islands have values");
    }

    /// <summary>
    /// A good whose islands carry production or consumption but no delta on any island has no region delta and is not
    /// listed; when it is the region's only good, the region has values but no rows (E3).
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionBalanceBuilderBuildGoodWithoutDeltaIsNotListed()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(8, 3f, 2f, null)),
                                     TickIsland(10, 2, IsleB, Entry(8, null, 1f, null)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        Assert.IsTrue(balance.HasValues, "The region's islands have entries");
        Assert.IsEmpty(balance.Rows, "A good without a delta on any island should not be listed");
        Assert.AreEqual(0, balance.RowCount, "A good without a delta on any island should not be counted");
    }

    /// <summary>
    /// A value no island carries is no value of the region, and a value only some islands carry is the sum of those.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionBalanceBuilderBuildValueNoIslandCarriesIsNull()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, null, 2f, -1f)),
                                     TickIsland(10, 2, IsleB, Entry(7, null, null, null)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        string[] expected = [$"7 Deficit production {NoValue} consumption 2 delta -1 deficits [1] Isle A (-1) surpluses [0] "];

        Assert.AreSequenceEqual(expected, DescribeRows(balance), "A value no island carries should be null, the others the sum of the islands that carry them");
    }

    /// <summary>
    /// An island the latest tick lacks, an island the tick carries without entries, and an island of another region add
    /// nothing; the view carries the region it was built for.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionBalanceBuilderBuildIslandWithoutValuesAddsNothing()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB), Listed(10, 3, "Isle C"));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(1, 1f, 2f, -1f)),
                                     TickIsland(10, 2, IsleB),
                                     TickIsland(20, 1, "Isle X", Entry(1, 5f, 0f, 5f), Entry(2, 3f, 0f, 3f)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        string[] expected = ["1 Deficit production 1 consumption 2 delta -1 deficits [1] Isle A (-1) surpluses [0] "];

        Assert.AreSequenceEqual(expected, DescribeRows(balance), "Only the island of the region with entries should add to the rows");
        Assert.IsTrue(balance.HasValues, "An island of the region has entries");
        Assert.AreSame(region, balance.Region, "The view should carry the region it was built for");
    }

    /// <summary>
    /// A region none of whose islands has entries in the latest tick has no values and no rows, even when an island of
    /// another region has entries.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionBalanceBuilderBuildRegionWithoutValuesHasNoValues()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA), TickIsland(20, 1, "Isle X", Entry(1, 5f, 0f, 5f)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        Assert.IsFalse(balance.HasValues, "No island of the region has entries");
        Assert.IsEmpty(balance.Rows, "A region without values should have no rows");
        Assert.AreEqual(0, balance.RowCount, "A region without values should count no goods");
    }

    /// <summary>
    /// The status is <c>Deficit</c> when the rounded region delta is below zero, else <c>Coverable</c> when an island is in
    /// deficit, else <c>Surplus</c>: S2, S3, S4, a region delta of exactly zero, three islands at <c>+0.004</c>, and E10's
    /// islands at <c>-1.004</c> and <c>+0.996</c>, whose rounded island deltas would cancel but whose raw sum is <c>-0.008</c>.
    /// </summary>
    /// <param name="deltas">The deltas of the good on the islands</param>
    /// <param name="expectedStatus">The expected status</param>
    /// <param name="expectedDelta">The expected shown region delta</param>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(new[] { -2f, 3f }, BalanceStatus.Coverable, "+1.00")]
    [DataRow(new[] { -3f, 1f }, BalanceStatus.Deficit, "-2.00")]
    [DataRow(new[] { 0f, 1f }, BalanceStatus.Surplus, "+1.00")]
    [DataRow(new[] { -1f, 1f }, BalanceStatus.Coverable, "0.00")]
    [DataRow(new[] { 0.004f, 0.004f, 0.004f }, BalanceStatus.Surplus, "+0.01")]
    [DataRow(new[] { -1.004f, 0.996f }, BalanceStatus.Deficit, "-0.01")]
    public void RegionBalanceBuilderBuildStatusFollowsRoundedRegionDelta(float[] deltas, BalanceStatus expectedStatus, string expectedDelta)
    {
        // Arrange
        var (region, tick) = CreateGoodOverIslands(deltas);

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        var row = balance.Rows.Single();

        Assert.AreEqual(expectedStatus, row.Status, $"The deltas {string.Join(", ", deltas.Select(delta => delta.ToString(CultureInfo.InvariantCulture)))} should give the status {expectedStatus}");
        Assert.AreEqual(expectedDelta, PageFormat.Delta(row.Delta, UiLanguage.English), "The region delta should be the raw sum, rounded once");
    }

    /// <summary>
    /// The islands of a cell are ordered by their rounded delta, the most negative first under deficit and the largest first
    /// under surplus, then by island key: of two islands whose deltas round alike the smaller key comes first, whatever
    /// their raw deltas.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionBalanceBuilderBuildOrdersIslandCellsByDeltaThenKey()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, "Isle 1"), Listed(10, 2, "Isle 2"), Listed(10, 3, "Isle 3"), Listed(10, 4, "Isle 4"), Listed(10, 5, "Isle 5"), Listed(20, 1, "Isle 6"));
        var tick = CreateTickIslands(TickIsland(10, 1, "Isle 1", Entry(7, 1f, 1f, -1.001f)),
                                     TickIsland(10, 2, "Isle 2", Entry(7, 1f, 1f, -2f)),
                                     TickIsland(10, 3, "Isle 3", Entry(7, 1f, 1f, -1.004f)),
                                     TickIsland(10, 4, "Isle 4", Entry(7, 1f, 1f, 3f)),
                                     TickIsland(10, 5, "Isle 5", Entry(7, 1f, 1f, 1.001f)),
                                     TickIsland(20, 1, "Isle 6", Entry(7, 1f, 1f, 1.004f)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        var row = balance.Rows.Single();

        Assert.AreSequenceEqual(["10/2/0 Isle 2 (-2)", "10/1/0 Isle 1 (-1.001)", "10/3/0 Isle 3 (-1.004)"], DescribeCell(row.Deficits), "The islands in deficit should be ordered by rounded delta, most negative first, then by key");
        Assert.AreSequenceEqual(["10/4/0 Isle 4 (3)", "10/5/0 Isle 5 (1.001)", "20/1/0 Isle 6 (1.004)"], DescribeCell(row.Surpluses), "The islands in surplus should be ordered by rounded delta, largest first, then by key");
        Assert.AreEqual(3, row.DeficitCount, "Every island in deficit should be counted");
        Assert.AreEqual(3, row.SurplusCount, "Every island in surplus should be counted");
    }

    /// <summary>
    /// A cell keeps the first ten islands in its order and counts all: of twelve islands in deficit (<c>-1</c> to <c>-12</c>)
    /// the ten most negative, of eleven in surplus (<c>+1</c> to <c>+11</c>) the ten largest.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    [TestCategory("AC8")]
    public void RegionBalanceBuilderBuildKeepsTenIslandsPerCellWithCount()
    {
        // Arrange
        float[] deltas = [-1f, -2f, -3f, -4f, -5f, -6f, -7f, -8f, -9f, -10f, -11f, -12f, 1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9f, 10f, 11f];
        var (region, tick) = CreateGoodOverIslands(deltas);

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        var row = balance.Rows.Single();
        string[] expectedDeficits = ["10/12/0 Isle 12 (-12)", "10/11/0 Isle 11 (-11)", "10/10/0 Isle 10 (-10)", "10/9/0 Isle 9 (-9)", "10/8/0 Isle 8 (-8)", "10/7/0 Isle 7 (-7)", "10/6/0 Isle 6 (-6)", "10/5/0 Isle 5 (-5)", "10/4/0 Isle 4 (-4)", "10/3/0 Isle 3 (-3)"];
        string[] expectedSurpluses = ["10/23/0 Isle 23 (11)", "10/22/0 Isle 22 (10)", "10/21/0 Isle 21 (9)", "10/20/0 Isle 20 (8)", "10/19/0 Isle 19 (7)", "10/18/0 Isle 18 (6)", "10/17/0 Isle 17 (5)", "10/16/0 Isle 16 (4)", "10/15/0 Isle 15 (3)", "10/14/0 Isle 14 (2)"];

        Assert.AreSequenceEqual(expectedDeficits, DescribeCell(row.Deficits), "The cell should keep the ten most negative islands in deficit");
        Assert.AreSequenceEqual(expectedSurpluses, DescribeCell(row.Surpluses), "The cell should keep the ten largest islands in surplus");
        Assert.AreEqual(12, row.DeficitCount, "Every island in deficit should be counted");
        Assert.AreEqual(11, row.SurplusCount, "Every island in surplus should be counted");
    }

    /// <summary>
    /// Of more than 500 listed goods the view keeps 500, chosen by status, rounded region delta and product GUID, not by
    /// name, and counts all: two deficits, a coverable good and a surplus of <c>+5</c> with large GUIDs are kept, and of the
    /// 500 surpluses of <c>+1</c> (GUIDs 1 to 500) those with GUIDs 1 to 496; by the fallback names (<c>Good 1</c>,
    /// <c>Good 10</c>, <c>Good 100</c>, …) others would be kept.
    /// </summary>
    [TestMethod]
    [TestCategory("AC5")]
    [TestCategory("AC8")]
    public void RegionBalanceBuilderBuildKeepsFiveHundredRowsByStatusDeltaAndGuid()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB));
        ContractTickEntry[] special = [Entry(3000, 1f, 1f, 5f), Entry(1000, 1f, 1f, -2f), Entry(1001, 1f, 1f, -1f), Entry(2000, 1f, 1f, -1f)];
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, [.. Enumerable.Range(1, 500).Select(guid => Entry(guid, 1f, 1f, 1f)), .. special]),
                                     TickIsland(10, 2, IsleB, Entry(2000, 1f, 1f, 2f)));

        // Act
        var balance = RegionBalanceBuilder.Build(region, tick, null, null);

        // Assert
        int[] expected = [.. Enumerable.Range(1, 496), 1000, 1001, 2000, 3000];

        Assert.AreSequenceEqual(expected, [.. balance.Rows.Select(row => row.ProductGuid).Order()], "The kept rows should be chosen by status, rounded region delta and GUID");
        Assert.AreEqual(504, balance.RowCount, "The row count should name every listed good");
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
    /// Creates a region whose islands <c>10/1/0</c>, <c>10/2/0</c>, … (named <c>Isle 1</c>, <c>Isle 2</c>, …) carry good 7
    /// with the given deltas, and the islands of the tick.
    /// </summary>
    /// <param name="deltas">The deltas, one per island</param>
    /// <returns>The region and the islands of the tick</returns>
    private static (RegionView Region, Dictionary<IslandKey, ContractTickIsland> Tick) CreateGoodOverIslands(float[] deltas)
    {
        var tickIslands = deltas.Select((delta, index) => TickIsland(10, (byte)(index + 1), $"Isle {index + 1}", Entry(7, 1f, 1f, delta))).ToArray();
        var region = CreateRegion([.. tickIslands.Select(island => Listed(island.SessionGuid, island.IslandId, island.Name))]);

        return (region, CreateTickIslands(tickIslands));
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
    /// Creates an entry with a production, a consumption and a delta.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="production">The production, or <see langword="null" /></param>
    /// <param name="consumption">The consumption, or <see langword="null" /></param>
    /// <param name="delta">The delta, or <see langword="null" /></param>
    /// <returns>The entry</returns>
    private static ContractTickEntry Entry(int productGuid, float? production, float? consumption, float? delta)
    {
        return new ContractTickEntry
               {
                   ProductGuid = productGuid,
                   Generation = production,
                   Consumption = consumption,
                   Delta = delta,
                   PerfectGeneration = 1.75f,
                   PerfectConsumption = 2.25f,
                   BuildingCount = 1,
                   Maintenance = 40,
                   Income = 12.5f,
                   Profit = -27,
                   SummedProductivity = 2.5f,
                   AverageProductivity = 87.4f,
                   WorkforceAmounts = new Dictionary<int, int>(),
                   BuildingAmounts = new Dictionary<int, int>()
               };
    }

    /// <summary>
    /// Describes the rows of a balance, ordered by product GUID: GUID, status, raw sums and both cells with their counts.
    /// </summary>
    /// <param name="balance">The balance</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeRows(RegionBalanceView balance)
    {
        return [.. balance.Rows.OrderBy(row => row.ProductGuid).Select(row => $"{row.ProductGuid} {row.Status} production {DescribeValue(row.Production)} consumption {DescribeValue(row.Consumption)} delta {DescribeValue(row.Delta)} deficits [{row.DeficitCount}] {DescribeNames(row.Deficits)} surpluses [{row.SurplusCount}] {DescribeNames(row.Surpluses)}")];
    }

    /// <summary>
    /// Describes the islands of a cell by name and raw delta, in their order.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <returns>The text</returns>
    private static string DescribeNames(IReadOnlyList<BalanceIsland> islands)
    {
        return string.Join(", ", islands.Select(island => $"{island.Name} ({island.Delta.ToString(CultureInfo.InvariantCulture)})"));
    }

    /// <summary>
    /// Describes the islands of a cell by key, name and raw delta, in their order.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeCell(IReadOnlyList<BalanceIsland> islands)
    {
        return [.. islands.Select(island => $"{island.Key.SessionGuid}/{island.Key.IslandId}/{island.Key.AreaIndex} {island.Name} ({island.Delta.ToString(CultureInfo.InvariantCulture)})")];
    }

    /// <summary>
    /// Describes a raw sum in its shortest round-trip form.
    /// </summary>
    /// <param name="value">The value, or <see langword="null" /></param>
    /// <returns>The text</returns>
    private static string DescribeValue(double? value)
    {
        return value?.ToString(CultureInfo.InvariantCulture) ?? NoValue;
    }

    #endregion // Methods
}