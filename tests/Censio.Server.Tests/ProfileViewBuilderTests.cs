using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

using Censio.Companion.Core;
using Censio.Contracts;
using Censio.Pipe;
using Censio.Server.Data;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="ProfileViewBuilder" />, over hand-built profile states and catalogs.
/// </summary>
[TestClass]
public sealed class ProfileViewBuilderTests
{
    #region Constants

    /// <summary>
    /// The text of a figure that is not there, in the descriptions.
    /// </summary>
    private const string NoFigures = "<no figures>";

    /// <summary>
    /// An icon reference the catalog names and the store holds.
    /// </summary>
    private const string StoredIcon = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    /// <summary>
    /// An icon reference the catalog names and the store lacks.
    /// </summary>
    private const string MissingIcon = "1123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The receive time of the latest tick of the built states.
    /// </summary>
    private static readonly DateTimeOffset _receiveTime = new(2026, 11, 13, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// The identity of the profile of the built states.
    /// </summary>
    private static readonly Guid _profileId = new("5a1b2c3d-0000-4000-8000-000000000001");

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="ProfileViewBuilderTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public ProfileViewBuilderTests(TestContext testContext)
    {
        TestContext = testContext;
    }

    #endregion // Constructors

    #region Properties

    /// <summary>
    /// Gets the test context.
    /// </summary>
    public TestContext TestContext { get; }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Islands are grouped by the region GUID of the catalog region entry of their session: sessions sharing a region GUID
    /// form one region, a session with its own region GUID another, and a session without an entry is a region of its own.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void ProfileViewBuilderGroupsSessionsByRegionGuid()
    {
        // Arrange
        var catalog = CreateCatalog(RegionEntry(10, 500, "Alpha", "Alpha DE"), RegionEntry(20, 500, "Zeta", "Zeta DE"), RegionEntry(30, 600, "Gallia", "Gallien"));
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1", Entry(1, 1, 1f)), TickIsland(20, 1, "Island 2", Entry(1, 1, 1f)), TickIsland(30, 1, "Island 3", Entry(1, 1, 1f)), TickIsland(40, 1, "Island 4", Entry(1, 1, 1f))));

        // Act
        var view = ProfileViewBuilder.Build(state, catalog, null, null);

        // Assert
        string[] expected = ["40 session [40] islands 40/1/0", "500 region [10,20] islands 10/1/0,20/1/0", "600 region [30] islands 30/1/0"];

        Assert.AreSequenceEqual(expected, DescribeRegions(view), "The islands should be grouped by the catalog region of their session");
    }

    /// <summary>
    /// Without a catalog, and for a session the catalog has no region entry for, each session is a region of its own,
    /// named <c>Region &lt;session GUID&gt;</c> in both languages.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void ProfileViewBuilderSessionWithoutEntryIsOwnRegion()
    {
        // Arrange
        var catalog = CreateCatalog(RegionEntry(10, 500, "Alpha", "Alpha DE"), """{"guid":40,"kind":"good","names":{"en":"Not a region"},"regionGuid":null,"regionTypes":null,"icon":null}""");
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1", Entry(1, 1, 1f)), TickIsland(40, 1, "Island 4", Entry(1, 1, 1f)), TickIsland(40, 2, "Island 5", Entry(1, 1, 1f))));

        // Act
        var view = ProfileViewBuilder.Build(state, catalog, null, null);

        // Assert
        string[] expected = ["40 session [40] islands 40/1/0,40/2/0", "500 region [10] islands 10/1/0"];
        var own = view.Regions.Single(region => region.RegionGuid == 40);

        Assert.AreSequenceEqual(expected, DescribeRegions(view), "The session without a region entry should be a region of its own");
        Assert.AreEqual("Region 40 | Region 40", DescribeName(own.Name), "The session's region should be named by its session GUID in both languages");
    }

    /// <summary>
    /// A region is named by the region entry of its smallest session GUID, in both languages.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void ProfileViewBuilderNamesRegionBySmallestSession()
    {
        // Arrange
        var catalog = CreateCatalog(RegionEntry(20, 500, "Zeta", "Zeta DE"), RegionEntry(10, 500, "Alpha", "Alpha DE"));
        var state = CreateState(CreateTick(TickIsland(20, 1, "Island 2", Entry(1, 1, 1f)), TickIsland(10, 1, "Island 1", Entry(1, 1, 1f))));

        // Act
        var view = ProfileViewBuilder.Build(state, catalog, null, null);

        // Assert
        Assert.HasCount(1, view.Regions, "Both sessions should form one region");
        Assert.AreEqual("Alpha | Alpha DE", DescribeName(view.Regions[0].Name), "The region should take the names of its smallest session's entry");
    }

    /// <summary>
    /// The key figures of an island are its buildings, its entries with buildings and its entries in deficit; an island the
    /// latest tick lacks has none; a region sums the figures of its islands with values, and every listed island counts.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void ProfileViewBuilderSumsFiguresOverIslandsWithValues()
    {
        // Arrange
        var tick = CreateTick(TickIsland(10, 1, "Island 1", Entry(1, 2, -1f), Entry(2, 0, 1f), Entry(3, 3, null), Entry(4, 0, -2f)),
                              TickIsland(10, 2, "Island 2", Entry(1, 1, -0.5f)));
        var state = CreateState(tick, ListedIsland(10, 3, "Island 3"));

        // Act
        var view = ProfileViewBuilder.Build(state, null, null, null);

        // Assert
        string[] expected = ["10/1/0 Island 1 buildings 5 produced 2 deficit 2", "10/2/0 Island 2 buildings 1 produced 1 deficit 1", $"10/3/0 Island 3 {NoFigures}"];

        Assert.AreSequenceEqual(expected, DescribeIslands(view.Regions.Single()), "Each island should carry its own figures, the island the tick lacks none");
        Assert.AreEqual("buildings 6 produced 3 deficit 3", DescribeFigures(view.Regions.Single().Figures), "The region should sum the figures of its islands with values");
    }

    /// <summary>
    /// Building counts whose island sum and region sum pass <see cref="int.MaxValue" /> are summed without an overflow.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void ProfileViewBuilderBuildingCountsNearInt32MaxDoNotThrow()
    {
        // Arrange
        var tick = CreateTick(TickIsland(10, 1, "Island 1", Entry(1, int.MaxValue, 1f), Entry(2, int.MaxValue, 1f)),
                              TickIsland(10, 2, "Island 2", Entry(1, int.MaxValue, 1f)));
        var state = CreateState(tick);

        // Act
        var view = ProfileViewBuilder.Build(state, null, null, null);

        // Assert
        string[] expected = ["10/1/0 Island 1 buildings 4294967294 produced 2 deficit 0", "10/2/0 Island 2 buildings 2147483647 produced 1 deficit 0"];

        Assert.AreSequenceEqual(expected, DescribeIslands(view.Regions.Single()), "The island sum should pass int.MaxValue without an overflow");
        Assert.AreEqual("buildings 6442450941 produced 3 deficit 0", DescribeFigures(view.Regions.Single().Figures), "The region sum should pass int.MaxValue without an overflow");
    }

    /// <summary>
    /// A delta that rounds to zero is no deficit: the count follows the value rounded to two decimals.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    [TestCategory("AC4")]
    public void ProfileViewBuilderTinyNegativeDeltaIsNoDeficit()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1", Entry(1, 1, -0.004f), Entry(2, 1, 0.004f), Entry(3, 1, -0.006f))));

        // Act
        var view = ProfileViewBuilder.Build(state, null, null, null);

        // Assert
        Assert.AreEqual("buildings 3 produced 3 deficit 1", DescribeFigures(view.Regions.Single().Islands.Single().Figures), "Only the delta that rounds below zero should count as a deficit");
    }

    /// <summary>
    /// After the empty tick the game sends after a load, the islands stay listed without figures, and so does their
    /// region; an island the tick carries without entries has no figures either.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void ProfileViewBuilderRegionWithoutValuesHasNoFigures()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1")), ListedIsland(10, 2, "Island 2"));

        // Act
        var view = ProfileViewBuilder.Build(state, null, null, null);

        // Assert
        var region = view.Regions.Single();

        Assert.AreSequenceEqual([$"10/1/0 Island 1 {NoFigures}", $"10/2/0 Island 2 {NoFigures}"], DescribeIslands(region), "Both islands should stay listed without figures");
        Assert.AreEqual(NoFigures, DescribeFigures(region.Figures), "A region without islands with values should have no figures");
    }

    /// <summary>
    /// The rows of the shown island carry each entry's values, its good's catalog names, and its icon only when the
    /// catalog names one that is stored; the view carries the profile and the receive time of the latest tick.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    [TestCategory("AC5")]
    public void ProfileViewBuilderRowsCarryValuesNamesAndStoredIcons()
    {
        // Arrange
        var catalog = CreateCatalog(GoodEntry(1, "Bread", "Brot", StoredIcon), GoodEntry(2, "Fish", "Fisch", MissingIcon));
        var island = new IslandKey(10, 1, 0);
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1", Entry(1, 2, -1.5f), Entry(2, 0, 0.25f), Entry(3, 4, null)), TickIsland(10, 2, "Island 2", Entry(9, 1, 1f))));

        // Act
        var view = ProfileViewBuilder.Build(state,
                                            catalog,
                                            new HashSet<string>(StringComparer.Ordinal)
                                            {
                                                MissingIcon
                                            },
                                            island);

        // Assert
        string[] expected = [
                                $"1 Bread | Brot icon {StoredIcon} production 1.5 consumption 2.5 delta -1.5 buildings 2 productivity 87.4",
                                "2 Fish | Fisch icon <none> production 1.5 consumption 2.5 delta 0.25 buildings 0 productivity 87.4",
                                "3 Good 3 | Ware 3 icon <none> production 1.5 consumption 2.5 delta null buildings 4 productivity 87.4"
                            ];

        Assert.AreEqual($"{_profileId} Profile 7f3c {_receiveTime:O} island {island}", $"{view.ProfileId} {view.ProfileName} {view.AsOf:O} island {view.Island}", "The view should carry the profile, its latest receive time and the shown island");
        Assert.AreSequenceEqual(expected, DescribeRows(view), "The rows should be the shown island's entries with their values, names and stored icons");
        Assert.AreEqual(3, view.RowCount, "The row count should be the island's number of entries");
    }

    /// <summary>
    /// An entry of product GUID 0 is no good: the shown island has no row for it and the row count leaves it out.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void ProfileViewBuilderBuildZeroProductGuidGivesNoRow()
    {
        // Arrange
        var island = new IslandKey(10, 1, 0);
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1", Entry(1, 2, -1f), Entry(0, 1, -1f), Entry(2, 3, 1f))));

        // Act
        var view = ProfileViewBuilder.Build(state, null, null, island);

        // Assert
        Assert.AreSequenceEqual([1, 2], [.. view.Rows.Select(row => row.ProductGuid).Order()], "The rows should hold no row for product GUID 0");
        Assert.AreEqual(2, view.RowCount, "The row count should not count the entry of product GUID 0");
    }

    /// <summary>
    /// An entry of product GUID 0 counts in no key figure, buildings included, of an island or its region.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void ProfileViewBuilderBuildZeroProductGuidCountsInNoFigure()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1", Entry(1, 2, -1f), Entry(2, 3, 1f), Entry(0, 1, -1f))));

        // Act
        var view = ProfileViewBuilder.Build(state, null, null, null);

        // Assert
        var region = view.Regions.Single();

        Assert.AreSequenceEqual(["10/1/0 Island 1 buildings 5 produced 2 deficit 1"], DescribeIslands(region), "The island's figures should leave the entry of product GUID 0 out");
        Assert.AreEqual("buildings 5 produced 2 deficit 1", DescribeFigures(region.Figures), "The region's figures should leave the entry of product GUID 0 out");
    }

    /// <summary>
    /// An island whose only entries have product GUID 0 has no figures, and so has a region of only such islands.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void ProfileViewBuilderBuildOnlyZeroProductGuidGivesNoFigures()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1", Entry(0, 1, -1f))));

        // Act
        var view = ProfileViewBuilder.Build(state, null, null, null);

        // Assert
        var region = view.Regions.Single();

        Assert.AreSequenceEqual([$"10/1/0 Island 1 {NoFigures}"], DescribeIslands(region), "The island with only entries of product GUID 0 should have no figures");
        Assert.AreEqual(NoFigures, DescribeFigures(region.Figures), "The region of such islands should have no figures");
    }

    /// <summary>
    /// Of an island with more than 500 entries the first 500 in tick order are kept, and the count names all entries; a
    /// cut after ordering by name would keep others.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void ProfileViewBuilderKeepsFirst500EntriesInTickOrder()
    {
        // Arrange
        var entries = Enumerable.Range(1, 502).Select(guid => Entry(guid, 1, 1f)).ToArray();
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1", entries)));

        // Act
        var view = ProfileViewBuilder.Build(state, null, null, new IslandKey(10, 1, 0));

        // Assert
        Assert.AreSequenceEqual(Enumerable.Range(1, ProfileView.MaxRows).ToList(), [.. view.Rows.Select(row => row.ProductGuid).Order()], "The rows should be the first 500 entries in tick order");
        Assert.AreEqual(502, view.RowCount, "The row count should name every entry of the island");
    }

    /// <summary>
    /// The built view holds no reference to the profile state or its tick: both are collected once only the view is kept.
    /// </summary>
    [TestMethod]
    [TestCategory("AC10")]
    public void ProfileViewBuilderViewHoldsNoState()
    {
        // Arrange
        var catalog = CreateCatalog(GoodEntry(1, "Bread", "Brot", StoredIcon));

        // Act
        var (view, stateReference, tickReference) = BuildAndForget(catalog);

        CollectGarbage();

        // Assert
        Assert.HasCount(1, view.Rows, "The view should keep its row, or the test would prove less");
        Assert.IsFalse(stateReference.IsAlive, "The view should hold no reference to the profile state");
        Assert.IsFalse(tickReference.IsAlive, "The view should hold no reference to the latest tick");
    }

    /// <summary>
    /// A view built with a goods request naming a carried good carries the goods list and the good's result, and holds no
    /// reference to the profile state or its tick: both are collected once only the view is kept.
    /// </summary>
    [TestMethod]
    [TestCategory("AC8")]
    public void ProfileViewBuilderGoodsViewHoldsNoState()
    {
        // Arrange
        var catalog = CreateCatalog(GoodEntry(1, "Bread", "Brot", StoredIcon));

        // Act
        var (view, stateReference, tickReference) = BuildGoodsAndForget(catalog);

        CollectGarbage();

        // Assert
        Assert.IsNotNull(view.Goods?.Result, "The view should keep the good's result, or the test would prove less");
        Assert.HasCount(1, view.Goods.Result.Regions, "The result should keep the region of the island carrying the good, or the test would prove less");
        Assert.IsFalse(stateReference.IsAlive, "The goods view should hold no reference to the profile state");
        Assert.IsFalse(tickReference.IsAlive, "The goods view should hold no reference to the latest tick");
    }

    /// <summary>
    /// A filtered balance view, with its offered values, holds no reference to the profile state or its tick.
    /// </summary>
    [TestMethod]
    [TestCategory("AC15")]
    public void ProfileViewBuilderFilteredBalanceHoldsNoState()
    {
        // Arrange
        var catalog = CreateCatalog(GoodEntry(1, "Bread", "Brot", StoredIcon));
        var request = new RegionPageRequest(10, RegionPage.Balance)
                      {
                          Filter = RegionFilterTestData.Choose(statuses: [BalanceStatus.Deficit])
                      };

        // Act
        var (view, stateReference, tickReference) = BuildRegionAndForget(catalog, request);

        CollectGarbage();

        // Assert
        Assert.IsNotNull(view.Balance, "The view should keep the page, or the test would prove less");
        Assert.IsTrue(view.Balance.Filter.IsSet, "The view should be filtered, or the test would prove less");
        Assert.HasCount(1, view.Balance.Rows, "The view should keep its matching row, or the test would prove less");
        Assert.HasCount(2, view.Balance.Filter.Options.Goods, "The view should keep the offered goods, or the test would prove less");
        Assert.IsFalse(stateReference.IsAlive, "The filtered view should hold no reference to the profile state");
        Assert.IsFalse(tickReference.IsAlive, "The filtered view should hold no reference to the latest tick");
    }

    /// <summary>
    /// A filtered efficiency view, with its offered values, holds no reference to the profile state or its tick.
    /// </summary>
    [TestMethod]
    [TestCategory("AC15")]
    public void ProfileViewBuilderFilteredEfficiencyHoldsNoState()
    {
        // Arrange
        var catalog = CreateCatalog(GoodEntry(1, "Bread", "Brot", StoredIcon));
        var request = new RegionPageRequest(10, RegionPage.Efficiency)
                      {
                          Filter = RegionFilterTestData.Choose(goods: [1])
                      };

        // Act
        var (view, stateReference, tickReference) = BuildRegionAndForget(catalog, request);

        CollectGarbage();

        // Assert
        Assert.IsNotNull(view.Efficiency, "The view should keep the page, or the test would prove less");
        Assert.IsTrue(view.Efficiency.Filter.IsSet, "The view should be filtered, or the test would prove less");
        Assert.HasCount(1, view.Efficiency.Rows, "The view should keep its matching row, or the test would prove less");
        Assert.HasCount(2, view.Efficiency.Filter.Options.Goods, "The view should keep the offered goods, or the test would prove less");
        Assert.IsFalse(stateReference.IsAlive, "The filtered view should hold no reference to the profile state");
        Assert.IsFalse(tickReference.IsAlive, "The filtered view should hold no reference to the latest tick");
    }

    /// <summary>
    /// A filtered economics view, with its offered values, holds no reference to the profile state or its tick.
    /// </summary>
    [TestMethod]
    [TestCategory("AC15")]
    public void ProfileViewBuilderFilteredEconomicsHoldsNoState()
    {
        // Arrange
        var catalog = CreateCatalog(GoodEntry(1, "Bread", "Brot", StoredIcon));
        var request = new RegionPageRequest(10, RegionPage.Economics)
                      {
                          Filter = RegionFilterTestData.Choose(goods: [1])
                      };

        // Act
        var (view, stateReference, tickReference) = BuildRegionAndForget(catalog, request);

        CollectGarbage();

        // Assert
        Assert.IsNotNull(view.Economics, "The view should keep the page, or the test would prove less");
        Assert.IsTrue(view.Economics.Filter.IsSet, "The view should be filtered, or the test would prove less");
        Assert.HasCount(1, view.Economics.Rows, "The view should keep its matching row, or the test would prove less");
        Assert.HasCount(2, view.Economics.Filter.Options.Goods, "The view should keep the offered goods, or the test would prove less");
        Assert.IsFalse(stateReference.IsAlive, "The filtered view should hold no reference to the profile state");
        Assert.IsFalse(tickReference.IsAlive, "The filtered view should hold no reference to the latest tick");
    }

    /// <summary>
    /// With trade routes asked for, the view carries the latest trade routes row for row as received, under their receive
    /// time: a repeated route ID, lost ships above ships, a negative count and a route without stations kept, each stop
    /// named by the island list, else by the latest tick, else without a name, the island list's own string kept.
    /// </summary>
    [TestMethod]
    [TestCategory("AC10")]
    public void ProfileViewBuilderTradeRoutesKeepRepeatsNegativesAndEmptyStations()
    {
        // Arrange
        var listedName = string.Concat("Isle ", "A");
        var routesTime = _receiveTime.AddMinutes(-3);
        var state = CreateState(CreateTick(TickIsland(10, 1, "Tick name", Entry(1, 1, 1f)), TickIsland(20, 1, "Isle T", Entry(1, 1, 1f))));
        var withRoutes = new StoredProfileState
                         {
                             Profile = state.Profile,
                             LatestTick = state.LatestTick,
                             Islands = [ListedIsland(10, 1, listedName)],
                             LatestTradeRoutes = new ContractTradeRoutes
                                                 {
                                                     Id = Guid.NewGuid(),
                                                     ProfileId = _profileId,
                                                     ReceiveTime = routesTime,
                                                     Routes = [
                                                                  TradeRoute(7, "Ostia", -3, 4, Station(10, 1), Station(20, 1), Station(99, 2)),
                                                                  TradeRoute(7, "Ostia", 0, 0),
                                                                  TradeRoute(8, string.Empty, int.MinValue, int.MaxValue, Station(10, 1))
                                                              ]
                                                 }
                         };

        // Act
        var view = ProfileViewBuilder.Build(withRoutes, null, null, null, true);

        // Assert
        string[] expected = [
                                "7 Ostia folder F major -3 minor 0 ships 1 lost 4 stops 10/1/0 Isle A, 20/1/0 Isle T, 99/2/0 <no name>",
                                "7 Ostia folder F major 0 minor 0 ships 1 lost 0 stops ",
                                "8  folder F major -2147483648 minor 0 ships 1 lost 2147483647 stops 10/1/0 Isle A"
                            ];

        Assert.AreEqual(routesTime, view.TradeRoutes?.AsOf, "The view's trade routes should carry their receive time");
        Assert.AreSequenceEqual(expected, DescribeTradeRoutes(view), "Every route should be kept as received, in order");
        Assert.AreSame(listedName, view.TradeRoutes?.Routes[0].Stations[0].Name, "A stop should take the island list's string, not a copy");
    }

    /// <summary>
    /// Without trade routes asked for, the view carries no trade routes even when the state holds a set, through the
    /// overload with the flag and through the one without it.
    /// </summary>
    [TestMethod]
    [TestCategory("AC6")]
    public void ProfileViewBuilderWithoutTradeRoutesKeepsNoRoutes()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Isle A", Entry(1, 1, 1f))));
        var withRoutes = new StoredProfileState
                         {
                             Profile = state.Profile,
                             LatestTick = state.LatestTick,
                             Islands = state.Islands,
                             LatestTradeRoutes = new ContractTradeRoutes
                                                 {
                                                     Id = Guid.NewGuid(),
                                                     ProfileId = _profileId,
                                                     ReceiveTime = _receiveTime,
                                                     Routes = [TradeRoute(7, "Ostia", 1, 0, Station(10, 1))]
                                                 }
                         };

        // Act
        var withFlag = ProfileViewBuilder.Build(withRoutes, null, null, null, false);
        var withoutFlag = ProfileViewBuilder.Build(withRoutes, null, null, null);
        var asked = ProfileViewBuilder.Build(withRoutes, null, null, null, true);

        // Assert
        Assert.IsNotNull(asked.TradeRoutes, "With the flag set the view should carry the set, or the checks below would prove less");
        Assert.IsNull(withFlag.TradeRoutes, "With the flag false the view should carry no trade routes");
        Assert.IsNull(withoutFlag.TradeRoutes, "The overload without the flag should carry no trade routes");
    }

    /// <summary>
    /// Without a balance session, and with a session no region of the profile holds, the view carries no balance.
    /// </summary>
    /// <param name="balanceSession">The balance session</param>
    [TestMethod]
    [TestCategory("AC8")]
    [DataRow(null)]
    [DataRow(40)]
    public void ProfileViewBuilderBuildWithoutBalanceSessionHoldsNoBalance(int? balanceSession)
    {
        // Arrange
        var state = CreateBalanceState();

        // Act
        var view = ProfileViewBuilder.Build(state, CreateBalanceCatalog(), null, null, false, balanceSession);

        // Assert
        Assert.IsNull(view.Balance, $"The balance session {balanceSession?.ToString(CultureInfo.InvariantCulture) ?? "<none>"} should give no balance");
        Assert.HasCount(2, view.Regions, "The view should still carry the regions");
    }

    /// <summary>
    /// With a balance session, the view carries the balance of the region holding that session, whichever of the region's
    /// sessions is given, built from that region's islands only.
    /// </summary>
    /// <param name="balanceSession">The balance session</param>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC8")]
    [DataRow(10)]
    [DataRow(20)]
    public void ProfileViewBuilderBuildWithBalanceSessionHoldsRegionBalance(int balanceSession)
    {
        // Arrange
        var state = CreateBalanceState();

        // Act
        var view = ProfileViewBuilder.Build(state, CreateBalanceCatalog(), null, null, false, balanceSession);

        // Assert
        var balance = view.Balance ?? throw new AssertFailedException($"The balance session {balanceSession} should give a balance");
        var row = balance.Rows.Single();

        Assert.AreEqual(500, balance.Region.RegionGuid, "The balance should be the one of the region holding the session");
        Assert.AreSequenceEqual([10, 20], balance.Region.SessionGuids, "The balance's region should hold both sessions");
        Assert.AreEqual("1 Coverable deficits Isle A surpluses Isle B", $"{row.ProductGuid} {row.Status} deficits {string.Join(',', row.Deficits.Select(island => island.Name))} surpluses {string.Join(',', row.Surpluses.Select(island => island.Name))}", "The balance should be built from the region's islands only");
        Assert.AreEqual(1, balance.RowCount, "The good of the other region should not be counted");
    }

    /// <summary>
    /// With an efficiency request, the view carries the efficiency of the region holding the session, whichever of the
    /// region's sessions is given, built from that region's islands only, and no balance; a session no region holds gives
    /// no efficiency.
    /// </summary>
    /// <param name="session">The session of the request</param>
    /// <param name="expected">The expected description of the efficiency</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(10, "500 [10,20] rows 10/1/0:1,20/1/0:1 count 2 islands 2")]
    [DataRow(20, "500 [10,20] rows 10/1/0:1,20/1/0:1 count 2 islands 2")]
    [DataRow(40, "<none>")]
    public void ProfileViewBuilderBuildWithEfficiencyRequestHoldsEfficiencyOnly(int session, string expected)
    {
        // Arrange
        var state = CreateBalanceState();

        // Act
        var view = ProfileViewBuilder.Build(state, CreateBalanceCatalog(), null, null, false, new RegionPageRequest(session, RegionPage.Efficiency), null);

        // Assert
        Assert.AreEqual(expected, DescribeEfficiency(view.Efficiency), $"The efficiency request of session {session} should give the efficiency of the region holding it, from its islands only");
        Assert.IsNull(view.Balance, "An efficiency request should give no balance");
        Assert.HasCount(2, view.Regions, "The view should still carry the regions");
    }

    /// <summary>
    /// With a balance session, through the overload taking the session and through a balance request, the view carries the
    /// balance of the region and no efficiency.
    /// </summary>
    /// <param name="balanceSession">The balance session</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(10)]
    [DataRow(20)]
    public void ProfileViewBuilderBuildWithBalanceSessionHoldsNoEfficiency(int balanceSession)
    {
        // Arrange
        var state = CreateBalanceState();

        // Act
        var bySession = ProfileViewBuilder.Build(state, CreateBalanceCatalog(), null, null, false, balanceSession);
        var byRequest = ProfileViewBuilder.Build(state, CreateBalanceCatalog(), null, null, false, new RegionPageRequest(balanceSession, RegionPage.Balance), null);

        // Assert
        Assert.IsNull(bySession.Efficiency, $"The balance session {balanceSession} should give no efficiency");
        Assert.AreEqual(500, bySession.Balance?.Region.RegionGuid, $"The balance session {balanceSession} should give the balance of region 500");
        Assert.IsNull(byRequest.Efficiency, $"The balance request of session {balanceSession} should give no efficiency");
        Assert.AreEqual(500, byRequest.Balance?.Region.RegionGuid, $"The balance request of session {balanceSession} should give the balance of region 500");
    }

    /// <summary>
    /// With an economics request, the view carries the economics of the region holding the session, whichever of the
    /// region's sessions is given, built from that region's islands only, and no balance or efficiency; a session no region
    /// holds gives no economics.
    /// </summary>
    /// <param name="session">The session of the request</param>
    /// <param name="expected">The expected description of the economics</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(10, "500 [10,20] rows 10/1/0:1,20/1/0:1 count 2 islands 2")]
    [DataRow(20, "500 [10,20] rows 10/1/0:1,20/1/0:1 count 2 islands 2")]
    [DataRow(40, "<none>")]
    public void ProfileViewBuilderBuildWithEconomicsRequestHoldsEconomicsOnly(int session, string expected)
    {
        // Arrange
        var state = CreateBalanceState();

        // Act
        var view = ProfileViewBuilder.Build(state, CreateBalanceCatalog(), null, null, false, new RegionPageRequest(session, RegionPage.Economics), null);

        // Assert
        Assert.AreEqual(expected, DescribeEconomics(view.Economics), $"The economics request of session {session} should give the economics of the region holding it, from its islands only");
        Assert.IsNull(view.Balance, "An economics request should give no balance");
        Assert.IsNull(view.Efficiency, "An economics request should give no efficiency");
        Assert.HasCount(2, view.Regions, "The view should still carry the regions");
    }

    /// <summary>
    /// With a balance session, through the overload taking the session, and with a balance or an efficiency request, the view
    /// carries the page asked for and no economics.
    /// </summary>
    /// <param name="session">The session of the balance session or the request</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(10)]
    [DataRow(20)]
    public void ProfileViewBuilderBuildWithOtherRegionPageHoldsNoEconomics(int session)
    {
        // Arrange
        var state = CreateBalanceState();

        // Act
        var bySession = ProfileViewBuilder.Build(state, CreateBalanceCatalog(), null, null, false, session);
        var byBalance = ProfileViewBuilder.Build(state, CreateBalanceCatalog(), null, null, false, new RegionPageRequest(session, RegionPage.Balance), null);
        var byEfficiency = ProfileViewBuilder.Build(state, CreateBalanceCatalog(), null, null, false, new RegionPageRequest(session, RegionPage.Efficiency), null);

        // Assert
        Assert.AreEqual(500, bySession.Balance?.Region.RegionGuid, $"The balance session {session} should give the balance, or the check below would prove less");
        Assert.IsNull(bySession.Economics, $"The balance session {session} should give no economics");
        Assert.AreEqual(500, byBalance.Balance?.Region.RegionGuid, $"The balance request of session {session} should give the balance, or the check below would prove less");
        Assert.IsNull(byBalance.Economics, $"The balance request of session {session} should give no economics");
        Assert.AreEqual(500, byEfficiency.Efficiency?.Region.RegionGuid, $"The efficiency request of session {session} should give the efficiency, or the check below would prove less");
        Assert.IsNull(byEfficiency.Economics, $"The efficiency request of session {session} should give no economics");
    }

    /// <summary>
    /// With a workforce request that selects a cell of island 10/1, the view carries the workforce of the region holding the
    /// session, whichever of the region's sessions is given, built from that region's islands only (session 30's 50 of type
    /// 100 count for nothing), with the drill-down of that one cell, and no balance, efficiency or economics; a session no
    /// region holds gives no workforce.
    /// </summary>
    /// <param name="session">The session of the request</param>
    /// <param name="expected">The expected description of the workforce</param>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(10, "500 [10,20] types 100:8 islands 10/1/0:5,20/1/0:3 count 1 selected 10/1/0:100 rows 1:5")]
    [DataRow(20, "500 [10,20] types 100:8 islands 10/1/0:5,20/1/0:3 count 1 selected 10/1/0:100 rows 1:5")]
    [DataRow(40, "<none>")]
    public void ProfileViewBuilderBuildWithWorkforceRequestHoldsWorkforceOnly(int session, string expected)
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Isle A", WorkforceEntry(1, 100, 5)), TickIsland(20, 1, "Isle B", WorkforceEntry(1, 100, 3)), TickIsland(30, 1, "Isle C", WorkforceEntry(2, 100, 50))));
        var request = new RegionPageRequest(session, RegionPage.Workforce)
                      {
                          Selected = new WorkforceCell(new IslandKey(10, 1, 0), 100)
                      };

        // Act
        var view = ProfileViewBuilder.Build(state, CreateBalanceCatalog(), null, null, false, request, null);

        // Assert
        Assert.AreEqual(expected, DescribeWorkforce(view.Workforce), $"The workforce request of session {session} should give the workforce of the region holding it, from its islands only");
        Assert.IsNull(view.Balance, "A workforce request should give no balance");
        Assert.IsNull(view.Efficiency, "A workforce request should give no efficiency");
        Assert.IsNull(view.Economics, "A workforce request should give no economics");
        Assert.HasCount(2, view.Regions, "The view should still carry the regions");
    }

    /// <summary>
    /// A request for another region page, of the same region and with a workforce cell selected, builds that page and no
    /// workforce (AC7: the view is built only for the workforce page).
    /// </summary>
    /// <param name="page">The requested page</param>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(RegionPage.Balance)]
    [DataRow(RegionPage.Efficiency)]
    [DataRow(RegionPage.Economics)]
    public void ProfileViewBuilderBuildWithOtherRegionPageHoldsNoWorkforce(RegionPage page)
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Isle A", WorkforceEntry(1, 100, 5)), TickIsland(20, 1, "Isle B", WorkforceEntry(1, 100, 3))));
        var request = new RegionPageRequest(10, page)
                      {
                          Selected = new WorkforceCell(new IslandKey(10, 1, 0), 100)
                      };

        // Act
        var view = ProfileViewBuilder.Build(state, CreateBalanceCatalog(), null, null, false, request, null);

        // Assert
        object?[] pages = [view.Balance, view.Efficiency, view.Economics];

        Assert.IsNull(view.Workforce, $"A request for the {page} page should give no workforce");
        Assert.ContainsSingle(shown => shown is not null, pages, $"A request for the {page} page should build that page only");
    }

    /// <summary>
    /// Each island of the view carries the number of distinct routes that stop at it, a route with two stations there
    /// counting once, in every view; without a set of trade routes it carries none.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void ProfileViewBuilderCountsRouteOncePerIsland()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "A", Entry(1, 1, 1f)), TickIsland(10, 2, "B", Entry(1, 1, 1f)), TickIsland(10, 3, "C", Entry(1, 1, 1f))));
        var withRoutes = WithRoutes(state,
                                    TradeRoute(1, "Twice", 0, 0, Station(10, 1), Station(10, 2), Station(10, 1)),
                                    TradeRoute(2, "Once", 0, 0, Station(10, 1), Station(20, 1)));

        // Act
        var view = ProfileViewBuilder.Build(withRoutes, null, null, null);
        var without = ProfileViewBuilder.Build(state, null, null, null);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("1:2", "2:1", "3:0"), DescribeRouteCounts(view), "Each island should count the distinct routes that stop at it");
        Assert.AreSequenceEqual(PageTestHost.Expect("1:", "2:", "3:"), DescribeRouteCounts(without), "Without trade routes no island should carry a count");
    }

    /// <summary>
    /// The last trade routes of the protocol-3 fixture against the islands of its last tick give 165 goods in deficit: 66
    /// delivered by one route, 4 by two and 95 by none, each delivery with at least one island that loads the good (the
    /// fixture's <c>README.md</c>).
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task ProfileViewBuilderFixtureDeliveriesMatchFacts()
    {
        // Arrange
        var state = await ReplayTradeRoutesStateAsync();
        var islands = state.LatestTick!.Islands.Select(island => new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex)).ToList();

        // Act
        var views = islands.ConvertAll(island => ProfileViewBuilder.Build(state, null, null, island, true));

        // Assert
        var deliveries = views.SelectMany(DeliveriesOfDeficits).ToList();

        Assert.HasCount(165, deliveries, "The islands of the last tick should have 165 goods in deficit");
        Assert.AreSequenceEqual(PageTestHost.Expect("0:95", "1:66", "2:4"), [.. deliveries.GroupBy(routes => routes.Count).OrderBy(group => group.Key).Select(group => $"{group.Key}:{group.Count()}")], "95 goods in deficit should have no delivering route, 66 one and 4 two");
        Assert.IsEmpty(deliveries.SelectMany(routes => routes).Where(delivery => delivery.Islands.Count == 0).ToList(), "Every delivery of the fixture should name an island that loads the good");
    }

    /// <summary>
    /// A route that unloads a good in deficit at the island is named once, with each other island that loads it once in
    /// station order: the shown island is no source, a route that only loads the good there is not named, a route no other
    /// island loads for has no source, and a good not in deficit has no delivery.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void ProfileViewBuilderDeliveryNamesSourcesOnce()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Shown", Entry(1001, 1, -1f), Entry(1002, 1, 1f)), TickIsland(10, 2, "A", Entry(1, 1, 1f)), TickIsland(10, 3, "B", Entry(1, 1, 1f))));
        var withRoutes = WithRoutes(state,
                                    TradeRoute(1,
                                               "Delivers",
                                               0,
                                               0,
                                               GoodsStation(10, 3, [1001, 1001], []),
                                               GoodsStation(10, 1, [1001], [1001, 1001, 1002]),
                                               GoodsStation(10, 2, [1001], []),
                                               GoodsStation(10, 3, [1001], []),
                                               GoodsStation(10, 1, [], [1001])),
                                    TradeRoute(2, "Only loads", 0, 0, GoodsStation(10, 1, [1001], []), GoodsStation(10, 2, [], [1001])),
                                    TradeRoute(3, "Unsourced", 0, 0, GoodsStation(10, 1, [1001], [1001])));

        // Act
        var view = ProfileViewBuilder.Build(withRoutes, null, null, new IslandKey(10, 1, 0), true);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("1 from 10/3/0,10/2/0", "3 from "), DescribeDeliveries(view, 1001), "Each delivering route should be named once with its other loading islands once in station order");
        Assert.IsEmpty(DescribeDeliveries(view, 1002), "A good not in deficit should have no delivery");
    }

    /// <summary>
    /// A source of a delivery is the stop of its route's own stations, under the island name string of the state, and the
    /// route is the view's own.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void ProfileViewBuilderDeliverySourcesShareStopsAndNames()
    {
        // Arrange
        var name = string.Concat("Sep", "at");
        var state = CreateState(CreateTick(TickIsland(10, 1, "Shown", Entry(1001, 1, -1f))), ListedIsland(10, 2, name));
        var withRoutes = WithRoutes(state, TradeRoute(1, "R", 0, 0, GoodsStation(10, 2, [1001], []), GoodsStation(10, 1, [], [1001])));

        // Act
        var view = ProfileViewBuilder.Build(withRoutes, null, null, new IslandKey(10, 1, 0), true);

        // Assert
        var delivery = view.TradeRoutes?.Deliveries?[1001].Single();

        Assert.IsNotNull(delivery, "The good in deficit should be delivered, or the test would prove less");
        Assert.AreSame(view.TradeRoutes!.Routes.Single(), delivery.Route, "The delivery should hold the route of the view");
        Assert.AreSame(delivery.Route.Stations[0], delivery.Islands.Single(), "The source should be the stop of the route's own stations");
        Assert.AreSame(name, delivery.Islands.Single().Name, "The source should be named by the state's string, not a copy");
    }

    /// <summary>
    /// A route that loads a good at the shown island takes it away whatever the balance of the good: in deficit, with a delta
    /// of zero, in surplus and without a delta.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void ProfileViewBuilderOutgoingDeliveryIgnoresBalance()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Shown", Entry(1001, 1, -1f), Entry(1002, 1, 0f), Entry(1003, 1, 1f), Entry(1004, 1, null)), TickIsland(10, 2, "A", Entry(1, 1, 1f))));
        var withRoutes = WithRoutes(state, TradeRoute(1, "R", 0, 0, GoodsStation(10, 1, [1001, 1002, 1003, 1004], []), GoodsStation(10, 2, [], [1001, 1002, 1003, 1004])));

        // Act
        var view = ProfileViewBuilder.Build(withRoutes, null, null, new IslandKey(10, 1, 0), true);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("1 to 10/2/0", "1 to 10/2/0", "1 to 10/2/0", "1 to 10/2/0"), [.. Enumerable.Range(1001, 4).SelectMany(product => DescribeDestinations(view, product))], "Each good should be taken away by the route, whatever its balance");
    }

    /// <summary>
    /// A route that loads a good at the shown island is named once, with each other island that unloads it once in station
    /// order: the shown island is no destination, and a route no other island unloads the good for has no destination.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void ProfileViewBuilderOutgoingDeliveryNamesIslandsOnce()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Shown", Entry(1001, 1, 1f)), TickIsland(10, 2, "A", Entry(1, 1, 1f)), TickIsland(10, 3, "B", Entry(1, 1, 1f))));
        var withRoutes = WithRoutes(state,
                                    TradeRoute(1,
                                               "Takes",
                                               0,
                                               0,
                                               GoodsStation(10, 3, [], [1001, 1001]),
                                               GoodsStation(10, 1, [1001, 1001], [1001]),
                                               GoodsStation(10, 2, [], [1001]),
                                               GoodsStation(10, 3, [], [1001]),
                                               GoodsStation(10, 1, [1001], [])),
                                    TradeRoute(2, "Nowhere", 0, 0, GoodsStation(10, 1, [1001], [1001])));

        // Act
        var view = ProfileViewBuilder.Build(withRoutes, null, null, new IslandKey(10, 1, 0), true);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("1 to 10/3/0,10/2/0", "2 to "), DescribeDestinations(view, 1001), "Each taking route should be named once with its other unloading islands once in station order");
    }

    /// <summary>
    /// Only a route that loads the good at the shown island takes it away, not one that only unloads it there.
    /// </summary>
    [TestMethod]
    [TestCategory("AC4")]
    public void ProfileViewBuilderOutgoingDeliveryNeedsLoadHere()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Shown", Entry(1001, 1, 1f)), TickIsland(10, 2, "A", Entry(1, 1, 1f))));
        var withRoutes = WithRoutes(state,
                                    TradeRoute(1, "Only unloads", 0, 0, GoodsStation(10, 2, [1001], [1001]), GoodsStation(10, 1, [], [1001])),
                                    TradeRoute(2, "Loads", 0, 0, GoodsStation(10, 1, [1001], []), GoodsStation(10, 2, [], [1001])));

        // Act
        var view = ProfileViewBuilder.Build(withRoutes, null, null, new IslandKey(10, 1, 0), true);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("2 to 10/2/0"), DescribeDestinations(view, 1001), "Only the route that loads the good here should take it away");
    }

    /// <summary>
    /// A good loaded here that has no row (the tick lacks it, or it is past the shown rows) has no destination, and the rows
    /// stay as they are.
    /// </summary>
    [TestMethod]
    [TestCategory("AC9")]
    public void ProfileViewBuilderOutgoingDeliveryOnlyForShownRows()
    {
        // Arrange
        var entries = Enumerable.Range(1, ProfileView.MaxRows + 1).Select(product => Entry(product, 1, 1f)).ToArray();
        var state = CreateState(CreateTick(TickIsland(10, 1, "Shown", entries), TickIsland(10, 2, "A", Entry(1, 1, 1f))));
        int[] loaded = [1, ProfileView.MaxRows + 1, 9999];
        var withRoutes = WithRoutes(state, TradeRoute(1, "R", 0, 0, GoodsStation(10, 1, loaded, []), GoodsStation(10, 2, [], loaded)));

        List<int> expected = [1];

        // Act
        var view = ProfileViewBuilder.Build(withRoutes, null, null, new IslandKey(10, 1, 0), true);

        // Assert
        Assert.AreSequenceEqual(expected, [.. view.TradeRoutes?.OutgoingDeliveries?.Keys ?? []], "Only the shown good should have a destination");
        Assert.HasCount(ProfileView.MaxRows, view.Rows, "No row should be added for a good loaded here");
    }

    /// <summary>
    /// A destination of a good taken away is the stop of its route's own stations, under the island name string of the state,
    /// and the route is the view's own.
    /// </summary>
    [TestMethod]
    [TestCategory("AC10")]
    public void ProfileViewBuilderOutgoingDeliverySharesStopsAndNames()
    {
        // Arrange
        var name = string.Concat("Sep", "at");
        var state = CreateState(CreateTick(TickIsland(10, 1, "Shown", Entry(1001, 1, 1f))), ListedIsland(10, 2, name));
        var withRoutes = WithRoutes(state, TradeRoute(1, "R", 0, 0, GoodsStation(10, 1, [1001], []), GoodsStation(10, 2, [], [1001])));

        // Act
        var view = ProfileViewBuilder.Build(withRoutes, null, null, new IslandKey(10, 1, 0), true);

        // Assert
        var delivery = view.TradeRoutes?.OutgoingDeliveries?[1001].Single();

        Assert.IsNotNull(delivery, "The good should be taken away, or the test would prove less");
        Assert.AreSame(view.TradeRoutes!.Routes.Single(), delivery.Route, "The destination should hold the route of the view");
        Assert.AreSame(delivery.Route.Stations[1], delivery.Islands.Single(), "The destination should be the stop of the route's own stations");
        Assert.AreSame(name, delivery.Islands.Single().Name, "The destination should be named by the state's string, not a copy");
    }

    /// <summary>
    /// The routes and islands of both columns together are at most the goods the set loads and unloads, station by station,
    /// also with every good repeated at its station; in this set each is named by one of the columns.
    /// </summary>
    [TestMethod]
    [TestCategory("AC10")]
    public void ProfileViewBuilderDeliveriesStayWithinGoodsOfSet()
    {
        // Arrange
        int[] repeated = [1001, 1001, 1002, 1002];
        var state = CreateState(CreateTick(TickIsland(10, 1, "Shown", Entry(1001, 1, -1f), Entry(1002, 1, -1f)), TickIsland(10, 2, "A", Entry(1, 1, 1f))));
        var withRoutes = WithRoutes(state,
                                    TradeRoute(1, "A", 0, 0, GoodsStation(10, 1, repeated, repeated), GoodsStation(10, 2, repeated, repeated)),
                                    TradeRoute(2, "B", 0, 0, GoodsStation(10, 1, repeated, repeated), GoodsStation(10, 2, repeated, repeated)));

        // Act
        var view = ProfileViewBuilder.Build(withRoutes, null, null, new IslandKey(10, 1, 0), true);

        // Assert
        var incoming = view.TradeRoutes?.Deliveries?.Values.AsEnumerable() ?? [];
        var outgoing = view.TradeRoutes?.OutgoingDeliveries?.Values.AsEnumerable() ?? [];
        var named = incoming.Concat(outgoing).SelectMany(deliveries => deliveries).Sum(delivery => 1 + delivery.Islands.Count);

        // 2 routes x 2 stations x (2 distinct loads + 2 distinct unloads)
        Assert.AreEqual(16, named, "Each route and island named should stand for a different good of a station");
    }

    /// <summary>
    /// On the trade routes page's view, each route holds the distinct product GUIDs its stations load or unload in station
    /// order without GUID 0, and the set holds one good per distinct GUID with its name, fallback and stored icon.
    /// </summary>
    [TestMethod]
    [TestCategory("AC5")]
    public void ProfileViewBuilderTradeRoutesHoldDistinctGoods()
    {
        // Arrange
        var catalog = CreateCatalog(GoodEntry(1001, "Bread", "Brot", StoredIcon), GoodEntry(1002, "Fish", "Fisch", MissingIcon));
        var state = CreateState(CreateTick(TickIsland(10, 1, "A", Entry(1, 1, 1f)), TickIsland(10, 2, "B", Entry(1, 1, 1f))));
        var withRoutes = WithRoutes(state,
                                    TradeRoute(1, "Carries", 0, 0, GoodsStation(10, 1, [1002, 0, 1001], [1003]), GoodsStation(10, 2, [1001], [1004, 1002])),
                                    TradeRoute(2, "Empty", 0, 0, GoodsStation(10, 1, [0], [])),
                                    TradeRoute(3, "Unloads", 0, 0, GoodsStation(10, 2, [], [1005, 1003, 1005])));

        // Act
        var view = ProfileViewBuilder.Build(withRoutes,
                                            catalog,
                                            new HashSet<string>(StringComparer.Ordinal)
                                            {
                                                MissingIcon
                                            },
                                            null,
                                            true);

        // Assert
        var shown = view.TradeRoutes;

        Assert.IsNotNull(shown, "The view should carry the trade routes, or the test would prove less");
        Assert.AreSequenceEqual(PageTestHost.Expect("1002,1001,1003,1004", string.Empty, "1005,1003"), [.. shown.Routes.Select(route => string.Join(',', route.Goods))], "Each route should hold its distinct goods in station order without GUID 0");

        string[] expected = [
                                $"1001 Bread|Brot {StoredIcon}",
                                "1002 Fish|Fisch <none>",
                                "1003 Good 1003|Ware 1003 <none>",
                                "1004 Good 1004|Ware 1004 <none>",
                                "1005 Good 1005|Ware 1005 <none>"
                            ];

        Assert.AreSequenceEqual(expected, [.. shown.Goods.OrderBy(good => good.ProductGuid).Select(good => $"{good.ProductGuid} {good.Name.English}|{good.Name.German} {good.IconReference ?? "<none>"}")], "The set should hold one good per distinct GUID with its name and stored icon");
    }

    /// <summary>
    /// The island page's view holds all goods of the routes that stop at the island, also those handled only at other
    /// islands, and none of a route that does not stop there.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void ProfileViewBuilderIslandTradeRoutesHoldAllGoodsOfStoppingRoutes()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "A", Entry(1, 1, 1f)), TickIsland(10, 2, "B", Entry(1, 1, 1f))));
        var withRoutes = WithRoutes(state,
                                    TradeRoute(1, "Stops", 0, 0, GoodsStation(10, 1, [1001], []), GoodsStation(10, 2, [1002, 0], [1003])),
                                    TradeRoute(2, "Elsewhere", 0, 0, GoodsStation(10, 2, [1004], [])));

        // Act
        var view = ProfileViewBuilder.Build(withRoutes, null, null, new IslandKey(10, 1, 0), true);

        // Assert
        var shown = view.TradeRoutes;

        Assert.IsNotNull(shown, "The view should carry the trade routes, or the test would prove less");
        Assert.AreSequenceEqual(PageTestHost.Expect("1001,1002,1003"), [.. shown.Routes.Select(route => string.Join(',', route.Goods))], "The stopping route should hold all its goods");
        Assert.AreSequenceEqual(PageTestHost.Expect("1001", "1002", "1003"), [.. shown.Goods.Select(good => good.ProductGuid).Order().Select(product => product.ToString(CultureInfo.InvariantCulture))], "The set should hold the goods of the stopping routes only");
    }

    /// <summary>
    /// Whether the profile has goods is decided on the whole set, without GUID 0, loads and unloads alike.
    /// </summary>
    /// <param name="set">The routes of the set: none, zero, elsewhere, unloads or noRoute</param>
    /// <param name="expected">Whether the set has goods</param>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow("none", false)]
    [DataRow("zero", false)]
    [DataRow("elsewhere", true)]
    [DataRow("unloads", true)]
    [DataRow("noRoute", false)]
    public void ProfileViewBuilderHasGoodsDecidesOnWholeSet(string set, bool expected)
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "A", Entry(1, 1, 1f)), TickIsland(10, 2, "B", Entry(1, 1, 1f))));
        var routes = set switch
                     {
                         "none" => [TradeRoute(1, "R", 0, 0, GoodsStation(10, 1, [], []))],
                         "zero" => [TradeRoute(1, "R", 0, 0, GoodsStation(10, 1, [0], [0]))],
                         "elsewhere" => [TradeRoute(1, "R", 0, 0, GoodsStation(10, 1, [], [])), TradeRoute(2, "E", 0, 0, GoodsStation(10, 2, [1001], []))],
                         "unloads" => [TradeRoute(1, "R", 0, 0, GoodsStation(10, 1, [], [1001]))],
                         _ => Array.Empty<ContractTradeRoute>()
                     };

        // Act
        var view = ProfileViewBuilder.Build(WithRoutes(state, routes), null, null, new IslandKey(10, 1, 0), true);

        // Assert
        Assert.AreEqual(expected, view.TradeRoutes?.HasGoods, "The whole set should decide whether there are goods");
    }

    /// <summary>
    /// The goods in deficit of an island and its region leave out the covered deficits, and only a row in deficit of a
    /// covered good on its island is marked.
    /// </summary>
    [TestMethod]
    [TestCategory("AC10")]
    public void ProfileViewBuilderCoveredDeficitsLeaveFigures()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Isle A", Entry(1, 1, -1f), Entry(1, 1, 0.5f), Entry(2, 1, -1f)),
                                           TickIsland(10, 2, "Isle B", Entry(1, 1, -1f))));
        var shown = new IslandKey(10, 1, 0);
        var coverage = new DeficitCoverage([(shown, 1)]);
        var request = new ProfileViewRequest
                      {
                          Island = shown,
                          HasCoverage = true,
                          Goods = new GoodsRequest(1)
                      };

        // Act
        var view = ProfileViewBuilder.Build(state, null, null, request, coverage);

        // Assert
        var region = view.Regions.Single();
        var islands = region.Islands.OrderBy(island => island.Key.IslandId).Select(island => $"{island.Key.IslandId}:{island.Figures?.GoodsInDeficit}");
        var rows = view.Rows.Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.ProductGuid} {row.Delta} {row.IsCovered}")).Order(StringComparer.Ordinal);
        var goods = view.Goods?.Result?.Regions.SelectMany(item => item.Islands).OrderBy(row => row.Key.IslandId).Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.Key.IslandId} {row.Delta} {row.IsCovered}")) ?? [];

        Assert.AreEqual("1:1,2:1", string.Join(',', islands), "Only the deficit not covered should count per island");
        Assert.AreEqual(2, region.Figures?.GoodsInDeficit, "The region should count the deficits not covered");
        Assert.AreSequenceEqual(["1 -1 True", "1 0.5 False", "2 -1 False"], rows.ToList(), "Only the deficit row of the covered good should be marked");
        Assert.AreSequenceEqual(["1 -1 True", "2 -1 False"], goods.ToList(), "The goods search should mark the covered island");
    }

    /// <summary>
    /// The recorded sample holds 165 deficits in the latest entries of its islands, and the routes cover 40 of them.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC14")]
    public async Task ProfileViewBuilderFixtureCoversFortyDeficits()
    {
        // Arrange
        var state = await ReplayTradeRoutesStateAsync();
        var coverage = DeficitCoverageBuilder.Build(state);
        var request = new ProfileViewRequest
                      {
                          HasCoverage = true
                      };

        // Act
        var all = ProfileViewBuilder.Build(state, null, null, request, DeficitCoverage.None);
        var covered = ProfileViewBuilder.Build(state, null, null, request, coverage);

        // Assert
        Assert.AreEqual(165, all.Regions.Sum(region => region.Figures?.GoodsInDeficit), "Without coverage every deficit of the sample should count, or the figure below would prove less");
        Assert.AreEqual(125, covered.Regions.Sum(region => region.Figures?.GoodsInDeficit), "The 40 covered deficits should leave the figures");
    }

    /// <summary>
    /// A deficit the production at full output would meet marks its row and still counts in the figures of its island and
    /// region.
    /// </summary>
    [TestMethod]
    [TestCategory("AC8")]
    public void ProfileViewBuilderSufficientDeficitsStayInFigures()
    {
        // Arrange
        var state = CreateState(CreateTick(TickIsland(10, 1, "Isle A", PageTestHost.FullOutputEntry(1, 1f, 2f, 3f, 2f)),
                                           TickIsland(10, 2, "Isle B", PageTestHost.FullOutputEntry(1, 1f, 2f, 3f, 2f))));
        var request = new ProfileViewRequest
                      {
                          Island = new IslandKey(10, 1, 0),
                          HasCoverage = true
                      };

        // Act
        var view = ProfileViewBuilder.Build(state, null, null, request, DeficitCoverage.None);

        // Assert
        var region = view.Regions.Single();
        var islands = region.Islands.OrderBy(island => island.Key.IslandId).Select(island => $"{island.Key.IslandId}:{island.Figures?.GoodsInDeficit}");

        Assert.AreSequenceEqual(PageTestHost.Expect("True"), [.. view.Rows.Select(row => $"{row.IsSufficientAtFullProduction}")], "The row should be marked");
        Assert.AreEqual("1:1,2:1", string.Join(',', islands), "The marked deficit should count per island");
        Assert.AreEqual(2, region.Figures?.GoodsInDeficit, "The region should count the marked deficits");
    }

    /// <summary>
    /// In the latest entries of the recorded sample's islands 36 of the 165 deficits are met at full output, coverage left
    /// aside.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task ProfileViewBuilderFixtureMarksThirtySixDeficits()
    {
        // Arrange
        var state = await ReplayTradeRoutesStateAsync();
        var islands = state.LatestTick!.Islands.Select(island => new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex)).ToList();

        // Act
        var views = islands.ConvertAll(island => ProfileViewBuilder.Build(state, null, null, island, true));

        // Assert
        var rows = views.SelectMany(view => view.Rows).ToList();

        Assert.AreEqual(165, rows.Count(row => row.IsInDeficit), "The islands of the last tick should have 165 goods in deficit");
        Assert.AreEqual(36, rows.Count(row => row.IsSufficientAtFullProduction), "36 deficits should be met at full output");
    }

    /// <summary>
    /// Gives the catalog of the balance tests: sessions 10 and 20 form region 500, session 30 is a region of its own.
    /// </summary>
    /// <returns>The lookup</returns>
    private static PageCatalog CreateBalanceCatalog()
    {
        return CreateCatalog(RegionEntry(10, 500, "Latium", "Latium DE"), RegionEntry(20, 500, "Latium 2", "Latium 2 DE"), RegionEntry(30, 600, "Gallia", "Gallien"));
    }

    /// <summary>
    /// Gives the state of the balance tests: good 1 in deficit on session 10 and in surplus on session 20, good 2 in deficit
    /// on session 30.
    /// </summary>
    /// <returns>The state</returns>
    private static StoredProfileState CreateBalanceState()
    {
        return CreateState(CreateTick(TickIsland(10, 1, "Isle A", Entry(1, 1, -1f)), TickIsland(20, 1, "Isle B", Entry(1, 1, 3f)), TickIsland(30, 1, "Isle C", Entry(2, 1, -5f))));
    }

    /// <summary>
    /// Collects every unreachable object, so that a weak reference to one is cleared.
    /// </summary>
#pragma warning disable S1215 // The test checks that the view leaves the state collectable, which only a collection shows
    private static void CollectGarbage()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
#pragma warning restore S1215

    /// <summary>
    /// Builds a view of a state that only weak references reach afterwards.
    /// </summary>
    /// <param name="catalog">The catalog lookup</param>
    /// <returns>The view and weak references to the state and its latest tick</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (ProfileView View, WeakReference State, WeakReference Tick) BuildAndForget(PageCatalog catalog)
    {
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1", Entry(1, 1, -1f))));
        var view = ProfileViewBuilder.Build(state, catalog, new HashSet<string>(StringComparer.Ordinal), new IslandKey(10, 1, 0));

        return (view, new WeakReference(state), new WeakReference(state.LatestTick));
    }

    /// <summary>
    /// Builds a view with a goods request naming a carried good, of a state that only weak references reach afterwards.
    /// </summary>
    /// <param name="catalog">The catalog lookup</param>
    /// <returns>The view and weak references to the state and its latest tick</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (ProfileView View, WeakReference State, WeakReference Tick) BuildGoodsAndForget(PageCatalog catalog)
    {
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1", Entry(1, 1, -1f)), TickIsland(20, 1, "Island 2", Entry(2, 1, 1f))));
        var view = ProfileViewBuilder.Build(state, catalog, new HashSet<string>(StringComparer.Ordinal), null, false, null, new GoodsRequest(1));

        return (view, new WeakReference(state), new WeakReference(state.LatestTick));
    }

    /// <summary>
    /// Builds a view of a region page of a state that only weak references reach afterwards: good 1 in deficit on the first
    /// island, good 2 in surplus on the second.
    /// </summary>
    /// <param name="catalog">The catalog lookup</param>
    /// <param name="request">The region page asked for</param>
    /// <returns>The view and weak references to the state and its latest tick</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (ProfileView View, WeakReference State, WeakReference Tick) BuildRegionAndForget(PageCatalog catalog, RegionPageRequest request)
    {
        var state = CreateState(CreateTick(TickIsland(10, 1, "Island 1", Entry(1, 1, -1f)), TickIsland(10, 2, "Island 2", Entry(2, 1, 1f))));
        var view = ProfileViewBuilder.Build(state, catalog, new HashSet<string>(StringComparer.Ordinal), null, false, request, null);

        return (view, new WeakReference(state), new WeakReference(state.LatestTick));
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
    /// Gives the JSON of a catalog region entry.
    /// </summary>
    /// <param name="sessionGuid">The session GUID of the entry</param>
    /// <param name="regionGuid">The region GUID</param>
    /// <param name="english">The English name</param>
    /// <param name="german">The German name</param>
    /// <returns>The JSON</returns>
    private static string RegionEntry(int sessionGuid, int regionGuid, string english, string german)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{{\"guid\":{sessionGuid},\"kind\":\"region\",\"names\":{{\"de\":\"{german}\",\"en\":\"{english}\"}},\"regionGuid\":{regionGuid},\"regionTypes\":null,\"icon\":null}}");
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
    /// Creates a state of the test profile from its latest tick: the tick's islands are listed, and further listed islands
    /// the tick lacks.
    /// </summary>
    /// <param name="tick">The latest tick</param>
    /// <param name="others">The listed islands the tick lacks</param>
    /// <returns>The state</returns>
    private static StoredProfileState CreateState(ContractTick tick, params StoredIsland[] others)
    {
        var listed = tick.Islands.Select(island => ListedIsland(island.SessionGuid, island.IslandId, island.Name)).Concat(others).ToList();

        return new StoredProfileState
               {
                   Profile = new StoredProfile
                             {
                                 Id = _profileId,
                                 Name = "Profile 7f3c"
                             },
                   LatestTick = tick,
                   Islands = listed,
                   LatestTradeRoutes = null
               };
    }

    /// <summary>
    /// Creates a listed island.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="islandId">The island ID</param>
    /// <param name="name">The name</param>
    /// <returns>The island</returns>
    private static StoredIsland ListedIsland(int sessionGuid, byte islandId, string name)
    {
        return new StoredIsland
               {
                   SessionGuid = sessionGuid,
                   IslandId = islandId,
                   AreaIndex = 0,
                   Name = name
               };
    }

    /// <summary>
    /// Creates a tick of the test profile.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <returns>The tick</returns>
    private static ContractTick CreateTick(params ContractTickIsland[] islands)
    {
        return new ContractTick
               {
                   Id = Guid.NewGuid(),
                   ProfileId = _profileId,
                   ReceiveTime = _receiveTime,
                   GameTime = 3_600_000,
                   Islands = islands
               };
    }

    /// <summary>
    /// Creates an island of a tick with area index 0.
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
    /// Creates an entry with a building count and a delta; production 1.5, consumption 2.5, productivity 87.4.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="buildingCount">The building count</param>
    /// <param name="delta">The delta, or <see langword="null" /></param>
    /// <returns>The entry</returns>
    private static ContractTickEntry Entry(int productGuid, int buildingCount, float? delta)
    {
        return new ContractTickEntry
               {
                   ProductGuid = productGuid,
                   Generation = 1.5f,
                   Consumption = 2.5f,
                   Delta = delta,
                   PerfectGeneration = 1.75f,
                   PerfectConsumption = 2.25f,
                   BuildingCount = buildingCount,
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
    /// Describes the regions of a view, ordered by GUID: GUID, kind, sessions and island keys.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeRegions(ProfileView view)
    {
        return [.. view.Regions.OrderBy(region => region.RegionGuid).Select(region => $"{region.RegionGuid} {(region.IsSession ? "session" : "region")} [{string.Join(',', region.SessionGuids)}] islands {string.Join(',', region.Islands.Select(island => DescribeKey(island.Key)).Order(StringComparer.Ordinal))}")];
    }

    /// <summary>
    /// Describes the islands of a region, ordered by key: key, name and figures.
    /// </summary>
    /// <param name="region">The region</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeIslands(RegionView region)
    {
        return [.. region.Islands.OrderBy(island => island.Key.SessionGuid).ThenBy(island => island.Key.IslandId).ThenBy(island => island.Key.AreaIndex).Select(island => $"{DescribeKey(island.Key)} {island.Name} {DescribeFigures(island.Figures)}")];
    }

    /// <summary>
    /// Describes key figures.
    /// </summary>
    /// <param name="figures">The figures, or <see langword="null" /></param>
    /// <returns>The text</returns>
    private static string DescribeFigures(KeyFigures? figures)
    {
        return figures is null
                   ? NoFigures
                   : $"buildings {figures.Buildings} produced {figures.ProducedGoods} deficit {figures.GoodsInDeficit}";
    }

    /// <summary>
    /// Describes the rows of a view, ordered by product GUID.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeRows(ProfileView view)
    {
        return [.. view.Rows.OrderBy(row => row.ProductGuid).Select(row => $"{row.ProductGuid} {DescribeName(row.Name)} icon {row.IconReference ?? "<none>"} production {DescribeValue(row.Production)} consumption {DescribeValue(row.Consumption)} delta {DescribeValue(row.Delta)} buildings {row.Buildings} productivity {DescribeValue(row.Productivity)}")];
    }

    /// <summary>
    /// Describes a value of a row in its shortest round-trip form.
    /// </summary>
    /// <param name="value">The value, or <see langword="null" /></param>
    /// <returns>The text</returns>
    private static string DescribeValue(float? value)
    {
        return value?.ToString(CultureInfo.InvariantCulture) ?? "null";
    }

    /// <summary>
    /// Describes a shown name as its English and its German form.
    /// </summary>
    /// <param name="name">The name</param>
    /// <returns>The text</returns>
    private static string DescribeName(ShownName name)
    {
        return $"{name.English} | {name.German}";
    }

    /// <summary>
    /// Creates a trade route in folder <c>F</c> with one ship and no minor problems.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="name">The name</param>
    /// <param name="majorProblems">The major problems</param>
    /// <param name="lostShips">The lost ships</param>
    /// <param name="stations">The stations</param>
    /// <returns>The route</returns>
    private static ContractTradeRoute TradeRoute(int id, string name, int majorProblems, int lostShips, params ContractTradeRouteStation[] stations)
    {
        return new ContractTradeRoute
               {
                   Id = id,
                   Name = name,
                   Folder = "F",
                   MajorProblems = majorProblems,
                   MinorProblems = 0,
                   Ships = 1,
                   LostShips = lostShips,
                   Stations = stations
               };
    }

    /// <summary>
    /// Creates a station of a trade route in area 0.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="islandId">The island ID</param>
    /// <returns>The station</returns>
    private static ContractTradeRouteStation Station(int sessionGuid, byte islandId)
    {
        return new ContractTradeRouteStation
               {
                   SessionGuid = sessionGuid,
                   IslandId = islandId,
                   AreaIndex = 0,
                   Loads = [],
                   Unloads = []
               };
    }

    /// <summary>
    /// Describes the trade routes of a view in their order: ID, name, folder, counts and stops with their names.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The lines, or one line naming their absence</returns>
    private static List<string> DescribeTradeRoutes(ProfileView view)
    {
        return view.TradeRoutes is { } tradeRoutes
                   ? [.. tradeRoutes.Routes.Select(route => $"{route.Id} {route.Name} folder {route.Folder} major {route.MajorProblems} minor {route.MinorProblems} ships {route.Ships} lost {route.LostShips} stops {string.Join(", ", route.Stations.Select(stop => $"{DescribeKey(stop.Island)} {stop.Name ?? "<no name>"}"))}")]
                   : ["<no trade routes>"];
    }

    /// <summary>
    /// Describes an island key.
    /// </summary>
    /// <param name="key">The key</param>
    /// <returns>The text</returns>
    private static string DescribeKey(IslandKey key)
    {
        return $"{key.SessionGuid}/{key.IslandId}/{key.AreaIndex}";
    }

    /// <summary>
    /// Describes an efficiency: region GUID, sessions, the rows by island key and product GUID, the row count and the number
    /// of islands.
    /// </summary>
    /// <param name="efficiency">The efficiency, or <see langword="null" /></param>
    /// <returns>The text</returns>
    private static string DescribeEfficiency(RegionEfficiencyView? efficiency)
    {
        if (efficiency is null)
        {
            return "<none>";
        }

        var rows = string.Join(',', efficiency.Rows.Select(row => $"{DescribeKey(row.Island)}:{row.ProductGuid}").Order(StringComparer.Ordinal));

        return $"{efficiency.Region.RegionGuid} [{string.Join(',', efficiency.Region.SessionGuids)}] rows {rows} count {efficiency.RowCount} islands {efficiency.Islands.Count}";
    }

    /// <summary>
    /// Describes an economics: region GUID, sessions, the rows by island key and product GUID, the row count and the number of
    /// islands.
    /// </summary>
    /// <param name="economics">The economics, or <see langword="null" /></param>
    /// <returns>The text</returns>
    private static string DescribeEconomics(RegionEconomicsView? economics)
    {
        if (economics is null)
        {
            return "<none>";
        }

        var rows = string.Join(',', economics.Rows.Select(row => $"{DescribeKey(row.Island)}:{row.ProductGuid}").Order(StringComparer.Ordinal));

        return $"{economics.Region.RegionGuid} [{string.Join(',', economics.Region.SessionGuids)}] rows {rows} count {economics.RowCount} islands {economics.Islands.Count}";
    }

    /// <summary>
    /// Creates an entry of <see cref="Entry" /> with one building, delta 1 and one workforce amount.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="workforceGuid">The workforce GUID</param>
    /// <param name="amount">The workforce amount</param>
    /// <returns>The entry</returns>
    private static ContractTickEntry WorkforceEntry(int productGuid, int workforceGuid, int amount)
    {
        var entry = Entry(productGuid, 1, 1f);

        return new ContractTickEntry
               {
                   ProductGuid = entry.ProductGuid,
                   Generation = entry.Generation,
                   Consumption = entry.Consumption,
                   Delta = entry.Delta,
                   PerfectGeneration = entry.PerfectGeneration,
                   PerfectConsumption = entry.PerfectConsumption,
                   BuildingCount = entry.BuildingCount,
                   Maintenance = entry.Maintenance,
                   Income = entry.Income,
                   Profit = entry.Profit,
                   SummedProductivity = entry.SummedProductivity,
                   AverageProductivity = entry.AverageProductivity,
                   WorkforceAmounts = new Dictionary<int, int>
                                      {
                                          [workforceGuid] = amount
                                      },
                   BuildingAmounts = entry.BuildingAmounts
               };
    }

    /// <summary>
    /// Describes a workforce: region GUID, sessions, the types with their region totals in column order, the islands by key
    /// with their sums, the type count and the drill-down's cell and rows.
    /// </summary>
    /// <param name="workforce">The workforce, or <see langword="null" /></param>
    /// <returns>The text</returns>
    private static string DescribeWorkforce(RegionWorkforceView? workforce)
    {
        if (workforce is null)
        {
            return "<none>";
        }

        var types = string.Join(',', workforce.Types.Select(type => string.Create(CultureInfo.InvariantCulture, $"{type.WorkforceGuid}:{type.Total}")));
        var islands = string.Join(',', workforce.Islands.Select(island => $"{DescribeKey(island.Key)}:{string.Join('/', island.Amounts.Select(amount => amount.ToString(CultureInfo.InvariantCulture)))}").Order(StringComparer.Ordinal));
        var selected = workforce.Selected is { } drillDown
                           ? string.Create(CultureInfo.InvariantCulture, $"{DescribeKey(drillDown.Cell.Island)}:{drillDown.Cell.WorkforceGuid} rows {string.Join(',', drillDown.Rows.Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.ProductGuid}:{row.Amount}")))}")
                           : "<none>";

        return string.Create(CultureInfo.InvariantCulture, $"{workforce.Region.RegionGuid} [{string.Join(',', workforce.Region.SessionGuids)}] types {types} islands {islands} count {workforce.TypeCount} selected {selected}");
    }

    /// <summary>
    /// Gives a state with a set of trade routes.
    /// </summary>
    /// <param name="state">The state</param>
    /// <param name="routes">The routes of the set</param>
    /// <returns>The state with the set</returns>
    private static StoredProfileState WithRoutes(StoredProfileState state, params ContractTradeRoute[] routes)
    {
        return new StoredProfileState
               {
                   Profile = state.Profile,
                   LatestTick = state.LatestTick,
                   Islands = state.Islands,
                   LatestTradeRoutes = new ContractTradeRoutes
                                       {
                                           Id = Guid.NewGuid(),
                                           ProfileId = _profileId,
                                           ReceiveTime = _receiveTime,
                                           Routes = routes
                                       }
               };
    }

    /// <summary>
    /// Creates a station of a trade route in area 0 with its goods.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="islandId">The island ID</param>
    /// <param name="loads">The products loaded</param>
    /// <param name="unloads">The products unloaded</param>
    /// <returns>The station</returns>
    private static ContractTradeRouteStation GoodsStation(int sessionGuid, byte islandId, IReadOnlyList<int> loads, IReadOnlyList<int> unloads)
    {
        return new ContractTradeRouteStation
               {
                   SessionGuid = sessionGuid,
                   IslandId = islandId,
                   AreaIndex = 0,
                   Loads = loads,
                   Unloads = unloads
               };
    }

    /// <summary>
    /// Describes the route counts of the islands of a view as island ID and count, ordered by island ID.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeRouteCounts(ProfileView view)
    {
        return [.. view.Regions.SelectMany(region => region.Islands).OrderBy(island => island.Key.IslandId).Select(island => $"{island.Key.IslandId}:{island.TradeRouteCount}")];
    }

    /// <summary>
    /// Gives the deliveries of each good in deficit among the rows of a view, an empty list for a good nothing delivers.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The deliveries per good in deficit</returns>
    private static IEnumerable<IReadOnlyList<RouteDelivery>> DeliveriesOfDeficits(ProfileView view)
    {
        return view.Rows.Where(row => row.IsInDeficit).Select(row => view.TradeRoutes?.Deliveries?.GetValueOrDefault(row.ProductGuid) ?? []);
    }

    /// <summary>
    /// Describes the deliveries of a good, ordered by route ID, each with its sources in their order.
    /// </summary>
    /// <param name="view">The view</param>
    /// <param name="productGuid">The product GUID</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeDeliveries(ProfileView view, int productGuid)
    {
        return DescribeRouteIslands(view.TradeRoutes?.Deliveries?.GetValueOrDefault(productGuid), "from");
    }

    /// <summary>
    /// Describes the routes that take a good away, ordered by route ID, each with its destinations in their order.
    /// </summary>
    /// <param name="view">The view</param>
    /// <param name="productGuid">The product GUID</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeDestinations(ProfileView view, int productGuid)
    {
        return DescribeRouteIslands(view.TradeRoutes?.OutgoingDeliveries?.GetValueOrDefault(productGuid), "to");
    }

    /// <summary>
    /// Describes routes of a good, ordered by route ID, each with its islands in their order.
    /// </summary>
    /// <param name="deliveries">The routes, or <see langword="null" /></param>
    /// <param name="word">The word between the route and its islands</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeRouteIslands(IReadOnlyList<RouteDelivery>? deliveries, string word)
    {
        return [.. (deliveries ?? []).OrderBy(delivery => delivery.Route.Id).Select(delivery => $"{delivery.Route.Id} {word} {string.Join(',', delivery.Islands.Select(stop => DescribeKey(stop.Island)))}")];
    }

    /// <summary>
    /// Replays the trade-routes fixture into a state: the latest tick, every island of the ticks and the last trade routes.
    /// </summary>
    /// <returns>The state</returns>
    private async Task<StoredProfileState> ReplayTradeRoutesStateAsync()
    {
        var clock = new PipeReplayClock(DateTimeOffset.UnixEpoch);
        var stamp = DateTimeOffset.UnixEpoch;

        using var replay = new PipeReplayStream(File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Pipe", "protocol-3-trade-routes.jsonl")), PipeReplaySpeed.Maximum, clock, TimeProvider.System);
        using var assembler = new PipeTickAssembler(new PipeMessageReader(replay), clock, (_, readStamp) => stamp = readStamp);

        var ticks = new List<ContractTick>();
        var routes = new List<ContractTradeRoutes>();
        var result = await assembler.ReadAsync(TestContext.CancellationToken);

        while (result.Kind != PipeTickResultKind.EndOfStream)
        {
            ticks.AddRange(result.Tick is { } tick ? [ContractMessageConverter.ToTick(tick, _profileId)] : []);
            routes.AddRange(result.TradeRoutes is { } set ? [ContractMessageConverter.ToTradeRoutes(set, _profileId, stamp)] : []);

            result = await assembler.ReadAsync(TestContext.CancellationToken);
        }

        var islands = ticks.SelectMany(tick => tick.Islands).Select(island => ListedIsland(island.SessionGuid, island.IslandId, island.Name)).DistinctBy(island => (island.SessionGuid, island.IslandId, island.AreaIndex)).ToList();

        return new StoredProfileState
               {
                   Profile = new StoredProfile
                             {
                                 Id = _profileId,
                                 Name = "Profile 7f3c"
                             },
                   LatestTick = ticks[^1],
                   Islands = islands,
                   LatestTradeRoutes = routes[^1]
               };
    }

    #endregion // Methods
}