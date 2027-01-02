using System.Globalization;
using System.Text;

using Censio.Contracts;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="GoodsViewBuilder" />, over hand-built regions and islands of a latest tick.
/// </summary>
[TestClass]
public sealed class GoodsViewBuilderTests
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
    /// The name of the third island of some tests.
    /// </summary>
    private const string IsleC = "Isle C";

    /// <summary>
    /// The text of a value that is not there, in the descriptions.
    /// </summary>
    private const string NoValue = "null";

    /// <summary>
    /// An icon reference the catalog names and the store holds.
    /// </summary>
    private const string StoredIcon = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    /// <summary>
    /// An icon reference the catalog names and the store lacks.
    /// </summary>
    private const string MissingIcon = "1123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    /// <summary>
    /// The product GUID of the good most tests ask for.
    /// </summary>
    private const int AskedGood = 7;

    #endregion // Constants

    #region Methods

    /// <summary>
    /// A good of the request that no island carries gives a result with no regions, its item named and iconed as a carried
    /// good's would be; the goods list holds the goods the tick carries, each once, and the view keeps the request.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void GoodsViewBuilderUncarriedGoodGivesResultWithoutRegions()
    {
        // Arrange
        var catalog = CreateCatalog(GoodEntry(99, "Salt", "Salz", StoredIcon), GoodEntry(AskedGood, "Bread", "Brot", MissingIcon));
        var missingIcons = new HashSet<string>(StringComparer.Ordinal)
                           {
                               MissingIcon
                           };
        var regions = new[] { CreateRegion(500, Listed(10, 1, IsleA)) };
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(AskedGood, 1f, 1f, 0f, 1), Entry(8, 1f, 1f, 0f, 1), Entry(AskedGood, 2f, 2f, 0f, 1)));
        var request = new GoodsRequest(99);

        // Act
        var view = GoodsViewBuilder.Build(regions, tick, catalog, missingIcons, request, DeficitCoverage.None);

        // Assert
        var result = view.Result ?? throw new AssertFailedException("A good of the request should give a result even when no island carries it");

        Assert.AreEqual(request, view.Request, "The view should keep the request it was built for");
        Assert.AreEqual($"99 Salt | Salz icon {StoredIcon}", DescribeItem(result.Good), "The uncarried good should be named and iconed as a carried good would be");
        Assert.IsEmpty(result.Regions, "No region should be listed for a good no island carries");
        Assert.AreSequenceEqual(["7 Bread | Brot icon <none>", "8 Good 8 | Ware 8 icon <none>"], DescribeGoods(view), "The goods list should hold every carried good once, with its name and stored icon only");
    }

    /// <summary>
    /// An entry of product GUID 0 is no good: the goods list holds no item of it, while the other goods stay listed.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void GoodsViewBuilderBuildZeroProductGuidIsNotListed()
    {
        // Arrange
        var regions = new[] { CreateRegion(500, Listed(10, 1, IsleA)) };
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(0, 1f, 1f, 0f, 1), Entry(8, 1f, 1f, 0f, 1)));

        // Act
        var view = GoodsViewBuilder.Build(regions, tick, null, null, new GoodsRequest(null), DeficitCoverage.None);

        // Assert
        Assert.AreSequenceEqual([8], [.. view.Goods.Select(item => item.ProductGuid)], "The goods list should hold no item of product GUID 0 and still the other good");
    }

    /// <summary>
    /// A request for product GUID 0 gives a result with no region, though an island carries an entry of it.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void GoodsViewBuilderBuildZeroProductGuidRequestGivesNoRegion()
    {
        // Arrange
        var regions = new[] { CreateRegion(500, Listed(10, 1, IsleA)) };
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(0, 1f, 1f, 0f, 1), Entry(8, 1f, 1f, 0f, 1)));

        // Act
        var view = GoodsViewBuilder.Build(regions, tick, null, null, new GoodsRequest(0), DeficitCoverage.None);

        // Assert
        var result = view.Result ?? throw new AssertFailedException("A request for a good should give a result");

        Assert.IsEmpty(result.Regions, "No region should carry product GUID 0");
    }

    /// <summary>
    /// A request without a good gives the list of the carried goods and no result (S1).
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void GoodsViewBuilderRequestWithoutGoodGivesListWithoutResult()
    {
        // Arrange
        var regions = new[] { CreateRegion(500, Listed(10, 1, IsleA)) };
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(AskedGood, 1f, 1f, 0f, 1), Entry(8, 1f, 1f, 0f, 1)));

        // Act
        var view = GoodsViewBuilder.Build(regions, tick, null, null, new GoodsRequest(null), DeficitCoverage.None);

        // Assert
        Assert.IsNull(view.Result, "A request without a good should give no result");
        Assert.AreSequenceEqual(["7 Good 7 | Ware 7 icon <none>", "8 Good 8 | Ware 8 icon <none>"], DescribeGoods(view), "A request without a good should still list every carried good");
    }

    /// <summary>
    /// A region's row of an island holds that island's first entry of the good, and the region's sums are the islands' raw
    /// values widened to <see cref="double" />, each island counting with its first entry only (E4).
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void GoodsViewBuilderRegionSumsRawValuesOfFirstEntries()
    {
        // Arrange
        var regions = new[] { CreateRegion(500, Listed(10, 1, IsleA), Listed(10, 2, IsleB)) };
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(AskedGood, 0.1f, 0.2f, -0.1f, 2), Entry(AskedGood, 100f, 100f, 50f, 9), Entry(8, 5f, 5f, 5f, 5)),
                                     TickIsland(10, 2, IsleB, Entry(AskedGood, 0.2f, 0.5f, 0.3f, 3)));

        // Act
        var view = GoodsViewBuilder.Build(regions, tick, null, null, new GoodsRequest(AskedGood), DeficitCoverage.None);

        // Assert
        // Computed once in a scratch run (RegionBalanceBuilderTests): the floats 0.1 and 0.2 widened to double sum to
        // 0.30000000447034836, 0.2 and 0.5 to 0.7000000029802322, -0.1 and 0.3 to 0.20000001043081284.
        string[] expected = [
                                "500: 10/1/0 Isle A 0.1 0.2 -0.1 2; 10/2/0 Isle B 0.2 0.5 0.3 3 | sum 0.30000000447034836 0.7000000029802322 0.20000001043081284 5",
                                "total 0.30000000447034836 0.7000000029802322 0.20000001043081284 5"
                            ];

        Assert.AreSequenceEqual(expected, DescribeResult(view), "The rows should hold the islands' first entries and the sums their raw values");
    }

    /// <summary>
    /// The total sums the raw values of all listed islands, not the rounded region sums: three regions of one island at
    /// <c>-0.004</c> each show <c>0.00</c> as their sums and <c>-0.01</c> as the total (E6).
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void GoodsViewBuilderTotalSumsRawValuesNotRegionSums()
    {
        // Arrange
        var regions = new[] { CreateRegion(500, Listed(10, 1, IsleA)), CreateRegion(600, Listed(20, 1, IsleB)), CreateRegion(700, Listed(30, 1, IsleC)) };
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(AskedGood, 1f, 1f, -0.004f, 1)),
                                     TickIsland(20, 1, IsleB, Entry(AskedGood, 1f, 1f, -0.004f, 1)),
                                     TickIsland(30, 1, IsleC, Entry(AskedGood, 1f, 1f, -0.004f, 1)));

        // Act
        var view = GoodsViewBuilder.Build(regions, tick, null, null, new GoodsRequest(AskedGood), DeficitCoverage.None);

        // Assert
        // Computed once in a scratch run: the float -0.004 widened to double is -0.004000000189989805 (shown 0.00), three of
        // them sum to -0.012000000569969416 (shown -0.01).
        string[] expected = [
                                "500: 10/1/0 Isle A 1 1 -0.004 1 | sum 1 1 -0.004000000189989805 1",
                                "600: 20/1/0 Isle B 1 1 -0.004 1 | sum 1 1 -0.004000000189989805 1",
                                "700: 30/1/0 Isle C 1 1 -0.004 1 | sum 1 1 -0.004000000189989805 1",
                                "total 3 3 -0.012000000569969416 3"
                            ];
        var result = view.Result ?? throw new AssertFailedException("A carried good should give a result");
        var shown = result.Regions.OrderBy(region => region.Region.RegionGuid).Select(region => PageFormat.Delta(region.Sum.Delta, UiLanguage.English)).Append(PageFormat.Delta(result.Total.Delta, UiLanguage.English)).ToList();

        Assert.AreSequenceEqual(expected, DescribeResult(view), "The total should sum the raw values of all listed islands");
        Assert.AreSequenceEqual(["0.00", "0.00", "0.00", "-0.01"], shown, "The region sums should show 0.00 and the total -0.01");
    }

    /// <summary>
    /// A value no listed island carries sums to no value, a value only some islands carry is the sum of those, and a row
    /// keeps the values its entry lacks as none (E5).
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void GoodsViewBuilderValueNoIslandCarriesSumsToNull()
    {
        // Arrange
        var regions = new[] { CreateRegion(500, Listed(10, 1, IsleA), Listed(10, 2, IsleB)), CreateRegion(600, Listed(20, 1, IsleC)) };
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(AskedGood, null, 2f, -1f, 1)),
                                     TickIsland(10, 2, IsleB, Entry(AskedGood, null, null, null, 0)),
                                     TickIsland(20, 1, IsleC, Entry(AskedGood, null, null, null, 4)));

        // Act
        var view = GoodsViewBuilder.Build(regions, tick, null, null, new GoodsRequest(AskedGood), DeficitCoverage.None);

        // Assert
        string[] expected = [
                                $"500: 10/1/0 Isle A {NoValue} 2 -1 1; 10/2/0 Isle B {NoValue} {NoValue} {NoValue} 0 | sum {NoValue} 2 -1 1",
                                $"600: 20/1/0 Isle C {NoValue} {NoValue} {NoValue} 4 | sum {NoValue} {NoValue} {NoValue} 4",
                                $"total {NoValue} 2 -1 5"
                            ];

        Assert.AreSequenceEqual(expected, DescribeResult(view), "A value no island carries should sum to none, the others to the sum of the islands that carry them");
    }

    /// <summary>
    /// The buildings are counted whole and summed in 64 bits: island counts of <see cref="int.MaxValue" /> pass
    /// <see cref="int.MaxValue" /> in the region sum and in the total without an overflow (E5).
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void GoodsViewBuilderBuildingsSumInSixtyFourBits()
    {
        // Arrange
        var regions = new[] { CreateRegion(500, Listed(10, 1, IsleA), Listed(10, 2, IsleB)), CreateRegion(600, Listed(20, 1, IsleC)) };
        var tick = CreateTickIslands(TickIsland(10, 1, IsleA, Entry(AskedGood, 1f, 1f, 1f, int.MaxValue)),
                                     TickIsland(10, 2, IsleB, Entry(AskedGood, 1f, 1f, 1f, int.MaxValue)),
                                     TickIsland(20, 1, IsleC, Entry(AskedGood, 1f, 1f, 1f, int.MaxValue)));

        // Act
        var view = GoodsViewBuilder.Build(regions, tick, null, null, new GoodsRequest(AskedGood), DeficitCoverage.None);

        // Assert
        var result = view.Result ?? throw new AssertFailedException("A carried good should give a result");

        Assert.AreSequenceEqual([4294967294L, 2147483647L], [.. result.Regions.OrderBy(region => region.Region.RegionGuid).Select(region => region.Sum.Buildings)], "The region sums should pass int.MaxValue without an overflow");
        Assert.AreEqual(6442450941L, result.Total.Buildings, "The total should pass int.MaxValue without an overflow");
    }

    /// <summary>
    /// Creates a region from its listed islands.
    /// </summary>
    /// <param name="regionGuid">The region GUID</param>
    /// <param name="islands">The islands</param>
    /// <returns>The region</returns>
    private static RegionView CreateRegion(int regionGuid, params IslandView[] islands)
    {
        return new RegionView
               {
                   RegionGuid = regionGuid,
                   IsSession = false,
                   SessionGuids = [.. islands.Select(island => island.Key.SessionGuid).Distinct().Order()],
                   Name = new ShownName
                          {
                              English = string.Create(CultureInfo.InvariantCulture, $"Region {regionGuid}"),
                              German = string.Create(CultureInfo.InvariantCulture, $"Region {regionGuid} DE")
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
    /// Creates an entry with a production, a consumption, a delta and a building count.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="production">The production, or <see langword="null" /></param>
    /// <param name="consumption">The consumption, or <see langword="null" /></param>
    /// <param name="delta">The delta, or <see langword="null" /></param>
    /// <param name="buildings">The building count</param>
    /// <returns>The entry</returns>
    private static ContractTickEntry Entry(int productGuid, float? production, float? consumption, float? delta, int buildings)
    {
        return new ContractTickEntry
               {
                   ProductGuid = productGuid,
                   Generation = production,
                   Consumption = consumption,
                   Delta = delta,
                   PerfectGeneration = 1.75f,
                   PerfectConsumption = 2.25f,
                   BuildingCount = buildings,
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
    /// Describes the goods list of a view, ordered by product GUID.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeGoods(GoodsView view)
    {
        return [.. view.Goods.OrderBy(item => item.ProductGuid).Select(DescribeItem)];
    }

    /// <summary>
    /// Describes a good of the list: GUID, both names and icon.
    /// </summary>
    /// <param name="item">The good</param>
    /// <returns>The text</returns>
    private static string DescribeItem(GoodsItem item)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{item.ProductGuid} {item.Name.English} | {item.Name.German} icon {item.IconReference ?? "<none>"}");
    }

    /// <summary>
    /// Describes the result of a view: one line per region, ordered by region GUID, with its rows ordered by island key and
    /// its sums, then the total.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeResult(GoodsView view)
    {
        if (view.Result is null)
        {
            return ["<no result>"];
        }

        return [
                   .. view.Result.Regions.OrderBy(region => region.Region.RegionGuid).Select(region => string.Create(CultureInfo.InvariantCulture, $"{region.Region.RegionGuid}: {DescribeRows(region.Islands)} | sum {DescribeSums(region.Sum)}")),
                   $"total {DescribeSums(view.Result.Total)}"
               ];
    }

    /// <summary>
    /// Describes the rows of a region, ordered by island key: key, name, raw values and buildings.
    /// </summary>
    /// <param name="rows">The rows</param>
    /// <returns>The text</returns>
    private static string DescribeRows(IReadOnlyList<GoodIslandRow> rows)
    {
        return string.Join("; ",
                           rows.OrderBy(row => row.Key.SessionGuid)
                               .ThenBy(row => row.Key.IslandId)
                               .ThenBy(row => row.Key.AreaIndex)
                               .Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.Key.SessionGuid}/{row.Key.IslandId}/{row.Key.AreaIndex} {row.Name} {DescribeValue(row.Production)} {DescribeValue(row.Consumption)} {DescribeValue(row.Delta)} {row.Buildings}")));
    }

    /// <summary>
    /// Describes sums in their shortest round-trip form.
    /// </summary>
    /// <param name="sums">The sums</param>
    /// <returns>The text</returns>
    private static string DescribeSums(GoodSums sums)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{DescribeValue(sums.Production)} {DescribeValue(sums.Consumption)} {DescribeValue(sums.Delta)} {sums.Buildings}");
    }

    /// <summary>
    /// Describes a raw value of a row in its shortest round-trip form.
    /// </summary>
    /// <param name="value">The value, or <see langword="null" /></param>
    /// <returns>The text</returns>
    private static string DescribeValue(float? value)
    {
        return value?.ToString(CultureInfo.InvariantCulture) ?? NoValue;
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