using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using Censio.Contracts;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="RegionWorkforceBuilder" />, over hand-built regions and islands of a latest tick: every entry of one
/// island has its own product GUID unless a test says otherwise, as the first-entry rule keeps one entry per good and island.
/// </summary>
[TestClass]
public sealed class RegionWorkforceBuilderTests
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
    /// The session of the region of most tests.
    /// </summary>
    private const int Session = 10;

    /// <summary>
    /// The workforce GUID of most tests.
    /// </summary>
    private const int Workers = 100;

    #endregion // Constants

    #region Methods

    /// <summary>
    /// An entry of product GUID 0 adds nothing to a workforce cell, a column or a region total: its workforce type 300 has
    /// no column, and type 100 keeps the sum of the good's entry only.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void RegionWorkforceBuilderBuildZeroProductGuidIsNotSummed()
    {
        // Arrange
        var region = CreateRegion(Listed(Session, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(Session, 1, IsleA, Entry(0, 1, (100, 40), (300, 9)), Entry(1, 1, (100, 5))));

        // Act
        var workforce = RegionWorkforceBuilder.Build(region, tick, null, null, null);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("100 Workforce 100|Arbeitskraft 100 total 5"), DescribeTypes(workforce), "Only the good's workforce should have a column and a total");
        Assert.AreSequenceEqual(PageTestHost.Expect("10/1/0 Isle A 5"), DescribeIslands(workforce), "The island's cell should leave product GUID 0 out");
        Assert.AreEqual(1, workforce.TypeCount, "The type count should leave the workforce of product GUID 0 out");
    }

    /// <summary>
    /// Each island's cell of a type is the sum of that type's amounts over its first entries, the region total the sum of the
    /// island cells: on island A, good 1 gives <c>5</c> of type 100 and <c>3</c> of type 200 and good 2 <c>7</c> of type 100,
    /// while the second entry of good 1 (<c>1000</c> of types 100 and 300) is ignored; island B gives <c>4</c> of type 200. An
    /// island of the region without entries is no row, and an island of another region (types 100 and 300) counts for
    /// nothing, so type 300 has no column.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void RegionWorkforceBuilderBuildSumsFirstEntriesPerIslandAndRegion()
    {
        // Arrange
        var region = CreateRegion(Listed(Session, 1, IsleA), Listed(Session, 2, IsleB), Listed(Session, 3, "Isle C"));
        var tick = CreateTickIslands(TickIsland(Session, 1, IsleA, Entry(1, 1, (Workers, 5), (200, 3)), Entry(2, 2, (Workers, 7)), Entry(1, 9, (Workers, 1000), (300, 1000))),
                                     TickIsland(Session, 2, IsleB, Entry(1, 1, (200, 4))),
                                     TickIsland(Session, 3, "Isle C"),
                                     TickIsland(20, 1, "Other", Entry(1, 1, (Workers, 9999), (300, 50))));

        // Act
        var workforce = RegionWorkforceBuilder.Build(region, tick, null, null, null);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("100 Workforce 100|Arbeitskraft 100 total 12", "200 Workforce 200|Arbeitskraft 200 total 7"), DescribeTypes(workforce), "The columns should be the types of the region's first entries with their region totals");
        Assert.AreSequenceEqual(PageTestHost.Expect("10/1/0 Isle A 12,3", "10/2/0 Isle B 0,4"), DescribeIslands(workforce), "Each island with entries should carry the sums of its first entries per shown type");
        Assert.AreEqual(2, workforce.TypeCount, "The type count should name the two types with a non-zero sum");
        Assert.IsTrue(workforce.HasValues, "A region with entries should have values");
        Assert.IsNull(workforce.Selected, "A build without a selected cell should hold no drill-down");
    }

    /// <summary>
    /// A type has a column only when its sum is not 0 on at least one island: GUID 0 with amount 0 has none (E9); type 5
    /// with <c>+5</c> on island A and <c>-5</c> on island B has one, with the region total 0; type 6 with <c>+5</c> and
    /// <c>-5</c> from two goods of island A only has none.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC2")]
    public void RegionWorkforceBuilderBuildColumnsOnlyForNonZeroIslandSums()
    {
        // Arrange
        var region = CreateRegion(Listed(Session, 1, IsleA), Listed(Session, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(Session, 1, IsleA, Entry(1, 1, (0, 0), (5, 5), (6, 5), (7, 3)), Entry(2, 1, (6, -5))),
                                     TickIsland(Session, 2, IsleB, Entry(1, 1, (5, -5))));

        // Act
        var workforce = RegionWorkforceBuilder.Build(region, tick, null, null, null);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("7 Workforce 7|Arbeitskraft 7 total 3", "5 Workforce 5|Arbeitskraft 5 total 0"), DescribeTypes(workforce), "Only the types with a non-zero sum on an island should have a column, GUID 0 none");
        Assert.AreSequenceEqual(PageTestHost.Expect("10/1/0 Isle A 3,5", "10/2/0 Isle B 0,-5"), DescribeIslands(workforce), "The islands should carry the sums of the shown types only");
        Assert.AreEqual(2, workforce.TypeCount, "The type count should name only the types with a non-zero sum on an island");
    }

    /// <summary>
    /// The columns are ordered by region total, the largest first, then by GUID: totals <c>10</c> (GUID 30), <c>5</c> (GUID
    /// 10), <c>10</c> (GUID 20), <c>-2</c> (GUID 40) and <c>5</c> (GUID 5) give the GUIDs 20, 30, 5, 10, 40, neither the order
    /// of the map nor the GUID order.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void RegionWorkforceBuilderBuildOrdersColumnsByTotalThenGuid()
    {
        // Arrange
        var region = CreateRegion(Listed(Session, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(Session, 1, IsleA, Entry(1, 1, (30, 10), (10, 5), (20, 10), (40, -2), (5, 5))));

        // Act
        var workforce = RegionWorkforceBuilder.Build(region, tick, null, null, null);

        // Assert
        Assert.AreEqual("20|30|5|10|40", string.Join('|', workforce.Types.Select(type => type.WorkforceGuid.ToString(CultureInfo.InvariantCulture))), "The columns should be ordered by region total, the largest first, then by GUID");
        Assert.AreSequenceEqual(PageTestHost.Expect("10/1/0 Isle A 10,10,5,5,-2"), DescribeIslands(workforce), "The island's sums should follow the order of the columns");
    }

    /// <summary>
    /// The sums are 64-bit: two goods of island A with <see cref="int.MaxValue" /> of one type give <c>4294967294</c>, for the
    /// island and for the region.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void RegionWorkforceBuilderBuildSumsBeyondInt32Range()
    {
        // Arrange
        var region = CreateRegion(Listed(Session, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(Session, 1, IsleA, Entry(1, 1, (Workers, int.MaxValue)), Entry(2, 1, (Workers, int.MaxValue))));

        // Act
        var workforce = RegionWorkforceBuilder.Build(region, tick, null, null, null);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("10/1/0 Isle A 4294967294"), DescribeIslands(workforce), "The island's sum should be summed in 64 bits");
        Assert.AreEqual(4_294_967_294L, workforce.Types.Single().Total, "The region total should be summed in 64 bits");
    }

    /// <summary>
    /// A negative amount is summed as it comes: island A's <c>-7</c> and <c>-3</c> of type 100 give <c>-10</c>, island B's
    /// <c>4</c> the region <c>-6</c>; two amounts of <see cref="int.MinValue" /> of type 200 on island B give
    /// <c>-4294967296</c>, which orders type 200 after type 100.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void RegionWorkforceBuilderBuildSumsNegativeAmountsAsTheyCome()
    {
        // Arrange
        var region = CreateRegion(Listed(Session, 1, IsleA), Listed(Session, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(Session, 1, IsleA, Entry(1, 1, (Workers, -7)), Entry(2, 1, (Workers, -3))),
                                     TickIsland(Session, 2, IsleB, Entry(1, 1, (Workers, 4)), Entry(2, 1, (200, int.MinValue)), Entry(3, 1, (200, int.MinValue))));

        // Act
        var workforce = RegionWorkforceBuilder.Build(region, tick, null, null, null);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("100 Workforce 100|Arbeitskraft 100 total -6", "200 Workforce 200|Arbeitskraft 200 total -4294967296"), DescribeTypes(workforce), "The negative amounts should be summed as they come, in 64 bits");
        Assert.AreSequenceEqual(PageTestHost.Expect("10/1/0 Isle A -10,0", "10/2/0 Isle B 4,-4294967296"), DescribeIslands(workforce), "Each island should carry its negative sums");
    }

    /// <summary>
    /// An island whose entries carry no amount of a shown type, or only an amount of 0, is a row of <c>0</c>.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void RegionWorkforceBuilderBuildIslandWithoutWorkforceGivesZeroRow()
    {
        // Arrange
        var region = CreateRegion(Listed(Session, 1, IsleA), Listed(Session, 2, IsleB), Listed(Session, 3, "Isle C"));
        var tick = CreateTickIslands(TickIsland(Session, 1, IsleA, Entry(1, 1, (Workers, 5))),
                                     TickIsland(Session, 2, IsleB, Entry(1, 1)),
                                     TickIsland(Session, 3, "Isle C", Entry(1, 1, (Workers, 0))));

        // Act
        var workforce = RegionWorkforceBuilder.Build(region, tick, null, null, null);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("10/1/0 Isle A 5", "10/2/0 Isle B 0", "10/3/0 Isle C 0"), DescribeIslands(workforce), "An island without an amount of the shown type should be a row of 0");
    }

    /// <summary>
    /// The drill-down of a selected non-zero cell lists the island's first entries with a non-zero amount of the type, the
    /// largest amount first, then by product GUID, with the entry's building count, the good's name and stored icon; an entry
    /// with amount 0, one without the type, the second entry of a good and another island's entry are no row, and the amounts
    /// sum to the cell.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void RegionWorkforceBuilderBuildDrillDownListsNonZeroEntriesSummingToCell()
    {
        // Arrange
        var region = CreateRegion(Listed(Session, 1, IsleA), Listed(Session, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(Session, 1, IsleA, Entry(1, 3, (Workers, 4)), Entry(2, 5, (Workers, 9), (200, 1)), Entry(3, 1, (Workers, 4)), Entry(4, 2, (Workers, 0), (200, 2)), Entry(1, 7, (Workers, 50)), Entry(5, 1, (200, 3))),
                                     TickIsland(Session, 2, IsleB, Entry(1, 1, (Workers, 1000))));
        var catalog = CreateCatalog(GoodEntry(1, "Wood", "Holz", IconReference(1)), GoodEntry(2, "Clay", "Lehm", IconReference(2)));
        var missingIcons = new HashSet<string>(StringComparer.Ordinal)
                           {
                               IconReference(2)
                           };
        var cell = new WorkforceCell(new IslandKey(Session, 1, 0), Workers);

        // Act
        var workforce = RegionWorkforceBuilder.Build(region, tick, catalog, missingIcons, cell);

        // Assert
        var drillDown = workforce.Selected ?? throw new AssertFailedException("A selected non-zero cell should have a drill-down");
        string[] expected = ["2 Clay|Lehm icon null buildings 5 amount 9", $"1 Wood|Holz icon {IconReference(1)} buildings 3 amount 4", "3 Good 3|Ware 3 icon null buildings 1 amount 4"];

        Assert.AreSequenceEqual(expected, DescribeRows(drillDown), "The rows should be the island's first entries with a non-zero amount of the type, largest first, then by GUID");
        Assert.AreEqual("10/1/0:100 Workforce 100|Arbeitskraft 100 Isle A count 3", DescribeDrillDown(drillDown), "The drill-down should name its cell, workforce and island and count its rows");
        Assert.AreEqual(17L, workforce.Islands.Single(island => island.Key == cell.Island).Amounts[0], "The cell should be the sum of the island's first entries, or the check below would prove less");
        Assert.AreEqual(17, drillDown.Rows.Sum(row => row.Amount), "The rows' amounts should sum to the cell");
    }

    /// <summary>
    /// A drill-down of more than 500 goods keeps 500, the largest amount first, then by product GUID, and counts all: of goods
    /// 1 to 500 with amount 1 and good 501 with amount 2, good 501 comes first and good 500 is dropped; the cell still sums
    /// all of them.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void RegionWorkforceBuilderBuildDrillDownCapsRowsAtMaxRows()
    {
        // Arrange
        var region = CreateRegion(Listed(Session, 1, IsleA));
        var tick = CreateTickIslands(TickIsland(Session, 1, IsleA, [.. Enumerable.Range(1, RegionWorkforceBuilder.MaxRows).Select(guid => Entry(guid, 1, (Workers, 1))), Entry(RegionWorkforceBuilder.MaxRows + 1, 1, (Workers, 2))]));
        var cell = new WorkforceCell(new IslandKey(Session, 1, 0), Workers);

        // Act
        var workforce = RegionWorkforceBuilder.Build(region, tick, null, null, cell);

        // Assert
        var drillDown = workforce.Selected ?? throw new AssertFailedException("A selected non-zero cell should have a drill-down");
        List<int> expected = [RegionWorkforceBuilder.MaxRows + 1, .. Enumerable.Range(1, RegionWorkforceBuilder.MaxRows - 1)];

        Assert.AreSequenceEqual(expected, [.. drillDown.Rows.Select(row => row.ProductGuid)], "The kept rows should be the largest amounts first, then the smallest product GUIDs");
        Assert.HasCount(RegionWorkforceBuilder.MaxRows, drillDown.Rows, "The drill-down should hold at most 500 rows");
        Assert.AreEqual(RegionWorkforceBuilder.MaxRows + 1, drillDown.RowCount, "The row count should name every row of the cell");
        Assert.AreEqual(502L, workforce.Islands.Single().Amounts[0], "The cell should sum every entry, also those beyond the 500 kept");
    }

    /// <summary>
    /// A selected cell gives no drill-down when it is <c>0</c>, when its type is beyond the 50 shown (type 1050, the 51st by
    /// total and GUID), when its island belongs to another region of the same tick with a non-zero amount of a shown type, or
    /// when no entry names its type.
    /// </summary>
    /// <param name="sessionGuid">The session GUID of the selected island</param>
    /// <param name="islandId">The island ID of the selected island</param>
    /// <param name="workforceGuid">The workforce GUID of the selected cell</param>
    [TestMethod]
    [TestCategory("AC3")]
    [TestCategory("AC7")]
    [DataRow(Session, 2, Workers, DisplayName = "Zero cell")]
    [DataRow(Session, 1, 1050, DisplayName = "Type beyond the shown")]
    [DataRow(20, 1, Workers, DisplayName = "Island of another region")]
    [DataRow(Session, 1, 999, DisplayName = "Type of no entry")]
    public void RegionWorkforceBuilderBuildDrillDownNullForZeroOrUnshownCell(int sessionGuid, int islandId, int workforceGuid)
    {
        // Arrange
        var region = CreateRegion(Listed(Session, 1, IsleA), Listed(Session, 2, IsleB));
        var tick = CreateTickIslands(TickIsland(Session, 1, IsleA, Entry(1, 1, [(Workers, 1000), .. Enumerable.Range(1001, 50).Select(guid => (guid, 10))])),
                                     TickIsland(Session, 2, IsleB, Entry(1, 1, (1001, 10))),
                                     TickIsland(20, 1, "Other", Entry(1, 1, (Workers, 5))));
        var cell = new WorkforceCell(new IslandKey(sessionGuid, (byte)islandId, 0), workforceGuid);

        // Act
        var workforce = RegionWorkforceBuilder.Build(region, tick, null, null, cell);

        // Assert
        Assert.HasCount(RegionWorkforceBuilder.MaxTypes, workforce.Types, "The view should keep 50 types, or the row of the type beyond them would prove less");
        Assert.AreEqual(RegionWorkforceBuilder.MaxTypes + 1, workforce.TypeCount, "The type count should name all 51 types");
        Assert.IsEmpty(workforce.Types.Where(type => type.WorkforceGuid == 1050).ToList(), "Type 1050 should be the one beyond the 50 shown");
        Assert.IsNull(workforce.Selected, $"The cell {DescribeKey(cell.Island)}:{workforceGuid.ToString(CultureInfo.InvariantCulture)} should give no drill-down");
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
    /// Creates an entry with a building count and a workforce map.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="buildings">The building count</param>
    /// <param name="workforce">The workforce amounts by GUID</param>
    /// <returns>The entry</returns>
    private static ContractTickEntry Entry(int productGuid, int buildings, params (int Guid, int Amount)[] workforce)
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
                   Maintenance = 0,
                   Income = null,
                   Profit = 0,
                   SummedProductivity = 1f,
                   AverageProductivity = 100f,
                   WorkforceAmounts = workforce.ToDictionary(pair => pair.Guid, pair => pair.Amount),
                   BuildingAmounts = new Dictionary<int, int>()
               };
    }

    /// <summary>
    /// Reads a catalog document of entries into the lookup of the pages.
    /// </summary>
    /// <param name="entries">The entries as JSON</param>
    /// <returns>The lookup</returns>
    private static PageCatalog CreateCatalog(params string[] entries)
    {
        var bytes = Encoding.UTF8.GetBytes($"{{\"schemaVersion\":1,\"gameVersion\":null,\"entries\":[{string.Join(',', entries)}]}}");
        var document = CatalogDocumentReader.Read(bytes).Document ?? throw new InvalidOperationException("The test catalog should be read");

        return PageCatalog.From(document);
    }

    /// <summary>
    /// Gives the JSON of a catalog good entry.
    /// </summary>
    /// <param name="guid">The product GUID</param>
    /// <param name="english">The English name</param>
    /// <param name="german">The German name</param>
    /// <param name="icon">The icon reference</param>
    /// <returns>The JSON</returns>
    private static string GoodEntry(int guid, string english, string german, string icon)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{{\"guid\":{guid},\"kind\":\"good\",\"names\":{{\"de\":\"{german}\",\"en\":\"{english}\"}},\"regionGuid\":null,\"regionTypes\":null,\"icon\":\"{icon}\"}}");
    }

    /// <summary>
    /// Gives the reference of a test icon.
    /// </summary>
    /// <param name="number">The number of the icon</param>
    /// <returns>The reference</returns>
    private static string IconReference(int number)
    {
        return Convert.ToHexStringLower(SHA256.HashData(BitConverter.GetBytes(number)));
    }

    /// <summary>
    /// Describes the shown types of a view in their order: GUID, names and region total.
    /// </summary>
    /// <param name="workforce">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeTypes(RegionWorkforceView workforce)
    {
        return [.. workforce.Types.Select(type => string.Create(CultureInfo.InvariantCulture, $"{type.WorkforceGuid} {type.Name.English}|{type.Name.German} total {type.Total}"))];
    }

    /// <summary>
    /// Describes the islands of a view, ordered by key: key, name and the sums per shown type, joined by <c>,</c>.
    /// </summary>
    /// <param name="workforce">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeIslands(RegionWorkforceView workforce)
    {
        return [
                   .. workforce.Islands.OrderBy(island => island.Key.SessionGuid)
                                       .ThenBy(island => island.Key.IslandId)
                                       .ThenBy(island => island.Key.AreaIndex)
                                       .Select(island => $"{DescribeKey(island.Key)} {island.Name} {string.Join(',', island.Amounts.Select(amount => amount.ToString(CultureInfo.InvariantCulture)))}")
               ];
    }

    /// <summary>
    /// Describes the rows of a drill-down in their order: product GUID, names, icon, building count and amount.
    /// </summary>
    /// <param name="drillDown">The drill-down</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeRows(WorkforceDrillDown drillDown)
    {
        return [.. drillDown.Rows.Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.ProductGuid} {row.Name.English}|{row.Name.German} icon {row.IconReference ?? NoValue} buildings {row.Buildings} amount {row.Amount}"))];
    }

    /// <summary>
    /// Describes a drill-down: its cell, workforce names, island name and row count.
    /// </summary>
    /// <param name="drillDown">The drill-down</param>
    /// <returns>The text</returns>
    private static string DescribeDrillDown(WorkforceDrillDown drillDown)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{DescribeKey(drillDown.Cell.Island)}:{drillDown.Cell.WorkforceGuid} {drillDown.WorkforceName.English}|{drillDown.WorkforceName.German} {drillDown.IslandName} count {drillDown.RowCount}");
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