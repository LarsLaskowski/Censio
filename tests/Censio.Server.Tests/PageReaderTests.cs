using System.Globalization;
using System.Text;

using Censio.Companion.Core;
using Censio.Contracts;
using Censio.Pipe;
using Censio.Server.Data;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="PageReader" />: over a <see cref="FakeProfileStateSource" /> for the one read at a time, and over a
/// real <see cref="ServerState" /> fed with the pipe fixture <c>long-session.jsonl</c> for the views of AC1.
/// </summary>
[TestClass]
public sealed class PageReaderTests : IDisposable
{
    #region Constants

    /// <summary>
    /// The text of an island without values, in the descriptions.
    /// </summary>
    private const string NoValues = "<no values>";

    /// <summary>
    /// The region GUID the catalog of the merge test gives two of the fixture's sessions.
    /// </summary>
    private const int MergedRegionGuid = 900001;

    /// <summary>
    /// The product GUID of a good that islands of all three regions of the fixture carry in its last tick with data
    /// (found by a scratch run; the goods search test asserts it as a precondition).
    /// </summary>
    private const int FixtureGood = 2069;

    /// <summary>
    /// The session GUID of the fixture whose efficiency the fixture test reads: 13 islands, 389 rows in the last tick with
    /// data (found by a scratch run; the test asserts the kinds of rows it needs as a precondition).
    /// </summary>
    private const int FixtureSession = 3245;

    /// <summary>
    /// The end of the description of a row without an efficiency.
    /// </summary>
    private const string NoEfficiency = "efficiency none";

    /// <summary>
    /// How long a test waits for a read that must not start.
    /// </summary>
    private const int NegativeWaitMilliseconds = 200;

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The longest the test waits for a read.
    /// </summary>
    private static readonly TimeSpan _waitBound = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The profile the fixture's ticks are stored for.
    /// </summary>
    private static readonly Guid _fixtureProfile = new("7e57f1c7-0000-4000-8000-000000000001");

    /// <summary>
    /// The disposables of the running test.
    /// </summary>
    private readonly List<IDisposable> _disposables = [];

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="PageReaderTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public PageReaderTests(TestContext testContext)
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
    /// Pages that read profiles not held at the same time cause one source read at a time: while the first read is in
    /// flight no other starts, and every page gets its view afterwards.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    [TestCategory("AC5")]
    public async Task PageReaderNotHeldReadsOneAtATime()
    {
        // Arrange
        var source = CreateSource(true);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        source.Store(first, StoredRead(CreateState(first)));
        source.Store(second, StoredRead(CreateState(second)));

        var reader = new PageReader(source);
        var firstRead = reader.ReadAsync(first, null, TestContext.CancellationToken);

        await source.WaitForReadAsync(_waitBound, TestContext.CancellationToken);

        // Act
        var secondRead = reader.ReadAsync(second, null, TestContext.CancellationToken);
        var thirdRead = reader.ReadAsync(first, null, TestContext.CancellationToken);

        // A read that wrongly passes the gate starts on a pool thread, so it gets time to show up
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        var readsWhileFirstInFlight = source.Reads.Count;

        source.ReleaseReads();

        var reads = await Task.WhenAll(firstRead, secondRead, thirdRead).WaitAsync(_waitBound, TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(1, readsWhileFirstInFlight, "No read should start while the first is in flight");
        Assert.AreEqual(1, source.MaxActive, "At most one read should be in flight at a time");
        Assert.AreSequenceEqual([first, second, first], source.Reads.ToList(), "The source should be read in the order the reads were asked for");
        Assert.AreSequenceEqual([first, second, first], reads.Select(read => read.View?.ProfileId ?? Guid.Empty).ToList(), "Every page should get the view of its profile");
    }

    /// <summary>
    /// A profile held while a page checks it but evicted at the check is read inside the gate: its read waits for the read
    /// in flight.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    [TestCategory("AC5")]
    public async Task PageReaderEvictedBetweenCheckAndReadReadsInsideGate()
    {
        // Arrange
        var source = CreateSource(true);
        var first = Guid.NewGuid();
        var evicted = Guid.NewGuid();

        source.Store(first, StoredRead(CreateState(first)));
        source.Hold(CreateState(evicted));
        source.Store(evicted, StoredRead(CreateState(evicted)));
        source.EvictOnCheck(evicted);

        var reader = new PageReader(source);
        var firstRead = reader.ReadAsync(first, null, TestContext.CancellationToken);

        await source.WaitForReadAsync(_waitBound, TestContext.CancellationToken);

        // Act
        var evictedRead = reader.ReadAsync(evicted, null, TestContext.CancellationToken);

        // A read that wrongly passes the gate starts on a pool thread, so it gets time to show up
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        var readsWhileFirstInFlight = source.Reads.Count;

        source.ReleaseReads();

        var reads = await Task.WhenAll(firstRead, evictedRead).WaitAsync(_waitBound, TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(1, readsWhileFirstInFlight, "The evicted profile's read should wait for the read in flight");
        Assert.AreSequenceEqual([first, evicted], source.Reads.ToList(), "The evicted profile should be read after the first");
        Assert.AreEqual(1, source.MaxActive, "At most one read should be in flight at a time");
        Assert.AreEqual(evicted, reads[1].View?.ProfileId, "The page should get the view of the evicted profile");
    }

    /// <summary>
    /// A held profile is built from its held state without a source read and without waiting for a read in flight.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task PageReaderHeldProfileReadsWithoutWaiting()
    {
        // Arrange
        var source = CreateSource(true);
        var first = Guid.NewGuid();
        var held = Guid.NewGuid();

        source.Store(first, StoredRead(CreateState(first)));
        source.Hold(CreateState(held));

        var reader = new PageReader(source);
        var firstRead = reader.ReadAsync(first, null, TestContext.CancellationToken);

        await source.WaitForReadAsync(_waitBound, TestContext.CancellationToken);

        // Act
        var heldRead = await reader.ReadAsync(held, null, TestContext.CancellationToken).WaitAsync(_waitBound, TestContext.CancellationToken);

        // Assert
        source.ReleaseReads();
        await firstRead.WaitAsync(_waitBound, TestContext.CancellationToken);

        Assert.AreEqual(held, heldRead.View?.ProfileId, "The held profile's view should be built while another read is in flight");
        Assert.AreSequenceEqual([first], source.Reads.ToList(), "The held profile should cause no source read");
    }

    /// <summary>
    /// The read of a held profile is completed when the call returns, and causes no source read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task PageReaderHeldProfileCompletesBeforeReturning()
    {
        // Arrange
        var source = CreateSource(false);
        var held = Guid.NewGuid();

        source.Hold(CreateState(held));

        var reader = new PageReader(source);

        // Act
        var read = reader.ReadAsync(held, null, TestContext.CancellationToken);
        var isCompletedOnReturn = read.IsCompletedSuccessfully;

        // Assert
        var result = await read.WaitAsync(_waitBound, TestContext.CancellationToken);

        Assert.IsTrue(isCompletedOnReturn, "The read of a held profile should be completed when the call returns");
        Assert.AreEqual(held, result.View?.ProfileId, "The read should give the held profile's view");
        Assert.IsEmpty(source.Reads.ToList(), "A held profile should cause no source read");
    }

    /// <summary>
    /// A page whose token is cancelled while it waits for the gate ends with the cancellation and causes no read, and the
    /// gate lets the next page read afterwards.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task PageReaderCancelledWaiterLeavesWithoutRead()
    {
        // Arrange
        var source = CreateSource(true);
        var first = Guid.NewGuid();
        var waiting = Guid.NewGuid();
        var later = Guid.NewGuid();

        source.Store(first, StoredRead(CreateState(first)));
        source.Store(waiting, StoredRead(CreateState(waiting)));
        source.Store(later, StoredRead(CreateState(later)));

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);

        var reader = new PageReader(source);
        var firstRead = reader.ReadAsync(first, null, TestContext.CancellationToken);

        await source.WaitForReadAsync(_waitBound, TestContext.CancellationToken);

        var waitingRead = reader.ReadAsync(waiting, null, cancellation.Token);

        // Act
        await cancellation.CancelAsync();

        // Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => waitingRead.WaitAsync(_waitBound, TestContext.CancellationToken), "The cancelled page should end with the cancellation");

        source.ReleaseReads();
        await firstRead.WaitAsync(_waitBound, TestContext.CancellationToken);

        var laterRead = await reader.ReadAsync(later, null, TestContext.CancellationToken).WaitAsync(_waitBound, TestContext.CancellationToken);

        Assert.AreEqual(later, laterRead.View?.ProfileId, "A later page should read once the read in flight ended");
        Assert.AreSequenceEqual([first, later], source.Reads.ToList(), "The cancelled page should cause no read");
    }

    /// <summary>
    /// A profile the source does not know gives no view and no failure.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task PageReaderUnknownProfileGivesNoView()
    {
        // Arrange
        var reader = new PageReader(CreateSource(false));

        // Act
        var read = await reader.ReadAsync(Guid.NewGuid(), null, TestContext.CancellationToken);

        // Assert
        Assert.IsNull(read.View, "An unknown profile should give no view");
        Assert.IsFalse(read.IsFailed, "An unknown profile should not count as a failed read");
    }

    /// <summary>
    /// A failed source read gives a failure without a view.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task PageReaderFailedReadGivesFailure()
    {
        // Arrange
        var source = CreateSource(false);
        var profileId = Guid.NewGuid();

        source.Store(profileId,
                     new ProfileStateRead
                     {
                         State = null,
                         Failure = new SqliteException("test read failure", 1)
                     });

        var reader = new PageReader(source);

        // Act
        var read = await reader.ReadAsync(profileId, null, TestContext.CancellationToken);

        // Assert
        Assert.IsNull(read.View, "A failed read should give no view");
        Assert.IsTrue(read.IsFailed, "A failed read should be reported as failed");
    }

    /// <summary>
    /// The fixture replayed without a catalog up to its last tick with data shows three regions, the session GUIDs 3245,
    /// 6627 and 149679 with 13, 9 and 2 islands.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task PageReaderFixtureWithoutCatalogGivesThreeRegions()
    {
        // Arrange
        var ticks = await ReplayFixtureAsync();
        var state = await StoreTicksAsync(UpToLastTickWithData(ticks));
        var reader = new PageReader(state);

        // Act
        var read = await reader.ReadAsync(_fixtureProfile, null, TestContext.CancellationToken);

        // Assert
        string[] expected = ["3245 session [3245] islands 13", "6627 session [6627] islands 9", "149679 session [149679] islands 2"];

        Assert.AreSequenceEqual(expected, DescribeRegions(read.View), "Without a catalog each session should be a region with its islands");
    }

    /// <summary>
    /// Up to the fixture's last tick with data, each island is named by the latest tick that carries it, the renamed island
    /// (6627, 10, 1) included, and its detail holds exactly the goods of the last tick with data with their values, or no
    /// values when that tick lacks the island.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task PageReaderFixtureGivesLatestNamesAndGoods()
    {
        // Arrange
        var ticks = UpToLastTickWithData(await ReplayFixtureAsync());
        var state = await StoreTicksAsync(ticks);
        var reader = new PageReader(state);
        var expected = ExpectedIslands(ticks);
        var renamedNames = ticks.SelectMany(tick => tick.Islands).Where(island => island is { SessionGuid: 6627, IslandId: 10, AreaIndex: 1 }).Select(island => island.Name).Distinct(StringComparer.Ordinal).Count();

        // Act
        var actual = await DescribeEveryIslandAsync(reader, ticks);

        // Assert
        Assert.AreEqual(2, renamedNames, "The island (6627, 10, 1) should carry two names in the fixture, or the test would prove less");
        Assert.HasCount(24, expected, "The fixture should have 24 islands, or the test would prove less");
        AssertHoldsZeroProductGuid(ticks[^1]);
        Assert.AreSequenceEqual(expected, actual, "Each island should show its latest name and the goods of the last tick with data, without the entries of product GUID 0");
    }

    /// <summary>
    /// After the fixture's final tick without data the 24 islands stay listed, and no island or region has values.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task PageReaderFixtureFinalEmptyTickKeepsIslandsWithoutValues()
    {
        // Arrange
        var ticks = await ReplayFixtureAsync();
        var state = await StoreTicksAsync(ticks);
        var reader = new PageReader(state);
        var island = ticks.SelectMany(tick => tick.Islands).First(tick => tick.Entries.Count > 0);

        // Act
        var read = await reader.ReadAsync(_fixtureProfile, new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex), TestContext.CancellationToken);

        // Assert
        var view = read.View ?? throw new AssertFailedException("The fixture's profile should have a view");
        var islands = view.Regions.SelectMany(region => region.Islands).ToList();

        Assert.HasCount(24, islands, "The 24 islands should stay listed");
        Assert.IsEmpty(islands.Where(listed => listed.Figures is not null).ToList(), "No island should have values after the empty tick");
        Assert.IsEmpty(view.Regions.Where(region => region.Figures is not null).ToList(), "No region should have values after the empty tick");
        Assert.IsEmpty(view.Rows, "An island's detail should show no goods after the empty tick");
    }

    /// <summary>
    /// With a catalog whose region entries give the sessions 3245 and 6627 one region GUID, the two form one region with
    /// the sum of their islands, named by the entry of the smaller session; 149679 stays a region of its own.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC2")]
    public async Task PageReaderFixtureCatalogMergesSessionsOfOneRegion()
    {
        // Arrange
        var ticks = await ReplayFixtureAsync();
        var state = await StoreTicksAsync(UpToLastTickWithData(ticks));
        var (upload, document) = CreateMergingCatalog();

        await state.StoreCatalogAsync(upload, document, TestContext.CancellationToken);

        var reader = new PageReader(state);

        // Act
        var read = await reader.ReadAsync(_fixtureProfile, null, TestContext.CancellationToken);

        // Assert
        string[] expected = ["149679 session [149679] islands 2", "900001 region [3245,6627] islands 22"];
        var merged = read.View?.Regions.SingleOrDefault(region => region.RegionGuid == MergedRegionGuid);

        Assert.AreSequenceEqual(expected, DescribeRegions(read.View), "The two sessions of one catalog region should form one region");
        Assert.AreEqual("Latium | Latium DE", merged is null ? "<no region>" : $"{merged.Name.English} | {merged.Name.German}", "The merged region should be named by the entry of its smaller session");
    }

    /// <summary>
    /// Up to the fixture's last tick with data, with a catalog naming one good that islands of at least two regions carry,
    /// a search for a part of its English name and one for a part of its German name, each in another letter case and
    /// neither part in the other language's name, list that good and no other; its result lists exactly the islands that
    /// carry it in that tick, grouped by their regions, with that tick's production, consumption, delta and buildings.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task PageReaderFixtureGoodsSearchFindsGoodByEitherName()
    {
        // Arrange
        var ticks = UpToLastTickWithData(await ReplayFixtureAsync());
        var state = await StoreTicksAsync(ticks);
        var (upload, document) = CreateGoodCatalog();

        await state.StoreCatalogAsync(upload, document, TestContext.CancellationToken);

        var reader = new PageReader(state);
        var expected = ExpectedGoodRows(ticks[^1]);

        // Act
        var read = await reader.ReadAsync(_fixtureProfile, null, false, null, new GoodsRequest(FixtureGood), TestContext.CancellationToken);
        var goods = read.View?.Goods?.Goods ?? [];
        var byEnglish = GoodsMatcher.Find(goods, GoodsMatcher.Normalize("PHORA w"), UiLanguage.English);
        var byGerman = GoodsMatcher.Find(goods, GoodsMatcher.Normalize("kRUGw"), UiLanguage.German);

        // Assert
        Assert.IsGreaterThan(1, expected.Select(line => line.Split(' ')[0]).Distinct(StringComparer.Ordinal).Count(), "Islands of at least two regions should carry the good in the last tick with data, or the test would prove less");
        Assert.IsGreaterThan(1, goods.Count, "The goods list should hold more goods than the searched one, or the search would prove less");
        Assert.AreSequenceEqual([FixtureGood], byEnglish.Shown.Select(item => item.ProductGuid).ToList(), "A part of the English name in another letter case should list the good and no other");
        Assert.AreSequenceEqual([FixtureGood], byGerman.Shown.Select(item => item.ProductGuid).ToList(), "A part of the German name in another letter case should list the good and no other");
        Assert.AreSequenceEqual(expected, DescribeGoodRows(read.View?.Goods?.Result), "The result should list exactly the islands carrying the good, grouped by region, with the tick's values");
    }

    /// <summary>
    /// A read without the trade-routes flag gives a view without trade routes even when the state holds a set, for a held
    /// profile and for one read from the source, through the overload with the flag and through the one without it.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task PageReaderWithoutTradeRoutesFlagKeepsNoRoutes()
    {
        // Arrange
        var source = CreateSource(false);
        var held = Guid.NewGuid();
        var stored = Guid.NewGuid();

        source.Hold(CreateStateWithTradeRoutes(held));
        source.Store(stored, StoredRead(CreateStateWithTradeRoutes(stored)));

        var reader = new PageReader(source);

        // Act
        var heldAsked = await reader.ReadAsync(held, null, true, TestContext.CancellationToken);
        var storedAsked = await reader.ReadAsync(stored, null, true, TestContext.CancellationToken);
        var heldWithFlag = await reader.ReadAsync(held, null, false, TestContext.CancellationToken);
        var storedWithFlag = await reader.ReadAsync(stored, null, false, TestContext.CancellationToken);
        var heldWithoutFlag = await reader.ReadAsync(held, null, TestContext.CancellationToken);
        var storedWithoutFlag = await reader.ReadAsync(stored, null, TestContext.CancellationToken);

        // Assert
        Assert.IsNotNull(heldAsked.View?.TradeRoutes, "With the flag set the held profile's view should carry the set, or the checks below would prove less");
        Assert.IsNotNull(storedAsked.View?.TradeRoutes, "With the flag set the stored profile's view should carry the set, or the checks below would prove less");
        Assert.IsNull(heldWithFlag.View?.TradeRoutes, "With the flag false the held profile's view should carry no trade routes");
        Assert.IsNull(storedWithFlag.View?.TradeRoutes, "With the flag false the stored profile's view should carry no trade routes");
        Assert.IsNull(heldWithoutFlag.View?.TradeRoutes, "The overload without the flag should give the held profile no trade routes");
        Assert.IsNull(storedWithoutFlag.View?.TradeRoutes, "The overload without the flag should give the stored profile no trade routes");
        Assert.AreEqual(held, heldWithFlag.View?.ProfileId, "The held profile should still get a view");
        Assert.AreEqual(stored, storedWithFlag.View?.ProfileId, "The stored profile should still get a view");
    }

    /// <summary>
    /// A request without coverage counts every deficit, for a held profile and for one read from the source, though the
    /// routes cover one; a request with coverage leaves that one out.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC15")]
    public async Task PageReaderWithoutCoverageCountsEveryDeficit()
    {
        // Arrange
        var source = CreateSource(false);
        var held = Guid.NewGuid();
        var stored = Guid.NewGuid();

        source.Hold(CreateCoverageState(held));
        source.Store(stored, StoredRead(CreateCoverageState(stored)));

        var reader = new PageReader(source);
        var without = new ProfileViewRequest();
        var with = new ProfileViewRequest
                   {
                       HasCoverage = true
                   };

        // Act
        var heldWithout = await reader.ReadAsync(held, without, TestContext.CancellationToken);
        var storedWithout = await reader.ReadAsync(stored, without, TestContext.CancellationToken);
        var heldWith = await reader.ReadAsync(held, with, TestContext.CancellationToken);
        var storedWith = await reader.ReadAsync(stored, with, TestContext.CancellationToken);

        // Assert
        int?[] counts = [CountDeficits(heldWithout), CountDeficits(storedWithout), CountDeficits(heldWith), CountDeficits(storedWith)];

        Assert.AreSequenceEqual([1, 1, 0, 0], counts, "Only a request with coverage should leave the covered deficit out");
    }

    /// <summary>
    /// A read with a balance session gives a view with the balance of the session's region, for a held profile and for one
    /// read from the source; the overload without a session gives none.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task PageReaderReadAsyncWithBalanceSessionBuildsBalance()
    {
        // Arrange
        var source = CreateSource(false);
        var held = Guid.NewGuid();
        var stored = Guid.NewGuid();

        source.Hold(CreateState(held));
        source.Store(stored, StoredRead(CreateState(stored)));

        var reader = new PageReader(source);

        // Act
        var heldBalance = await reader.ReadAsync(held, null, false, 10, TestContext.CancellationToken);
        var storedBalance = await reader.ReadAsync(stored, null, false, 10, TestContext.CancellationToken);
        var heldWithoutSession = await reader.ReadAsync(held, null, false, TestContext.CancellationToken);

        // Assert
        Assert.AreSequenceEqual([10], heldBalance.View?.Balance?.Region.SessionGuids ?? [], "The held profile's view should carry the balance of the session's region");
        Assert.AreSequenceEqual([10], storedBalance.View?.Balance?.Region.SessionGuids ?? [], "The stored profile's view should carry the balance of the session's region");
        Assert.IsTrue(storedBalance.View?.Balance?.HasValues, "The balance should see the island's entry");
        Assert.IsNull(heldWithoutSession.View?.Balance, "The overload without a session should give no balance");
    }

    /// <summary>
    /// A read with an efficiency request gives a view with the efficiency of the session's region and no balance, for a held
    /// profile and for one read from the source; a balance request gives no efficiency.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task PageReaderReadAsyncWithEfficiencyRequestBuildsEfficiency()
    {
        // Arrange
        var source = CreateSource(false);
        var held = Guid.NewGuid();
        var stored = Guid.NewGuid();

        source.Hold(CreateState(held));
        source.Store(stored, StoredRead(CreateState(stored)));

        var reader = new PageReader(source);

        // Act
        var heldEfficiency = await reader.ReadAsync(held, null, false, new RegionPageRequest(10, RegionPage.Efficiency), null, TestContext.CancellationToken);
        var storedEfficiency = await reader.ReadAsync(stored, null, false, new RegionPageRequest(10, RegionPage.Efficiency), null, TestContext.CancellationToken);
        var heldBalance = await reader.ReadAsync(held, null, false, new RegionPageRequest(10, RegionPage.Balance), null, TestContext.CancellationToken);

        // Assert
        Assert.AreSequenceEqual([10], heldEfficiency.View?.Efficiency?.Region.SessionGuids ?? [], "The held profile's view should carry the efficiency of the session's region");
        Assert.AreSequenceEqual([10], storedEfficiency.View?.Efficiency?.Region.SessionGuids ?? [], "The stored profile's view should carry the efficiency of the session's region");
        Assert.AreEqual(1, storedEfficiency.View?.Efficiency?.RowCount, "The efficiency should see the island's entry");
        Assert.IsNull(heldEfficiency.View?.Balance, "An efficiency request should give no balance");
        Assert.IsNull(heldBalance.View?.Efficiency, "A balance request should give no efficiency");
    }

    /// <summary>
    /// A read with an economics request gives a view with the economics of the session's region and no balance or efficiency,
    /// for a held profile and for one read from the source.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task PageReaderReadAsyncWithEconomicsRequestBuildsEconomics()
    {
        // Arrange
        var source = CreateSource(false);
        var held = Guid.NewGuid();
        var stored = Guid.NewGuid();

        source.Hold(CreateState(held));
        source.Store(stored, StoredRead(CreateState(stored)));

        var reader = new PageReader(source);

        // Act
        var heldEconomics = await reader.ReadAsync(held, null, false, new RegionPageRequest(10, RegionPage.Economics), null, TestContext.CancellationToken);
        var storedEconomics = await reader.ReadAsync(stored, null, false, new RegionPageRequest(10, RegionPage.Economics), null, TestContext.CancellationToken);

        // Assert
        Assert.AreSequenceEqual([10], heldEconomics.View?.Economics?.Region.SessionGuids ?? [], "The held profile's view should carry the economics of the session's region");
        Assert.AreSequenceEqual([10], storedEconomics.View?.Economics?.Region.SessionGuids ?? [], "The stored profile's view should carry the economics of the session's region");
        Assert.AreEqual(1, storedEconomics.View?.Economics?.RowCount, "The economics should see the island's entry");
        Assert.IsNull(heldEconomics.View?.Balance, "An economics request should give no balance");
        Assert.IsNull(heldEconomics.View?.Efficiency, "An economics request should give no efficiency");
    }

    /// <summary>
    /// Up to the fixture's last tick with data, the efficiency of session 3245 (no catalog, so a region of its own) holds one
    /// row per island and good of that tick, the island's first entry, with the entry's generation, perfect generation,
    /// building count and productivity as replayed, and the efficiency 100 × generation / perfect generation from the raw
    /// values, or none without a positive perfect generation; the tick holds rows of both kinds (plan, fact 11).
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task PageReaderFixtureEfficiencyGivesReplayedValues()
    {
        // Arrange
        var ticks = UpToLastTickWithData(await ReplayFixtureAsync());
        var state = await StoreTicksAsync(ticks);
        var reader = new PageReader(state);
        var expected = ExpectedEfficiencyRows(ticks[^1], FixtureSession);

        // Act
        var read = await reader.ReadAsync(_fixtureProfile, null, false, new RegionPageRequest(FixtureSession, RegionPage.Efficiency), null, TestContext.CancellationToken);

        // Assert
        var efficiency = read.View?.Efficiency ?? throw new AssertFailedException("The fixture's view should carry the efficiency of session 3245");

        AssertHoldsZeroProductGuid(ticks[^1]);
        Assert.IsNotEmpty(expected.Where(line => line.EndsWith(NoEfficiency, StringComparison.Ordinal) == false).ToList(), "The last tick with data should hold rows with an efficiency, or the test would prove less");
        Assert.IsNotEmpty(expected.Where(line => line.EndsWith(NoEfficiency, StringComparison.Ordinal)).ToList(), "The last tick with data should hold rows without an efficiency, or the test would prove less");
        Assert.IsLessThanOrEqualTo(RegionEfficiencyBuilder.MaxRows, expected.Count, "The region's rows should all be kept, or the comparison below would prove less");
        Assert.AreEqual(expected.Count, efficiency.RowCount, "Every first entry of the region's islands should be a row");
        Assert.AreSequenceEqual(expected, DescribeEfficiencyRows(efficiency), "Each row should carry the replayed values of the latest tick and the efficiency from its raw values");
    }

    /// <summary>
    /// Up to the fixture's last tick with data, the economics of session 3245 (no catalog, so a region of its own) holds one
    /// row per island and good of that tick, the island's first entry, with the entry's maintenance, income, profit and
    /// building count as replayed; the tick holds rows with a non-zero maintenance and a non-zero profit, at most 500 (plan,
    /// fact 12).
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task PageReaderFixtureEconomicsGivesReplayedValues()
    {
        // Arrange
        var ticks = UpToLastTickWithData(await ReplayFixtureAsync());
        var state = await StoreTicksAsync(ticks);
        var reader = new PageReader(state);
        var entries = FirstEntries(ticks[^1], FixtureSession);
        var expected = entries.Select(pair => DescribeEconomicsRow(pair.Key, pair.Entry.ProductGuid, pair.Entry.Maintenance, pair.Entry.Income, pair.Entry.Profit, pair.Entry.BuildingCount)).Order(StringComparer.Ordinal).ToList();

        // Act
        var read = await reader.ReadAsync(_fixtureProfile, null, false, new RegionPageRequest(FixtureSession, RegionPage.Economics), null, TestContext.CancellationToken);

        // Assert
        AssertHoldsZeroProductGuid(ticks[^1]);
        Assert.IsNotEmpty(entries.Where(pair => pair.Entry.Maintenance != 0).ToList(), "The last tick with data should hold rows with a non-zero maintenance, or the test would prove less");
        Assert.IsNotEmpty(entries.Where(pair => pair.Entry.Profit != 0).ToList(), "The last tick with data should hold rows with a non-zero profit, or the test would prove less");
        Assert.IsLessThanOrEqualTo(RegionEconomicsBuilder.MaxRows, expected.Count, "The region's rows should all be kept, or the comparison below would prove less");

        var economics = read.View?.Economics ?? throw new AssertFailedException("The fixture's view should carry the economics of session 3245");

        Assert.AreEqual(expected.Count, economics.RowCount, "Every first entry of the region's islands should be a row");
        Assert.AreSequenceEqual(expected, DescribeEconomicsRows(economics), "Each row should carry the replayed maintenance, income, profit and building count of the latest tick");
    }

    /// <summary>
    /// Up to the fixture's last tick with data, the workforce of session 3245 (no catalog, so a region of its own) holds one
    /// cell per island with entries and shown type, the sum of that type's amounts over the island's first entries of that
    /// tick, the region totals as the sums of the columns, and as columns exactly the types with a non-zero sum on an island,
    /// ordered by region total, the largest first, then by GUID: 4 columns, none of GUID 0, though the region's first entries
    /// carry pairs of GUID 0 (plan, fact 12; the expectation is computed from the replayed tick).
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task PageReaderFixtureWorkforceGivesReplayedSums()
    {
        // Arrange
        var ticks = UpToLastTickWithData(await ReplayFixtureAsync());
        var state = await StoreTicksAsync(ticks);
        var reader = new PageReader(state);
        var entries = FirstEntries(ticks[^1], FixtureSession);
        var sums = ExpectedWorkforceSums(entries);
        var types = ExpectedWorkforceTypes(sums);
        var guidZeroPairs = ticks[^1].Islands.Where(island => island.SessionGuid == FixtureSession).SelectMany(island => island.Entries).Count(entry => entry.WorkforceAmounts.ContainsKey(0));

        // Act
        var read = await reader.ReadAsync(_fixtureProfile, null, false, new RegionPageRequest(FixtureSession, RegionPage.Workforce), null, TestContext.CancellationToken);

        // Assert
        AssertHoldsZeroProductGuid(ticks[^1]);
        Assert.IsGreaterThan(0, guidZeroPairs, "The region's first entries of the latest tick should carry pairs of GUID 0, or the check of its column would prove less");
        Assert.HasCount(4, types, "The latest tick should give 4 types with a non-zero sum, or the comparison below would prove less");
        Assert.IsNotEmpty(sums.Values.SelectMany(island => island.Values).Where(sum => sum != 0).ToList(), "The latest tick should give a non-zero cell, or the comparison below would prove less");

        var workforce = read.View?.Workforce ?? throw new AssertFailedException("The fixture's view should carry the workforce of session 3245");

        Assert.IsEmpty(workforce.Types.Where(type => type.WorkforceGuid == 0).ToList(), "GUID 0 with sums of 0 only should have no column");
        Assert.AreEqual(types.Count, workforce.TypeCount, "The type count should name every type with a non-zero sum on an island");
        Assert.AreSequenceEqual(DescribeExpectedWorkforce(sums, types), DescribeWorkforce(workforce), "The columns, the region totals and every island cell should be the sums of the replayed latest tick");
    }

    /// <summary>
    /// A read with a workforce request gives a view with the workforce of the session's region and no balance, efficiency or
    /// economics, and no drill-down without a selected cell, for a held profile and for one read from the source.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task PageReaderReadAsyncWithWorkforceRequestBuildsWorkforceOnly()
    {
        // Arrange
        var source = CreateSource(false);
        var held = Guid.NewGuid();
        var stored = Guid.NewGuid();

        source.Hold(CreateState(held));
        source.Store(stored, StoredRead(CreateState(stored)));

        var reader = new PageReader(source);

        // Act
        var heldWorkforce = await reader.ReadAsync(held, null, false, new RegionPageRequest(10, RegionPage.Workforce), null, TestContext.CancellationToken);
        var storedWorkforce = await reader.ReadAsync(stored, null, false, new RegionPageRequest(10, RegionPage.Workforce), null, TestContext.CancellationToken);

        // Assert
        Assert.AreSequenceEqual([10], heldWorkforce.View?.Workforce?.Region.SessionGuids ?? [], "The held profile's view should carry the workforce of the session's region");
        Assert.AreSequenceEqual([10], storedWorkforce.View?.Workforce?.Region.SessionGuids ?? [], "The stored profile's view should carry the workforce of the session's region");
        Assert.IsTrue(storedWorkforce.View?.Workforce?.HasValues, "The workforce should see the island's entry");
        Assert.IsNull(storedWorkforce.View?.Workforce?.Selected, "A request without a selected cell should give no drill-down");
        Assert.IsNull(heldWorkforce.View?.Balance, "A workforce request should give no balance");
        Assert.IsNull(heldWorkforce.View?.Efficiency, "A workforce request should give no efficiency");
        Assert.IsNull(heldWorkforce.View?.Economics, "A workforce request should give no economics");
    }

    /// <summary>
    /// A read whose workforce request carries a selected cell is an ordinary read: a held profile is built without the source,
    /// a stored one through the one source read, and each view carries the drill-down of that one cell, its rows the largest
    /// amount first.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task PageReaderReadAsyncWithSelectedCellBuildsOneDrillDown()
    {
        // Arrange
        var source = CreateSource(false);
        var held = Guid.NewGuid();
        var stored = Guid.NewGuid();
        var request = new RegionPageRequest(10, RegionPage.Workforce)
                      {
                          Selected = new WorkforceCell(new IslandKey(10, 1, 0), 100)
                      };

        source.Hold(CreateWorkforceState(held));
        source.Store(stored, StoredRead(CreateWorkforceState(stored)));

        var reader = new PageReader(source);

        // Act
        var heldWorkforce = await reader.ReadAsync(held, null, false, request, null, TestContext.CancellationToken);
        var storedWorkforce = await reader.ReadAsync(stored, null, false, request, null, TestContext.CancellationToken);

        // Assert
        Assert.AreEqual("10/1/0:100 rows 2:5,1:3 count 2", DescribeDrillDown(heldWorkforce.View?.Workforce?.Selected), "The held profile's view should carry the drill-down of the selected cell");
        Assert.AreEqual("10/1/0:100 rows 2:5,1:3 count 2", DescribeDrillDown(storedWorkforce.View?.Workforce?.Selected), "The stored profile's view should carry the drill-down of the selected cell");
        Assert.AreSequenceEqual([stored], source.Reads.ToList(), "Only the stored profile should be read from the source, once");
    }

    /// <summary>
    /// Creates a state of a profile with one island and one entry.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <returns>The state</returns>
    private static StoredProfileState CreateState(Guid profileId)
    {
        return new StoredProfileState
               {
                   LatestTradeRoutes = null,
                   Profile = new StoredProfile
                             {
                                 Id = profileId,
                                 Name = "Profile 3a9e"
                             },
                   LatestTick = new ContractTick
                                {
                                    Id = Guid.NewGuid(),
                                    ProfileId = profileId,
                                    ReceiveTime = new DateTimeOffset(2026, 11, 13, 12, 0, 0, TimeSpan.Zero),
                                    GameTime = 3_600_000,
                                    Islands = [
                                                  new ContractTickIsland
                                                  {
                                                      SessionGuid = 10,
                                                      IslandId = 1,
                                                      AreaIndex = 0,
                                                      SessionId = 1,
                                                      Name = "Island 1",
                                                      Entries = [
                                                                    new ContractTickEntry
                                                                    {
                                                                        ProductGuid = 1,
                                                                        Generation = 1f,
                                                                        Consumption = 1f,
                                                                        Delta = 0f,
                                                                        PerfectGeneration = 1f,
                                                                        PerfectConsumption = 1f,
                                                                        BuildingCount = 1,
                                                                        Maintenance = 0,
                                                                        Income = 0f,
                                                                        Profit = 0,
                                                                        SummedProductivity = 1f,
                                                                        AverageProductivity = 100f,
                                                                        WorkforceAmounts = new Dictionary<int, int>(),
                                                                        BuildingAmounts = new Dictionary<int, int>()
                                                                    }
                                                                ]
                                                  }
                                              ]
                                },
                   Islands = [
                                 new StoredIsland
                                 {
                                     SessionGuid = 10,
                                     IslandId = 1,
                                     AreaIndex = 0,
                                     Name = "Island 1"
                                 }
                             ]
               };
    }

    /// <summary>
    /// Creates a state of a profile whose island <c>Isle A</c> needs 1.00 of a good that a route brings from <c>Isle B</c>.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <returns>The state</returns>
    private static StoredProfileState CreateCoverageState(Guid profileId)
    {
        var state = DeficitCoverageBuilderTests.State([DeficitCoverageBuilderTests.Island(1, -1f), DeficitCoverageBuilderTests.Island(2, 2f)],
                                                      [],
                                                      [DeficitCoverageBuilderTests.Supply(2, 1)]);

        return new StoredProfileState
               {
                   Profile = new StoredProfile
                             {
                                 Id = profileId,
                                 Name = "Profile 3a9e"
                             },
                   LatestTick = state.LatestTick,
                   Islands = state.Islands,
                   LatestTradeRoutes = state.LatestTradeRoutes
               };
    }

    /// <summary>
    /// Counts the goods in deficit of the regions of a read.
    /// </summary>
    /// <param name="read">The read</param>
    /// <returns>The count</returns>
    private static int? CountDeficits(PageRead read)
    {
        return read.View?.Regions.Sum(region => region.Figures?.GoodsInDeficit);
    }

    /// <summary>
    /// Creates the state of <see cref="CreateState" /> with a set of one trade route.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <returns>The state</returns>
    private static StoredProfileState CreateStateWithTradeRoutes(Guid profileId)
    {
        var state = CreateState(profileId);

        return new StoredProfileState
               {
                   Profile = state.Profile,
                   LatestTick = state.LatestTick,
                   Islands = state.Islands,
                   LatestTradeRoutes = new ContractTradeRoutes
                                       {
                                           Id = Guid.NewGuid(),
                                           ProfileId = profileId,
                                           ReceiveTime = new DateTimeOffset(2026, 11, 13, 12, 0, 0, TimeSpan.Zero),
                                           Routes = [
                                                        new ContractTradeRoute
                                                        {
                                                            Id = 7,
                                                            Name = "Ostia",
                                                            Folder = string.Empty,
                                                            MajorProblems = 1,
                                                            MinorProblems = 0,
                                                            Ships = 1,
                                                            LostShips = 0,
                                                            Stations = [
                                                                           new ContractTradeRouteStation
                                                                           {
                                                                               SessionGuid = 10,
                                                                               IslandId = 1,
                                                                               AreaIndex = 0,
                                                                               Loads = [],
                                                                               Unloads = []
                                                                           }
                                                                       ]
                                                        }
                                                    ]
                                       }
               };
    }

    /// <summary>
    /// Gives the read result of a stored state.
    /// </summary>
    /// <param name="state">The state</param>
    /// <returns>The read result</returns>
    private static ProfileStateRead StoredRead(StoredProfileState state)
    {
        return new ProfileStateRead
               {
                   State = state,
                   Failure = null
               };
    }

    /// <summary>
    /// Gives the ticks up to and including the last tick with data.
    /// </summary>
    /// <param name="ticks">The ticks in replay order</param>
    /// <returns>The ticks</returns>
    private static List<ContractTick> UpToLastTickWithData(List<ContractTick> ticks)
    {
        var last = ticks.FindLastIndex(tick => tick.Islands.Any(island => island.Entries.Count > 0));

        return ticks[..(last + 1)];
    }

    /// <summary>
    /// Describes the expected detail of each island of the ticks, ordered by key: the name of the latest tick that carries
    /// the island, and the goods of the last tick with their values, or no values when it lacks the island.
    /// </summary>
    /// <param name="ticks">The ticks in storing order, the last one with data</param>
    /// <returns>The lines</returns>
    private static List<string> ExpectedIslands(List<ContractTick> ticks)
    {
        var last = ticks[^1];

        return [
                   .. ticks.SelectMany(tick => tick.Islands)
                           .GroupBy(island => new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex))
                           .OrderBy(group => group.Key.SessionGuid)
                           .ThenBy(group => group.Key.IslandId)
                           .ThenBy(group => group.Key.AreaIndex)
                           .Select(group => DescribeIsland(group.Key, group.Last().Name, ExpectedGoods(last, group.Key)))
               ];
    }

    /// <summary>
    /// Describes the goods of an island in a tick, ordered by product GUID, or no values when the tick lacks the island or
    /// it has no entries.
    /// </summary>
    /// <param name="tick">The tick</param>
    /// <param name="key">The island key</param>
    /// <returns>The text</returns>
    private static string ExpectedGoods(ContractTick tick, IslandKey key)
    {
        var island = tick.Islands.FirstOrDefault(candidate => new IslandKey(candidate.SessionGuid, candidate.IslandId, candidate.AreaIndex) == key);

        if (island is null || island.Entries.Any(entry => entry.ProductGuid != 0) == false)
        {
            return NoValues;
        }

        return string.Join(';', island.Entries.Where(entry => entry.ProductGuid != 0).OrderBy(entry => entry.ProductGuid).Select(entry => DescribeGood(entry.ProductGuid, entry.Generation, entry.Consumption, entry.Delta, entry.BuildingCount, entry.AverageProductivity)));
    }

    /// <summary>
    /// Describes the shown goods of a view, ordered by product GUID, or no values when it has none.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The text</returns>
    private static string ShownGoods(ProfileView view)
    {
        if (view.Rows.Count == 0)
        {
            return NoValues;
        }

        return string.Join(';', view.Rows.OrderBy(row => row.ProductGuid).Select(row => DescribeGood(row.ProductGuid, row.Production, row.Consumption, row.Delta, row.Buildings, row.Productivity)));
    }

    /// <summary>
    /// Describes a good with its values as their bit patterns.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="production">The production</param>
    /// <param name="consumption">The consumption</param>
    /// <param name="delta">The delta</param>
    /// <param name="buildings">The building count</param>
    /// <param name="productivity">The productivity</param>
    /// <returns>The text</returns>
    private static string DescribeGood(int productGuid, float? production, float? consumption, float? delta, int buildings, float? productivity)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{productGuid} {Bits(production)} {Bits(consumption)} {Bits(delta)} {buildings} {Bits(productivity)}");
    }

    /// <summary>
    /// Describes a float by its bit pattern.
    /// </summary>
    /// <param name="value">The float, or <see langword="null" /></param>
    /// <returns>The text</returns>
    private static string Bits(float? value)
    {
        return value is null
                   ? "null"
                   : BitConverter.SingleToInt32Bits(value.Value).ToString("X8", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Describes an island of the detail.
    /// </summary>
    /// <param name="key">The key</param>
    /// <param name="name">The name</param>
    /// <param name="goods">The goods</param>
    /// <returns>The text</returns>
    private static string DescribeIsland(IslandKey key, string name, string goods)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{key.SessionGuid}/{key.IslandId}/{key.AreaIndex} {name}: {goods}");
    }

    /// <summary>
    /// Describes the regions of a view, ordered by GUID: GUID, kind, sessions and island count.
    /// </summary>
    /// <param name="view">The view, or <see langword="null" /></param>
    /// <returns>The lines</returns>
    private static List<string> DescribeRegions(ProfileView? view)
    {
        if (view is null)
        {
            return ["<no view>"];
        }

        return [.. view.Regions.OrderBy(region => region.RegionGuid).Select(region => string.Create(CultureInfo.InvariantCulture, $"{region.RegionGuid} {(region.IsSession ? "session" : "region")} [{string.Join(',', region.SessionGuids)}] islands {region.Islands.Count}"))];
    }

    /// <summary>
    /// Creates a catalog whose region entries give the sessions 3245 and 6627 one region GUID.
    /// </summary>
    /// <returns>The upload and its document</returns>
    private static (ContractCatalogUpload Upload, CatalogDocument Document) CreateMergingCatalog()
    {
        var entries = string.Create(CultureInfo.InvariantCulture,
                                    $"{{\"guid\":6627,\"kind\":\"region\",\"names\":{{\"de\":\"Gallien\",\"en\":\"Gallia\"}},\"regionGuid\":{MergedRegionGuid},\"regionTypes\":null,\"icon\":null}},{{\"guid\":3245,\"kind\":\"region\",\"names\":{{\"de\":\"Latium DE\",\"en\":\"Latium\"}},\"regionGuid\":{MergedRegionGuid},\"regionTypes\":null,\"icon\":null}}");
        var bytes = Encoding.UTF8.GetBytes($"{{\"schemaVersion\":1,\"gameVersion\":null,\"entries\":[{entries}]}}");
        var document = CatalogDocumentReader.Read(bytes).Document ?? throw new InvalidOperationException("The test catalog should be read");

        return (new ContractCatalogUpload
                {
                    Id = Guid.NewGuid(),
                    Document = bytes
                },
                document);
    }

    /// <summary>
    /// Creates a catalog naming the good <see cref="FixtureGood" /> <c>Amphora Wine</c> / <c>Krugwein</c>, without region
    /// entries.
    /// </summary>
    /// <returns>The upload and its document</returns>
    private static (ContractCatalogUpload Upload, CatalogDocument Document) CreateGoodCatalog()
    {
        var entry = string.Create(CultureInfo.InvariantCulture, $"{{\"guid\":{FixtureGood},\"kind\":\"good\",\"names\":{{\"de\":\"Krugwein\",\"en\":\"Amphora Wine\"}},\"regionGuid\":null,\"regionTypes\":null,\"icon\":null}}");
        var bytes = Encoding.UTF8.GetBytes($"{{\"schemaVersion\":1,\"gameVersion\":null,\"entries\":[{entry}]}}");
        var document = CatalogDocumentReader.Read(bytes).Document ?? throw new InvalidOperationException("The test catalog should be read");

        return (new ContractCatalogUpload
                {
                    Id = Guid.NewGuid(),
                    Document = bytes
                },
                document);
    }

    /// <summary>
    /// Asserts that a tick holds an entry of product GUID 0, so that the expectations that skip it prove something.
    /// </summary>
    /// <param name="tick">The tick</param>
    private static void AssertHoldsZeroProductGuid(ContractTick tick)
    {
        Assert.Contains(entry => entry.ProductGuid == 0, tick.Islands.SelectMany(island => island.Entries).ToList(), "The tick should hold entries of product GUID 0, or the test would prove less");
    }

    /// <summary>
    /// Describes the expected efficiency rows of a session in a tick: one line per island of the session and good, the
    /// island's first entry, ordered ordinally.
    /// </summary>
    /// <param name="tick">The tick</param>
    /// <param name="sessionGuid">The session GUID</param>
    /// <returns>The lines</returns>
    private static List<string> ExpectedEfficiencyRows(ContractTick tick, int sessionGuid)
    {
        return [
                   .. tick.Islands.Where(island => island.SessionGuid == sessionGuid)
                                  .SelectMany(island => island.Entries.Where(entry => entry.ProductGuid != 0)
                                                                      .DistinctBy(entry => entry.ProductGuid)
                                                                      .Select(entry => DescribeEfficiencyRow(new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex), entry.ProductGuid, entry.Generation, entry.PerfectGeneration, entry.AverageProductivity, entry.BuildingCount, ExpectedEfficiency(entry))))
                                  .Order(StringComparer.Ordinal)
               ];
    }

    /// <summary>
    /// Gives the efficiency of the spec for an entry: 100 × generation / perfect generation in double from the raw floats, or
    /// none without a generation or a positive perfect generation.
    /// </summary>
    /// <param name="entry">The entry</param>
    /// <returns>The efficiency, or <see langword="null" /></returns>
    private static double? ExpectedEfficiency(ContractTickEntry entry)
    {
        return entry is { Generation: { } generation, PerfectGeneration: > 0f and { } perfect }
                   ? 100.0 * generation / perfect
                   : null;
    }

    /// <summary>
    /// Describes the rows of an efficiency, ordered ordinally.
    /// </summary>
    /// <param name="efficiency">The efficiency</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeEfficiencyRows(RegionEfficiencyView efficiency)
    {
        return [.. efficiency.Rows.Select(row => DescribeEfficiencyRow(row.Island, row.ProductGuid, row.Production, row.PerfectProduction, row.Productivity, row.Buildings, row.Efficiency)).Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// Describes an efficiency row, its floats as their bit patterns and its efficiency rounded to nine decimals, so that the
    /// order of the multiplication and the division is not pinned.
    /// </summary>
    /// <param name="key">The island key</param>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="production">The generation</param>
    /// <param name="perfectProduction">The perfect generation</param>
    /// <param name="productivity">The average productivity</param>
    /// <param name="buildings">The building count</param>
    /// <param name="efficiency">The efficiency, or <see langword="null" /></param>
    /// <returns>The text</returns>
    private static string DescribeEfficiencyRow(IslandKey key, int productGuid, float? production, float? perfectProduction, float? productivity, int buildings, double? efficiency)
    {
        var shown = efficiency is { } value
                        ? Math.Round(value, 9, MidpointRounding.AwayFromZero).ToString("R", CultureInfo.InvariantCulture)
                        : "none";

        return string.Create(CultureInfo.InvariantCulture, $"{key.SessionGuid}/{key.IslandId}/{key.AreaIndex} {productGuid} {Bits(production)} {Bits(perfectProduction)} {Bits(productivity)} {buildings} efficiency {shown}");
    }

    /// <summary>
    /// Gives the first entry of each good of each island of a session in a tick, with the island's key.
    /// </summary>
    /// <param name="tick">The tick</param>
    /// <param name="sessionGuid">The session GUID</param>
    /// <returns>The entries with their island keys</returns>
    private static List<(IslandKey Key, ContractTickEntry Entry)> FirstEntries(ContractTick tick, int sessionGuid)
    {
        return [
                   .. tick.Islands.Where(island => island.SessionGuid == sessionGuid)
                                  .SelectMany(island => island.Entries.Where(entry => entry.ProductGuid != 0)
                                                                      .DistinctBy(entry => entry.ProductGuid)
                                                                      .Select(entry => (new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex), entry)))
               ];
    }

    /// <summary>
    /// Describes the rows of an economics, ordered ordinally.
    /// </summary>
    /// <param name="economics">The economics</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeEconomicsRows(RegionEconomicsView economics)
    {
        return [.. economics.Rows.Select(row => DescribeEconomicsRow(row.Island, row.ProductGuid, row.Maintenance, row.Income, row.Profit, row.Buildings)).Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// Describes an economics row, its income as its bit pattern.
    /// </summary>
    /// <param name="key">The island key</param>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="maintenance">The maintenance</param>
    /// <param name="income">The income, or <see langword="null" /></param>
    /// <param name="profit">The profit</param>
    /// <param name="buildings">The building count</param>
    /// <returns>The text</returns>
    private static string DescribeEconomicsRow(IslandKey key, int productGuid, int maintenance, float? income, int profit, int buildings)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{key.SessionGuid}/{key.IslandId}/{key.AreaIndex} {productGuid} maintenance {maintenance} income {Bits(income)} profit {profit} buildings {buildings}");
    }

    /// <summary>
    /// Creates the state of <see cref="CreateState" /> whose island carries two goods with workforce: good 1 with 3 of type 100,
    /// good 2 with 5 of type 100 and 4 of type 200.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <returns>The state</returns>
    private static StoredProfileState CreateWorkforceState(Guid profileId)
    {
        var state = CreateState(profileId);
        var tick = state.LatestTick ?? throw new InvalidOperationException("The test state should have a tick");
        var island = tick.Islands[0];
        var entry = island.Entries[0];

        return new StoredProfileState
               {
                   Profile = state.Profile,
                   Islands = state.Islands,
                   LatestTradeRoutes = null,
                   LatestTick = new ContractTick
                                {
                                    Id = tick.Id,
                                    ProfileId = tick.ProfileId,
                                    ReceiveTime = tick.ReceiveTime,
                                    GameTime = tick.GameTime,
                                    Islands = [
                                                  new ContractTickIsland
                                                  {
                                                      SessionGuid = island.SessionGuid,
                                                      IslandId = island.IslandId,
                                                      AreaIndex = island.AreaIndex,
                                                      SessionId = island.SessionId,
                                                      Name = island.Name,
                                                      Entries = [
                                                                    WithWorkforce(entry,
                                                                                  1,
                                                                                  new Dictionary<int, int>
                                                                                  {
                                                                                      [100] = 3
                                                                                  }),
                                                                    WithWorkforce(entry,
                                                                                  2,
                                                                                  new Dictionary<int, int>
                                                                                  {
                                                                                      [100] = 5,
                                                                                      [200] = 4
                                                                                  })
                                                                ]
                                                  }
                                              ]
                                }
               };
    }

    /// <summary>
    /// Gives a copy of an entry with another product GUID and a workforce map.
    /// </summary>
    /// <param name="entry">The entry</param>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="workforce">The workforce amounts by GUID</param>
    /// <returns>The copy</returns>
    private static ContractTickEntry WithWorkforce(ContractTickEntry entry, int productGuid, Dictionary<int, int> workforce)
    {
        return new ContractTickEntry
               {
                   ProductGuid = productGuid,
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
                   WorkforceAmounts = workforce,
                   BuildingAmounts = entry.BuildingAmounts
               };
    }

    /// <summary>
    /// Describes a drill-down: its cell, its rows as product GUID and amount in their order, and its row count.
    /// </summary>
    /// <param name="drillDown">The drill-down, or <see langword="null" /></param>
    /// <returns>The text</returns>
    private static string DescribeDrillDown(WorkforceDrillDown? drillDown)
    {
        return drillDown is null
                   ? "<none>"
                   : string.Create(CultureInfo.InvariantCulture, $"{DescribeKey(drillDown.Cell.Island)}:{drillDown.Cell.WorkforceGuid} rows {string.Join(',', drillDown.Rows.Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.ProductGuid}:{row.Amount}")))} count {drillDown.RowCount}");
    }

    /// <summary>
    /// Sums the workforce amounts of first entries per island and workforce GUID, in 64 bits; an island whose entries carry no
    /// pair has no sums.
    /// </summary>
    /// <param name="entries">The first entries with their island keys</param>
    /// <returns>The sums by island key and workforce GUID</returns>
    private static Dictionary<IslandKey, Dictionary<int, long>> ExpectedWorkforceSums(List<(IslandKey Key, ContractTickEntry Entry)> entries)
    {
        return entries.GroupBy(pair => pair.Key)
                      .ToDictionary(island => island.Key,
                                    island => island.SelectMany(pair => pair.Entry.WorkforceAmounts)
                                                    .GroupBy(pair => pair.Key)
                                                    .ToDictionary(type => type.Key, type => type.Sum(pair => (long)pair.Value)));
    }

    /// <summary>
    /// Gives the workforce GUIDs with a non-zero sum on an island, ordered by region total, the largest first, then by GUID.
    /// </summary>
    /// <param name="sums">The sums by island key and workforce GUID</param>
    /// <returns>The GUIDs</returns>
    private static List<int> ExpectedWorkforceTypes(Dictionary<IslandKey, Dictionary<int, long>> sums)
    {
        return [
                   .. sums.Values.SelectMany(island => island)
                                 .Where(pair => pair.Value != 0)
                                 .Select(pair => pair.Key)
                                 .Distinct()
                                 .OrderByDescending(guid => RegionTotal(sums, guid))
                                 .ThenBy(guid => guid)
               ];
    }

    /// <summary>
    /// Gives the region total of a workforce GUID.
    /// </summary>
    /// <param name="sums">The sums by island key and workforce GUID</param>
    /// <param name="guid">The workforce GUID</param>
    /// <returns>The total</returns>
    private static long RegionTotal(Dictionary<IslandKey, Dictionary<int, long>> sums, int guid)
    {
        return sums.Values.Sum(island => island.GetValueOrDefault(guid));
    }

    /// <summary>
    /// Describes the expected workforce: the types with their region totals, then each island, ordered by key, with its sum
    /// per type, 0 for a type it lacks.
    /// </summary>
    /// <param name="sums">The sums by island key and workforce GUID</param>
    /// <param name="types">The types in column order</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeExpectedWorkforce(Dictionary<IslandKey, Dictionary<int, long>> sums, List<int> types)
    {
        return [
                   $"types {string.Join(',', types.Select(guid => string.Create(CultureInfo.InvariantCulture, $"{guid}:{RegionTotal(sums, guid)}")))}",
                   .. OrderKeys(sums.Keys).Select(key => $"{DescribeKey(key)} {string.Join(',', types.Select(guid => sums[key].GetValueOrDefault(guid).ToString(CultureInfo.InvariantCulture)))}")
               ];
    }

    /// <summary>
    /// Describes a workforce: the types with their region totals, then each island, ordered by key, with its sum per type.
    /// </summary>
    /// <param name="workforce">The workforce</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeWorkforce(RegionWorkforceView workforce)
    {
        var islands = workforce.Islands.ToDictionary(island => island.Key);

        return [
                   $"types {string.Join(',', workforce.Types.Select(type => string.Create(CultureInfo.InvariantCulture, $"{type.WorkforceGuid}:{type.Total}")))}",
                   .. OrderKeys(islands.Keys).Select(key => $"{DescribeKey(key)} {string.Join(',', islands[key].Amounts.Select(amount => amount.ToString(CultureInfo.InvariantCulture)))}")
               ];
    }

    /// <summary>
    /// Orders island keys by session GUID, island ID and area index.
    /// </summary>
    /// <param name="keys">The keys</param>
    /// <returns>The ordered keys</returns>
    private static IEnumerable<IslandKey> OrderKeys(IEnumerable<IslandKey> keys)
    {
        return keys.OrderBy(key => key.SessionGuid).ThenBy(key => key.IslandId).ThenBy(key => key.AreaIndex);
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
    /// Describes the expected result rows of <see cref="FixtureGood" /> in a tick: one line per island that carries it, with
    /// the session GUID as the region (no catalog region entries), the key, the name and the values of its first entry.
    /// </summary>
    /// <param name="tick">The tick</param>
    /// <returns>The lines, ordered ordinally</returns>
    private static List<string> ExpectedGoodRows(ContractTick tick)
    {
        return [
                   .. tick.Islands.Where(island => island.Entries.Any(entry => entry.ProductGuid == FixtureGood))
                                  .Select(island => DescribeGoodRow(island.SessionGuid, new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex), island.Name, island.Entries.First(entry => entry.ProductGuid == FixtureGood)))
                                  .Order(StringComparer.Ordinal)
               ];
    }

    /// <summary>
    /// Describes the rows of a goods search result, one line per island with its region GUID.
    /// </summary>
    /// <param name="result">The result, or <see langword="null" /></param>
    /// <returns>The lines, ordered ordinally</returns>
    private static List<string> DescribeGoodRows(GoodResultView? result)
    {
        if (result is null)
        {
            return ["<no result>"];
        }

        return [
                   .. result.Regions.SelectMany(region => region.Islands.Select(row => string.Create(CultureInfo.InvariantCulture, $"{region.Region.RegionGuid} {row.Key.SessionGuid}/{row.Key.IslandId}/{row.Key.AreaIndex} {row.Name}: {Bits(row.Production)} {Bits(row.Consumption)} {Bits(row.Delta)} {row.Buildings}")))
                                    .Order(StringComparer.Ordinal)
               ];
    }

    /// <summary>
    /// Describes a result row expected from a tick entry, its values as their bit patterns.
    /// </summary>
    /// <param name="regionGuid">The region GUID</param>
    /// <param name="key">The island key</param>
    /// <param name="name">The island name</param>
    /// <param name="entry">The entry</param>
    /// <returns>The text</returns>
    private static string DescribeGoodRow(int regionGuid, IslandKey key, string name, ContractTickEntry entry)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{regionGuid} {key.SessionGuid}/{key.IslandId}/{key.AreaIndex} {name}: {Bits(entry.Generation)} {Bits(entry.Consumption)} {Bits(entry.Delta)} {entry.BuildingCount}");
    }

    /// <summary>
    /// Creates a fake source, disposed after the test.
    /// </summary>
    /// <param name="holdReads">Whether every read waits until released</param>
    /// <returns>The source</returns>
    private FakeProfileStateSource CreateSource(bool holdReads)
    {
        var source = new FakeProfileStateSource(holdReads);

        _disposables.Add(source);

        return source;
    }

    /// <summary>
    /// Replays the fixture through the message reader and the tick assembler and converts each tick as the Companion does.
    /// </summary>
    /// <returns>The contract ticks in replay order</returns>
    private async Task<List<ContractTick>> ReplayFixtureAsync()
    {
        var clock = new PipeReplayClock(DateTimeOffset.UnixEpoch);

        using var replay = new PipeReplayStream(File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Pipe", "long-session.jsonl")), PipeReplaySpeed.Maximum, clock, TimeProvider.System);
        using var assembler = new PipeTickAssembler(new PipeMessageReader(replay), clock);

        var ticks = new List<ContractTick>();
        var result = await assembler.ReadAsync(TestContext.CancellationToken);

        while (result.Kind != PipeTickResultKind.EndOfStream)
        {
            if (result.Tick is { } tick)
            {
                ticks.Add(ContractMessageConverter.ToTick(tick, _fixtureProfile));
            }

            result = await assembler.ReadAsync(TestContext.CancellationToken);
        }

        return ticks;
    }

    /// <summary>
    /// Stores ticks in order into a restored state over an in-memory database.
    /// </summary>
    /// <param name="ticks">The ticks</param>
    /// <returns>The state</returns>
    private async Task<ServerState> StoreTicksAsync(List<ContractTick> ticks)
    {
        var opened = await ServerDatabase.OpenAsync(null, NullLoggerFactory.Instance, TestContext.CancellationToken);
        var database = opened.Database ?? throw new InvalidOperationException($"The database could not be opened: {opened.Kind}", opened.Failure);

        _disposables.Add(database);

        var state = new ServerState(new ServerStore(database), NullLogger.Instance);

        await state.RestoreAsync(TestContext.CancellationToken);

        foreach (var tick in ticks)
        {
            var stored = await state.StoreTickAsync(tick, TestContext.CancellationToken);

            if (stored.Outcome != ServerStoreOutcome.Stored)
            {
                throw new InvalidOperationException($"The fixture tick was not stored: {stored.Outcome}", stored.Failure);
            }
        }

        return state;
    }

    /// <summary>
    /// Reads the detail of each island of the ticks and describes its name and goods, ordered by key.
    /// </summary>
    /// <param name="reader">The reader</param>
    /// <param name="ticks">The ticks</param>
    /// <returns>The lines</returns>
    private async Task<List<string>> DescribeEveryIslandAsync(PageReader reader, List<ContractTick> ticks)
    {
        var keys = ticks.SelectMany(tick => tick.Islands)
                        .Select(island => new IslandKey(island.SessionGuid, island.IslandId, island.AreaIndex))
                        .Distinct()
                        .OrderBy(key => key.SessionGuid)
                        .ThenBy(key => key.IslandId)
                        .ThenBy(key => key.AreaIndex);
        var lines = new List<string>();

        foreach (var key in keys)
        {
            var view = (await reader.ReadAsync(_fixtureProfile, key, TestContext.CancellationToken)).View ?? throw new AssertFailedException("The fixture's profile should have a view");
            var island = view.Regions.SelectMany(region => region.Islands).Single(listed => listed.Key == key);

            lines.Add(DescribeIsland(key, island.Name, ShownGoods(view)));
        }

        return lines;
    }

    #endregion // Methods

    #region IDisposable

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }

        SqliteConnection.ClearAllPools();
    }

    #endregion // IDisposable
}