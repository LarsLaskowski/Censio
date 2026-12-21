using System.Globalization;

using Censio.Contracts;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="RegionEfficiencyBuilder" />, over hand-built regions and islands of a latest tick.
/// </summary>
[TestClass]
public sealed class RegionEfficiencyBuilderTests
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

    /// <summary>
    /// The largest difference allowed between a raw figure and its value computed in a scratch run, so that the tests do not
    /// pin the order of the multiplication and the division.
    /// </summary>
    private const double Tolerance = 1e-9;

    #endregion // Constants

    #region Methods

    /// <summary>
    /// The efficiency of a row is 100 × generation / perfect generation computed in <see cref="double" /> from the raw floats
    /// and kept raw; it is rounded once when shown, midpoint away from zero: <c>0.004 / 0.006</c> shows <c>67%</c>, where the
    /// production values rounded to two decimals first would give <c>0%</c>, and <c>62.5</c> shows <c>63%</c>.
    /// </summary>
    /// <param name="generation">The generation</param>
    /// <param name="perfectGeneration">The perfect generation</param>
    /// <param name="expectedRaw">The raw efficiency, computed once in a scratch run from the floats widened to double</param>
    /// <param name="expectedText">The shown efficiency</param>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(1.5f, 1.75f, 85.71428571428571, "86%")]
    [DataRow(0.004f, 0.006f, 66.6666692536738, "67%")]
    [DataRow(0.625f, 1f, 62.5, "63%")]
    public void RegionEfficiencyBuilderBuildRatioFromRawValuesRoundedOnce(float generation, float perfectGeneration, double expectedRaw, string expectedText)
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, generation, perfectGeneration, 1, 1f)));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        var row = efficiency.Rows.Single();
        var raw = row.Efficiency ?? throw new AssertFailedException("The row should carry an efficiency");

        Assert.AreEqual(expectedRaw, raw, Tolerance, "The efficiency should be computed in double from the raw values and kept raw");
        Assert.AreEqual(expectedText, PageFormat.Percent(row.Efficiency, UiLanguage.English), "The efficiency should be rounded once to a whole percent, midpoint away from zero");
    }

    /// <summary>
    /// A ratio that rounds to negative zero (<c>-0.1</c>) sorts as <c>0</c>: of 501 rows, 500 at exactly <c>0%</c> (GUIDs 1 to
    /// 500) and the negative one with GUID 501, the 500 kept are GUIDs 1 to 500, decided by the GUID after the tie, not by the
    /// raw ratio.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void RegionEfficiencyBuilderBuildNegativeZeroRatioSortsAsZero()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, [.. Enumerable.Range(1, 500).Select(guid => Entry(guid, 0f, 1f, 1, 1f)), Entry(501, -0.001f, 1f, 1, 1f)]));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        Assert.AreSequenceEqual(Enumerable.Range(1, 500).ToList(), [.. efficiency.Rows.Select(row => row.ProductGuid).Order()], "A ratio rounding to negative zero should tie with zero and be decided by the GUID");
        Assert.AreEqual(501, efficiency.RowCount, "Every row should be counted");
    }

    /// <summary>
    /// A perfect generation of <c>0</c>, <c>-0</c>, below <c>0</c> or no value, or a generation that is no value, gives no
    /// efficiency without dividing by zero; the row still shows its values.
    /// </summary>
    /// <param name="generation">The generation, or <see langword="null" /></param>
    /// <param name="perfectGeneration">The perfect generation, or <see langword="null" /></param>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(1f, 0f)]
    [DataRow(1f, -0f)]
    [DataRow(1f, -1f)]
    [DataRow(1f, null)]
    [DataRow(null, 1f)]
    public void RegionEfficiencyBuilderBuildRatioWithoutPositivePerfectGenerationIsNull(float? generation, float? perfectGeneration)
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, generation, perfectGeneration, 0, 0f)));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        var row = efficiency.Rows.Single();

        Assert.IsNull(row.Efficiency, $"Generation {DescribeValue(generation)} over perfect generation {DescribeValue(perfectGeneration)} should give no efficiency");
        Assert.AreEqual(generation, row.Production, "The row should still show its generation");
        Assert.AreEqual(perfectGeneration, row.PerfectProduction, "The row should still show its perfect generation");
        Assert.AreEqual(1, efficiency.RowCount, "The row should be counted");
    }

    /// <summary>
    /// A generation above the perfect generation gives an efficiency above 100 %, not capped: <c>2.24 / 2</c> shows
    /// <c>112%</c>.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void RegionEfficiencyBuilderBuildRatioAboveHundredIsNotCapped()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 2.24f, 2f, 1, 1f)));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        var row = efficiency.Rows.Single();
        var raw = row.Efficiency ?? throw new AssertFailedException("The row should carry an efficiency");

        // Computed once in a scratch run: 100 × 2.24f / 2f in double is 112.00000047683716.
        Assert.AreEqual(112.00000047683716, raw, Tolerance, "The efficiency above 100 % should not be capped");
        Assert.AreEqual("112%", PageFormat.Percent(row.Efficiency, UiLanguage.English), "The efficiency should show above 100 %");
    }

    /// <summary>
    /// A tiny perfect generation (<see cref="float.Epsilon" />) under the largest generation (<see cref="float.MaxValue" />)
    /// gives a finite efficiency, computed in double, that sorts among the rows with a value and before the rows without: of
    /// 501 rows, 499 at <c>100%</c>, the tiny one and one without efficiency, the 500 kept hold the tiny one and drop the row
    /// without efficiency.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void RegionEfficiencyBuilderBuildTinyPerfectGenerationGivesFiniteRatioSortedLastOfValues()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, [Entry(1000, 1f, 0f, 0, 0f), Entry(1, float.MaxValue, float.Epsilon, 1, 1f), .. Enumerable.Range(2, 499).Select(guid => Entry(guid, 1f, 1f, 1, 1f))]));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        var tiny = efficiency.Rows.Single(row => row.ProductGuid == 1).Efficiency ?? throw new AssertFailedException("The tiny row should carry an efficiency");

        // Computed once in a scratch run: 100 × 3.4028234663852886E+38 / 1.401298464324817E-45 in double.
        Assert.AreEqual(2.4283359705420498E+85, tiny, 1E+70, "The efficiency of a tiny perfect generation should be the finite double ratio, never capped or infinite");
        Assert.AreSequenceEqual(Enumerable.Range(1, 500).ToList(), [.. efficiency.Rows.Select(row => row.ProductGuid).Order()], "The very large ratio should sort before the row without efficiency");
        Assert.AreEqual(501, efficiency.RowCount, "Every row should be counted");
    }

    /// <summary>
    /// An entry of product GUID 0 is no row and weighs in no island or region productivity: 1 summed over 2 buildings is
    /// 50 %, where the entry (2 summed over 2 buildings) would make it 75 %.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionEfficiencyBuilderBuildZeroProductGuidIsNotListedOrWeighted()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(0, 1f, 1f, 2, 2f), Entry(1, 1f, 1f, 2, 1f)));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        Assert.AreSequenceEqual([1], [.. efficiency.Rows.Select(row => row.ProductGuid)], "No row of product GUID 0 should be listed");
        Assert.AreEqual(1, efficiency.RowCount, "The row count should not count product GUID 0");
        Assert.AreEqual(50d, efficiency.Islands.Single().Productivity ?? double.NaN, Tolerance, "The island's productivity should leave product GUID 0 out");
        Assert.AreEqual(50d, efficiency.Productivity ?? double.NaN, Tolerance, "The region's productivity should leave product GUID 0 out");
    }

    /// <summary>
    /// An island's productivity is 100 × the sum of its rows' summed productivity over the sum of their building counts, not the
    /// mean of the rows' averages: 3 buildings at a summed <c>2.7</c> and 1 at <c>0.5</c> give <c>80%</c>, not <c>70%</c>.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionEfficiencyBuilderBuildIslandProductivityWeightsByBuildings()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 1f, 1f, 3, 2.7f), Entry(8, 1f, 1f, 1, 0.5f)));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        var island = efficiency.Islands.Single();

        // Computed once in a scratch run: 100 × (2.7f + 0.5f widened to double) / 4 is 80.0000011920929.
        Assert.AreEqual("10/1/0 Isle A", $"{DescribeKey(island.Key)} {island.Name}", "The island should be named by the region's island list");
        Assert.AreEqual(80.0000011920929, island.Productivity ?? double.NaN, Tolerance, "The island's productivity should weight its rows by their building counts");
        Assert.AreEqual("80%", PageFormat.Percent(island.Productivity, UiLanguage.English), "The island's productivity should be rounded once after summing");
    }

    /// <summary>
    /// The region's productivity is 100 × the sum of summed productivity over the sum of building counts of all its islands'
    /// rows, not the mean of the islands: 3 buildings at <c>2.7</c> on one island and 1 at <c>0.1</c> on the other give
    /// <c>70%</c>, not <c>50%</c>.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionEfficiencyBuilderBuildRegionProductivityOverAllIslands()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA), Listed(10, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 1f, 1f, 3, 2.7f)), TickIsland(10, 2, IsleB, Entry(7, 1f, 1f, 1, 0.1f)));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        // Computed once in a scratch run: 100 × (2.7f + 0.1f widened to double) / 4 is 70.0000012293458.
        Assert.AreEqual(70.0000012293458, efficiency.Productivity ?? double.NaN, Tolerance, "The region's productivity should weight all its rows by their building counts");
        Assert.HasCount(2, efficiency.Islands, "The view should hold one figure per island with entries");
    }

    /// <summary>
    /// A row whose summed productivity is no value adds neither its summed productivity nor its building count to the island's
    /// and the region's productivity, and still shows: 5 buildings without a summed value and 1 at <c>0.9</c> give <c>90%</c>.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionEfficiencyBuilderBuildProductivitySkipsEntryWithoutSummed()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 1f, 1f, 5, null), Entry(8, 1f, 1f, 1, 0.9f)));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        // Computed once in a scratch run: 100 × 0.9f widened to double is 89.99999761581421.
        Assert.AreEqual(89.99999761581421, efficiency.Islands.Single().Productivity ?? double.NaN, Tolerance, "The row without a summed value should not count for the island");
        Assert.AreEqual(89.99999761581421, efficiency.Productivity ?? double.NaN, Tolerance, "The row without a summed value should not count for the region");
        Assert.HasCount(2, efficiency.Rows, "The row without a summed value should still show");
    }

    /// <summary>
    /// An island and a region whose rows sum to 0 buildings or fewer have no productivity: no buildings, a negative count, and
    /// counts that cancel.
    /// </summary>
    /// <param name="buildings">The building counts of the rows</param>
    /// <param name="summed">The summed productivity of the rows</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(new[] { 0 }, new[] { 0f })]
    [DataRow(new[] { -1 }, new[] { 0.5f })]
    [DataRow(new[] { 2, -2 }, new[] { 1f, 1f })]
    public void RegionEfficiencyBuilderBuildProductivityWithoutBuildingsIsNull(int[] buildings, float[] summed)
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, [.. buildings.Select((count, index) => Entry(index + 1, 1f, 1f, count, summed[index]))]));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        var island = efficiency.Islands.Single();

        Assert.IsNull(island.Productivity, $"The building counts {string.Join(", ", buildings)} should give the island no productivity");
        Assert.IsNull(efficiency.Productivity, $"The building counts {string.Join(", ", buildings)} should give the region no productivity");
    }

    /// <summary>
    /// An island that carries a good twice counts with its first entry only, in the rows and in the productivity: the row
    /// shows the first entry's values and the island's productivity is the first entry's <c>50%</c>.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionEfficiencyBuilderBuildCountsFirstEntryOnly()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 1f, 2f, 1, 0.5f), Entry(7, 2f, 2f, 3, 3f)));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        string[] expected = ["10/1/0 Isle A 7 Good 7|Ware 7 icon null production 1 perfect 2 efficiency 50 productivity 87.4 buildings 1"];

        Assert.AreSequenceEqual(expected, DescribeRows(efficiency), "The row should carry the first entry's values only");
        Assert.AreEqual(1, efficiency.RowCount, "The good should be counted once");
        Assert.AreEqual(50d, efficiency.Islands.Single().Productivity ?? double.NaN, Tolerance, "The productivity should count the first entry only");
    }

    /// <summary>
    /// The productivity covers every row, also those beyond the 500 kept: 500 rows at <c>50%</c> efficiency with 1 building
    /// at a summed <c>1</c> each, and a row without efficiency with 500 buildings at a summed <c>0</c>, which is not kept, give
    /// <c>50%</c>, where the kept rows alone would give <c>100%</c>.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionEfficiencyBuilderBuildProductivityCountsRowsBeyondCap()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, [Entry(1, 1f, 0f, 500, 0f), .. Enumerable.Range(2, 500).Select(guid => Entry(guid, 1f, 2f, 1, 1f))]));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        Assert.IsEmpty(efficiency.Rows.Where(row => row.ProductGuid == 1).ToList(), "The row without efficiency should not be kept, or the test would prove less");
        Assert.AreEqual(50d, efficiency.Islands.Single().Productivity ?? double.NaN, Tolerance, "The island's productivity should count the row beyond the 500 kept");
        Assert.AreEqual(50d, efficiency.Productivity ?? double.NaN, Tolerance, "The region's productivity should count the row beyond the 500 kept");
    }

    /// <summary>
    /// Building counts whose sum exceeds <see cref="int.MaxValue" /> are summed without overflow: two rows of
    /// <see cref="int.MaxValue" /> buildings at a summed <c>2147483648</c> each give a productivity just above <c>100%</c>.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionEfficiencyBuilderBuildBuildingSumDoesNotOverflow()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(7, 1f, 1f, int.MaxValue, 2147483648f), Entry(8, 1f, 1f, int.MaxValue, 2147483648f)));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        // Computed once in a scratch run: 100 × 4294967296 / 4294967294 is 100.00000004656613.
        Assert.AreEqual(100.00000004656613, efficiency.Islands.Single().Productivity ?? double.NaN, Tolerance, "The building counts should be summed in 64 bits");
        Assert.AreEqual(100.00000004656613, efficiency.Productivity ?? double.NaN, Tolerance, "The region's building counts should be summed in 64 bits");
    }

    /// <summary>
    /// Of more than 500 rows the view keeps 500, chosen by efficiency (none last), rounded once, then island key and product
    /// GUID, never by name, and counts all: the row at <c>10%</c> on island <c>10/2</c> is kept, the row without efficiency on
    /// <c>10/1</c> dropped, and of the 600 rows at <c>50%</c> those of <c>10/1</c> (named <c>Zeta</c>) and GUIDs 1 to 199 of
    /// <c>10/2</c> (named <c>Alpha</c>); by island name, or by the fallback good names (<c>Good 1</c>, <c>Good 10</c>,
    /// <c>Good 100</c>, …), others would be kept.
    /// </summary>
    [TestMethod]
    [TestCategory("AC5")]
    [TestCategory("AC9")]
    public void RegionEfficiencyBuilderBuildKeepsFiveHundredRowsByRatioKeyAndGuid()
    {
        // Arrange
        var region = CreateRegion(Listed(10, 1, "Zeta"), Listed(10, 2, "Alpha"));
        var tick = CreateTickIslands(TickIsland(10, 1, "Zeta", [.. Enumerable.Range(1, 300).Select(guid => Entry(guid, 1f, 2f, 1, 1f)), Entry(999, 1f, 0f, 0, 0f)]),
                                     TickIsland(10, 2, "Alpha", [.. Enumerable.Range(1, 300).Select(guid => Entry(guid, 1f, 2f, 1, 1f)), Entry(1000, 1f, 10f, 1, 1f)]));

        // Act
        var efficiency = RegionEfficiencyBuilder.Build(region, tick, null, null);

        // Assert
        List<string> expected = [.. Enumerable.Range(1, 300).Select(guid => $"10/1/0 {guid}"), .. Enumerable.Range(1, 199).Select(guid => $"10/2/0 {guid}"), "10/2/0 1000"];

        Assert.AreSequenceEqual(expected, DescribeKeys(efficiency), "The kept rows should be chosen by efficiency, island key and GUID");
        Assert.HasCount(RegionEfficiencyBuilder.MaxRows, efficiency.Rows, "The view should hold at most 500 rows");
        Assert.AreEqual(602, efficiency.RowCount, "The row count should name every row of the region");
        Assert.HasCount(2, efficiency.Islands, "The view should hold one figure per island");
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
    /// Creates an entry with a generation, a perfect generation, a building count and a summed productivity; average
    /// productivity 87.4.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="generation">The generation, or <see langword="null" /></param>
    /// <param name="perfectGeneration">The perfect generation, or <see langword="null" /></param>
    /// <param name="buildings">The building count</param>
    /// <param name="summed">The summed productivity, or <see langword="null" /></param>
    /// <returns>The entry</returns>
    private static ContractTickEntry Entry(int productGuid, float? generation, float? perfectGeneration, int buildings, float? summed)
    {
        return new ContractTickEntry
               {
                   ProductGuid = productGuid,
                   Generation = generation,
                   Consumption = 1f,
                   Delta = 0f,
                   PerfectGeneration = perfectGeneration,
                   PerfectConsumption = 1f,
                   BuildingCount = buildings,
                   Maintenance = 40,
                   Income = 12.5f,
                   Profit = -27,
                   SummedProductivity = summed,
                   AverageProductivity = 87.4f,
                   WorkforceAmounts = new Dictionary<int, int>(),
                   BuildingAmounts = new Dictionary<int, int>()
               };
    }

    /// <summary>
    /// Describes the rows of a view, ordered by island key and product GUID: key, island name, GUID, names, icon and figures.
    /// </summary>
    /// <param name="efficiency">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeRows(RegionEfficiencyView efficiency)
    {
        return [.. OrderByKey(efficiency.Rows).Select(row => string.Create(CultureInfo.InvariantCulture, $"{DescribeKey(row.Island)} {row.IslandName} {row.ProductGuid} {row.Name.English}|{row.Name.German} icon {row.IconReference ?? NoValue} production {DescribeValue(row.Production)} perfect {DescribeValue(row.PerfectProduction)} efficiency {row.Efficiency?.ToString(CultureInfo.InvariantCulture) ?? NoValue} productivity {DescribeValue(row.Productivity)} buildings {row.Buildings}"))];
    }

    /// <summary>
    /// Describes the rows of a view by island key and product GUID, ordered by both.
    /// </summary>
    /// <param name="efficiency">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeKeys(RegionEfficiencyView efficiency)
    {
        return [.. OrderByKey(efficiency.Rows).Select(row => string.Create(CultureInfo.InvariantCulture, $"{DescribeKey(row.Island)} {row.ProductGuid}"))];
    }

    /// <summary>
    /// Orders rows by island key and product GUID.
    /// </summary>
    /// <param name="rows">The rows</param>
    /// <returns>The ordered rows</returns>
    private static IEnumerable<EfficiencyRow> OrderByKey(IEnumerable<EfficiencyRow> rows)
    {
        return rows.OrderBy(row => row.Island.SessionGuid).ThenBy(row => row.Island.IslandId).ThenBy(row => row.Island.AreaIndex).ThenBy(row => row.ProductGuid);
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

    /// <summary>
    /// Describes a float in its shortest round-trip form.
    /// </summary>
    /// <param name="value">The value, or <see langword="null" /></param>
    /// <returns>The text</returns>
    private static string DescribeValue(float? value)
    {
        return value?.ToString(CultureInfo.InvariantCulture) ?? NoValue;
    }

    #endregion // Methods
}