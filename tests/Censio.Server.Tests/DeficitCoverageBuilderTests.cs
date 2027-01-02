using Censio.Contracts;
using Censio.Server.Data;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="DeficitCoverageBuilder" />, over hand-built profile states. Islands are told apart by their ID and,
/// unless a test says otherwise, lie in session 10 with area index 0; the good is product 1.
/// </summary>
[TestClass]
public sealed class DeficitCoverageBuilderTests
{
    #region Constants

    /// <summary>
    /// The session of the built islands.
    /// </summary>
    private const int Session = 10;

    /// <summary>
    /// The product GUID of the good of the built states.
    /// </summary>
    private const int Good = 1;

    #endregion // Constants

    #region Methods

    /// <summary>
    /// A deficit is compared by its rounded delta with the sum of the rounded surpluses of its suppliers; an equal sum covers it.
    /// </summary>
    /// <param name="first">The delta of the first supplier</param>
    /// <param name="second">The delta of the second supplier, 0 for none</param>
    /// <param name="need">The delta of the consumer</param>
    /// <param name="expected">The expected result</param>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(2.00f, 0f, -2.00f, true)]
    [DataRow(1.99f, 0f, -2.00f, false)]
    [DataRow(0.50f, 0f, -0.50f, true)]
    [DataRow(1.00f, 0f, -2.00f, false)]
    [DataRow(1.20f, 0.80f, -2.00f, true)]
    [DataRow(1.996f, 0f, -2.00f, true)]
    [DataRow(2.00f, 0f, -2.004f, true)]
    [DataRow(0.004f, 0f, -0.01f, false)]
    [DataRow(2.00f, 0f, -0.004f, false)]
    [DataRow(1.004f, 1.004f, -2.01f, false)]
    public void DeficitCoverageBuilderComparesRoundedSums(float first, float second, float need, bool expected)
    {
        var state = State([Island(1, first), Island(2, second), Island(3, need)], Supply(1, 3), Supply(2, 3));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual(expected, coverage.IsCovered(Key(3), Good), "The deficit should be covered exactly when the rounded surpluses reach it");
    }

    /// <summary>
    /// A good with a need or a surplus above 10,000,000,000 per minute is not judged; one at the limit is. Each row is limited before the rows are added up, so huge deltas do not overflow into a small need.
    /// </summary>
    /// <param name="huge">The delta of two further rows of the consumer, 0 for none</param>
    /// <param name="need">The delta of the consumer</param>
    /// <param name="surplus">The delta of the supplier</param>
    /// <param name="expected">The expected result</param>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(0f, -1e10f, 1e10f, true)]
    [DataRow(0f, -2e10f, 3e10f, false)]
    [DataRow(0f, -2.00f, 2e10f, false)]
    [DataRow(-1e30f, -2.00f, 2.00f, false)]
    public void DeficitCoverageBuilderAmountBeyondLimitIsNotJudged(float huge, float need, float surplus, bool expected)
    {
        var state = State([Island(1, surplus), Island(2, huge, huge, need)], Supply(1, 2));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual(expected, coverage.IsCovered(Key(2), Good), "An amount above the limit should leave the deficit as it is");
    }

    /// <summary>
    /// Surplus shared by several islands counts once: too little gives neither, enough gives both, and a further supplier of one lets the shared one serve the other.
    /// </summary>
    /// <param name="surplus">The delta of the supplier</param>
    /// <param name="further">The delta of the supplier that only reaches the first consumer, 0 for none</param>
    /// <param name="expected">The expected result</param>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(3.00f, 0f, "")]
    [DataRow(4.00f, 0f, "2,3")]
    [DataRow(3.00f, 1.00f, "2,3")]
    public void DeficitCoverageBuilderSharedSurplusCountsOnce(float surplus, float further, string expected)
    {
        var state = State([Island(1, surplus), Island(2, -2.00f), Island(3, -2.00f), Island(4, further)], Route(1, Loads(1), Unloads(2), Unloads(3)), Supply(4, 2));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual(expected, CoveredIslands(coverage, 2, 3), "The shared surplus should be spent once");
    }

    /// <summary>
    /// The order of the islands and of the routes changes nothing.
    /// </summary>
    /// <param name="reversed">Whether islands and routes are given backwards</param>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(false)]
    [DataRow(true)]
    public void DeficitCoverageBuilderOrderChangesNothing(bool reversed)
    {
        ContractTickIsland[] islands = [Island(1, 3.00f), Island(2, -2.00f), Island(3, -2.00f), Island(4, 1.00f), Island(5, 1.00f), Island(6, -2.00f)];
        ContractTradeRoute[] routes = [Route(1, Loads(1), Unloads(2), Unloads(3)), Supply(4, 2), Supply(5, 6)];
        var state = State(Order(islands, reversed), Order(routes, reversed));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual("2,3", CoveredIslands(coverage, 2, 3, 6), "The result should not depend on the order of the input");
    }

    /// <summary>
    /// Supply already given is moved to another consumer where that covers more: three suppliers of two consumers each cover all three.
    /// </summary>
    /// <param name="order">The order in which the consumers are given</param>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow("456")]
    [DataRow("465")]
    [DataRow("546")]
    [DataRow("564")]
    [DataRow("645")]
    [DataRow("654")]
    public void DeficitCoverageBuilderReroutesEarlierSupply(string order)
    {
        var consumers = order.Select(id => Island((byte)(id - '0'), -2.00f)).ToArray();
        var suppliers = order.Select(id => Island((byte)(id - '3'), 2.00f)).ToArray();
        var routes = order.Select(id => RerouteRoute((byte)(id - '3'))).ToArray();
        var state = State([.. suppliers, .. consumers], routes);

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual("4,5,6", CoveredIslands(coverage, 4, 5, 6), "Every consumer should be covered, as each surplus can be split to meet all needs");
    }

    /// <summary>
    /// Supply already given can be moved in part and then further: supplier 1 first serves island 4 alone, then hands island 6
    /// one of its 5.00 for each of the two suppliers that take its place there.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void DeficitCoverageBuilderReroutesPartOfEarlierSupply()
    {
        var state = State([Island(1, 5.00f), Island(2, 3.00f), Island(3, 1.00f), Island(8, 1.00f), Island(9, 1.00f), Island(11, 1.00f), Island(4, -5.00f), Island(5, -3.00f), Island(6, -2.00f), Island(7, -2.00f)],
                          Route(1, Loads(1), Unloads(4), Unloads(6)),
                          Route(2, Loads(2), Unloads(5)),
                          Route(3, Loads(3), Unloads(4), Unloads(5)),
                          Route(4, Loads(8), Unloads(4), Unloads(5)),
                          Route(5, Loads(9), Unloads(6), Unloads(7)),
                          Route(6, Loads(11), Unloads(6), Unloads(7)));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual("4,5,6,7", CoveredIslands(coverage, 4, 5, 6, 7), "Every consumer should be covered, as the rest of a moved supply can still be moved");
    }

    /// <summary>
    /// A shortage spreads over suppliers that share consumers: one hundredth short leaves none covered, as any of them may go
    /// without.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void DeficitCoverageBuilderShortageSpreadsOverSharedSuppliers()
    {
        var state = State([Island(1, 2.00f), Island(2, 2.00f), Island(3, -1.00f), Island(4, -2.00f), Island(5, -1.01f)],
                          Route(1, Loads(1), Unloads(3), Unloads(4)),
                          Route(2, Loads(2), Unloads(4), Unloads(5)));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual(string.Empty, CoveredIslands(coverage, 3, 4, 5), "No consumer is covered in every distribution that delivers the most");
    }

    /// <summary>
    /// Supply is followed over stopovers; a stopover with a deficit of its own draws on the same surplus.
    /// </summary>
    /// <param name="stopovers">The number of stopovers</param>
    /// <param name="stopover">The delta of the first stopover</param>
    /// <param name="surplus">The delta of the supplier</param>
    /// <param name="expected">The expected result</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(1, 0f, 2.00f, "2")]
    [DataRow(3, 0f, 2.00f, "2")]
    [DataRow(1, -1.00f, 2.00f, "")]
    [DataRow(1, -1.00f, 3.00f, "2,3")]
    public void DeficitCoverageBuilderFollowsStopovers(int stopovers, float stopover, float surplus, string expected)
    {
        var state = Chain(stopovers, stopover, surplus);

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual(expected, CoveredIslands(coverage, 2, 3, 4, 5), "The supply should be followed over every stopover");
    }

    /// <summary>
    /// Loops, loading and unloading on one island and a station named twice end, and no surplus counts twice.
    /// </summary>
    /// <param name="layout">The shape of the routes</param>
    /// <param name="need">The delta of the consumer</param>
    /// <param name="expected">The expected result</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow("loop", -2.00f, true)]
    [DataRow("loop", -4.00f, false)]
    [DataRow("same island", -2.00f, true)]
    [DataRow("same island", -4.00f, false)]
    [DataRow("station twice", -2.00f, true)]
    [DataRow("station twice", -4.00f, false)]
    public void DeficitCoverageBuilderLoopsEndAndCountOnce(string layout, float need, bool expected)
    {
        var state = State([Island(1, 2.00f), Island(2, need), Island(3)], Layout(layout));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual(expected, coverage.IsCovered(Key(2), Good), "The surplus should count once whatever the shape of the routes");
    }

    /// <summary>
    /// An island no route of the good stops at neither supplies nor is supplied: island 3 has a surplus and island 4 a deficit off every route.
    /// </summary>
    /// <param name="surplus">The delta of the routed supplier</param>
    /// <param name="expected">The expected result</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(2.00f, "2")]
    [DataRow(1.00f, "")]
    public void DeficitCoverageBuilderIslandOnNoRouteTakesNoPart(float surplus, string expected)
    {
        var state = State([Island(1, surplus), Island(2, -2.00f), Island(3, 5.00f), Island(4, -1.00f)], Supply(1, 2));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual(expected, CoveredIslands(coverage, 2, 4), "Only the islands on the route should take part");
    }

    /// <summary>
    /// A supplier in another session counts like any other.
    /// </summary>
    [TestMethod]
    [TestCategory("AC5")]
    public void DeficitCoverageBuilderSupplierInOtherSessionCounts()
    {
        var supplier = Island(1, 2.00f, sessionGuid: 20);
        var state = State([supplier, Island(2, -2.00f)], Route(1, Station(20, 1, [Good], []), Unloads(2)));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.IsTrue(coverage.IsCovered(Key(2), Good), "The supplier of another session should cover the deficit");
    }

    /// <summary>
    /// A route counts when it has more ships than lost ships, with problems or not.
    /// </summary>
    /// <param name="ships">The ships of the route</param>
    /// <param name="lost">The lost ships of the route</param>
    /// <param name="problems">The major and minor problems of the route</param>
    /// <param name="expected">The expected result</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(0, 0, 0, false)]
    [DataRow(2, 2, 0, false)]
    [DataRow(1, 2, 0, false)]
    [DataRow(2, 1, 0, true)]
    [DataRow(2, 0, 3, true)]
    public void DeficitCoverageBuilderRouteCountsByShips(int ships, int lost, int problems, bool expected)
    {
        var state = State([Island(1, 2.00f), Island(2, -2.00f)], Route(1, ships, lost, problems, Loads(1), Unloads(2)));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual(expected, coverage.IsCovered(Key(2), Good), "Only a route with a ship left should supply");
    }

    /// <summary>
    /// Without trade routes, with a set that carries no good or without a tick, nothing is covered.
    /// </summary>
    /// <param name="missing">What the state lacks</param>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow("routes")]
    [DataRow("empty set")]
    [DataRow("goods")]
    [DataRow("tick")]
    public void DeficitCoverageBuilderWithoutRoutesOrGoodsCoversNothing(string missing)
    {
        var state = Without(missing);

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.IsFalse(coverage.IsCovered(Key(2), Good), "There is nothing that could supply the good");
    }

    /// <summary>
    /// A station on an island neither the island list nor the latest tick holds passes nothing on.
    /// </summary>
    [TestMethod]
    [TestCategory("AC8")]
    public void DeficitCoverageBuilderUnknownIslandEndsChain()
    {
        var state = State([Island(1, 2.00f), Island(2, -2.00f)], Supply(1, 9), Supply(9, 2));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.IsFalse(coverage.IsCovered(Key(2), Good), "The unknown island should not pass the good on");
    }

    /// <summary>
    /// A listed island the latest tick has no values for is a stopover, also with an empty name.
    /// </summary>
    /// <param name="name">The name of the stopover</param>
    [TestMethod]
    [TestCategory("AC8")]
    [DataRow("Stopover")]
    [DataRow("")]
    public void DeficitCoverageBuilderKnownIslandWithoutValuesIsStopover(string name)
    {
        var state = State([Island(1, 2.00f), Island(2, -2.00f)], [Listed(9, name)], [Supply(1, 9), Supply(9, 2)]);

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.IsTrue(coverage.IsCovered(Key(2), Good), "The listed island should pass the good on");
    }

    /// <summary>
    /// A delta without a value neither needs nor supplies and does not spoil the other rows; the entry with product GUID 0 is no good.
    /// </summary>
    /// <param name="good">The product GUID</param>
    /// <param name="delta">The delta of the supplier's first row, or none</param>
    /// <param name="second">The delta of the second supplier, 0 for none</param>
    /// <param name="expected">The expected result</param>
    [TestMethod]
    [TestCategory("AC8")]
    [DataRow(1, null, 0f, false)]
    [DataRow(1, null, 2.00f, true)]
    [DataRow(0, 2.00f, 0f, false)]
    public void DeficitCoverageBuilderIgnoresMissingDeltaAndGoodZero(int good, float? delta, float second, bool expected)
    {
        var state = State([Island(1, Session, good, [delta, second]), Island(2, Session, good, [-2.00f, null])], Route(1, Station(Session, 1, [good], []), Station(Session, 2, [], [good])));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual(expected, coverage.IsCovered(Key(2), good), "Neither a missing delta nor product GUID 0 should count");
    }

    /// <summary>
    /// A good listed several times needs the sum of its rows in deficit, and has a surplus only when no row is in deficit.
    /// </summary>
    /// <param name="consumerFirst">The first delta of the consumer</param>
    /// <param name="consumerSecond">The second delta of the consumer</param>
    /// <param name="consumerThird">The third delta of the consumer</param>
    /// <param name="supplierFirst">The first delta of the supplier</param>
    /// <param name="supplierSecond">The second delta of the supplier</param>
    /// <param name="expected">The expected result</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(-1.00f, -1.00f, 5.00f, 2.00f, 0f, true)]
    [DataRow(-1.00f, -1.00f, 5.00f, 1.99f, 0f, false)]
    [DataRow(-2.00f, 0f, 0f, 3.00f, -1.00f, false)]
    [DataRow(-2.00f, 0f, 0f, 1.00f, 1.00f, true)]
    public void DeficitCoverageBuilderRepeatedGoodNeedsSumOfItsDeficits(float consumerFirst, float consumerSecond, float consumerThird, float supplierFirst, float supplierSecond, bool expected)
    {
        var state = State([Island(1, supplierFirst, supplierSecond), Island(2, consumerFirst, consumerSecond, consumerThird)], Supply(1, 2));

        var coverage = DeficitCoverageBuilder.Build(state);

        Assert.AreEqual(expected, coverage.IsCovered(Key(2), Good), "The rows of the good should be combined as the spec says");
    }

    /// <summary>
    /// Creates a state: the islands of the latest tick are listed, with further listed islands the tick lacks.
    /// </summary>
    /// <param name="islands">The islands of the latest tick</param>
    /// <param name="others">The listed islands the tick lacks</param>
    /// <param name="routes">The trade routes, <see langword="null" /> for none received</param>
    /// <returns>The state</returns>
    internal static StoredProfileState State(ContractTickIsland[]? islands, StoredIsland[] others, ContractTradeRoute[]? routes)
    {
        var profileId = new Guid("5a1b2c3d-0000-4000-8000-000000000001");
        var receiveTime = new DateTimeOffset(2026, 11, 13, 12, 0, 0, TimeSpan.Zero);
        var listed = (islands ?? []).Select(island => new StoredIsland
                                                      {
                                                          SessionGuid = island.SessionGuid,
                                                          IslandId = island.IslandId,
                                                          AreaIndex = 0,
                                                          Name = island.Name
                                                      });

        return new StoredProfileState
               {
                   Profile = new StoredProfile
                             {
                                 Id = profileId,
                                 Name = "Profile 7f3c"
                             },
                   LatestTick = islands is null
                                    ? null
                                    : new ContractTick
                                      {
                                          Id = Guid.NewGuid(),
                                          ProfileId = profileId,
                                          ReceiveTime = receiveTime,
                                          GameTime = 3_600_000,
                                          Islands = islands
                                      },
                   Islands = [.. listed, .. others],
                   LatestTradeRoutes = routes is null
                                           ? null
                                           : new ContractTradeRoutes
                                             {
                                                 Id = Guid.NewGuid(),
                                                 ProfileId = profileId,
                                                 ReceiveTime = receiveTime,
                                                 Routes = routes
                                             }
               };
    }

    /// <summary>
    /// Creates an island of the tick with one row of the good per delta.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <param name="deltas">The deltas of the rows</param>
    /// <returns>The island</returns>
    internal static ContractTickIsland Island(byte islandId, params float?[] deltas)
    {
        return Island(islandId, Session, Good, deltas);
    }

    /// <summary>
    /// Creates a route that takes the good from one island to another.
    /// </summary>
    /// <param name="from">The loading island</param>
    /// <param name="to">The unloading island</param>
    /// <returns>The route</returns>
    internal static ContractTradeRoute Supply(byte from, byte to)
    {
        return Route((from * 100) + to, Loads(from), Unloads(to));
    }

    /// <summary>
    /// Creates a state without listed islands beyond those of its tick.
    /// </summary>
    /// <param name="islands">The islands of the latest tick</param>
    /// <param name="routes">The trade routes</param>
    /// <returns>The state</returns>
    private static StoredProfileState State(ContractTickIsland[] islands, params ContractTradeRoute[] routes)
    {
        return State(islands, [], routes);
    }

    /// <summary>
    /// Creates a listed island of the session with area index 0.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <param name="name">The name</param>
    /// <returns>The island</returns>
    private static StoredIsland Listed(byte islandId, string name)
    {
        return new StoredIsland
               {
                   SessionGuid = Session,
                   IslandId = islandId,
                   AreaIndex = 0,
                   Name = name
               };
    }

    /// <summary>
    /// Creates an island of the tick in a session with one row of the good.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <param name="delta">The delta of the row</param>
    /// <param name="sessionGuid">The session GUID</param>
    /// <returns>The island</returns>
    private static ContractTickIsland Island(byte islandId, float delta, int sessionGuid)
    {
        return Island(islandId, sessionGuid, Good, [delta]);
    }

    /// <summary>
    /// Creates an island of the tick.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="good">The product GUID</param>
    /// <param name="deltas">The deltas of the rows</param>
    /// <returns>The island</returns>
    private static ContractTickIsland Island(byte islandId, int sessionGuid, int good, float?[] deltas)
    {
        return new ContractTickIsland
               {
                   SessionGuid = sessionGuid,
                   IslandId = islandId,
                   AreaIndex = 0,
                   SessionId = 1,
                   Name = $"Island {islandId}",
                   Entries = [.. deltas.Select(delta => Entry(good, delta))]
               };
    }

    /// <summary>
    /// Creates a row of a tick; generation and consumption differ from the delta, which alone counts.
    /// </summary>
    /// <param name="good">The product GUID</param>
    /// <param name="delta">The delta</param>
    /// <returns>The row</returns>
    private static ContractTickEntry Entry(int good, float? delta)
    {
        return new ContractTickEntry
               {
                   ProductGuid = good,
                   Generation = 5f + delta,
                   Consumption = 5f,
                   Delta = delta,
                   PerfectGeneration = null,
                   PerfectConsumption = null,
                   BuildingCount = 1,
                   Maintenance = 0,
                   Income = null,
                   Profit = 0,
                   SummedProductivity = null,
                   AverageProductivity = null,
                   WorkforceAmounts = new Dictionary<int, int>(),
                   BuildingAmounts = new Dictionary<int, int>()
               };
    }

    /// <summary>
    /// Creates a station with its goods in area 0.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="islandId">The island ID</param>
    /// <param name="loads">The products loaded</param>
    /// <param name="unloads">The products unloaded</param>
    /// <returns>The station</returns>
    private static ContractTradeRouteStation Station(int sessionGuid, byte islandId, int[] loads, int[] unloads)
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
    /// Creates a station that loads the good.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <returns>The station</returns>
    private static ContractTradeRouteStation Loads(byte islandId)
    {
        return Station(Session, islandId, [Good], []);
    }

    /// <summary>
    /// Creates a station that unloads the good.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <returns>The station</returns>
    private static ContractTradeRouteStation Unloads(byte islandId)
    {
        return Station(Session, islandId, [], [Good]);
    }

    /// <summary>
    /// Creates a route with two ships and no problems.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="stations">The stations</param>
    /// <returns>The route</returns>
    private static ContractTradeRoute Route(int id, params ContractTradeRouteStation[] stations)
    {
        return Route(id, 2, 0, 0, stations);
    }

    /// <summary>
    /// Creates a route.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="ships">The ships</param>
    /// <param name="lost">The lost ships</param>
    /// <param name="problems">The major and minor problems</param>
    /// <param name="stations">The stations</param>
    /// <returns>The route</returns>
    private static ContractTradeRoute Route(int id, int ships, int lost, int problems, params ContractTradeRouteStation[] stations)
    {
        return new ContractTradeRoute
               {
                   Id = id,
                   Name = $"Route {id}",
                   Folder = string.Empty,
                   MajorProblems = problems,
                   MinorProblems = problems,
                   Ships = ships,
                   LostShips = lost,
                   Stations = stations
               };
    }

    /// <summary>
    /// Gives the route of one of the three suppliers of the rerouting case: 1 serves 4 and 6, 2 serves 5 and 6, 3 serves 4 and 5.
    /// </summary>
    /// <param name="supplier">The supplier</param>
    /// <returns>The route</returns>
    private static ContractTradeRoute RerouteRoute(byte supplier)
    {
        return supplier switch
               {
                   1 => Route(1, Loads(1), Unloads(4), Unloads(6)),
                   2 => Route(2, Loads(2), Unloads(5), Unloads(6)),
                   _ => Route(3, Loads(3), Unloads(4), Unloads(5))
               };
    }

    /// <summary>
    /// Creates a chain from supplier 1 over stopovers, numbered from 3, to consumer 2, which needs 2.00.
    /// </summary>
    /// <param name="stopovers">The number of stopovers</param>
    /// <param name="stopover">The delta of the first stopover</param>
    /// <param name="surplus">The delta of the supplier</param>
    /// <returns>The state</returns>
    private static StoredProfileState Chain(int stopovers, float stopover, float surplus)
    {
        byte[] path = [1, .. Enumerable.Range(3, stopovers).Select(id => (byte)id), 2];
        var islands = Enumerable.Range(3, stopovers).Select(id => Island((byte)id, id == 3 ? stopover : 0f));
        var routes = path.Zip(path.Skip(1), Supply).ToArray();

        return State([Island(1, surplus), Island(2, -2.00f), .. islands], routes);
    }

    /// <summary>
    /// Gives routes from supplier 1 to consumer 2 of a shape.
    /// </summary>
    /// <param name="layout">The shape</param>
    /// <returns>The routes</returns>
    private static ContractTradeRoute[] Layout(string layout)
    {
        return layout switch
               {
                   "loop" => [Supply(1, 3), Supply(3, 2), Supply(2, 1), Supply(3, 1)],
                   "same island" => [Route(1, Station(Session, 1, [Good], [Good]), Station(Session, 2, [Good], [Good]))],
                   _ => [Route(1, Loads(1), Unloads(2), Loads(1), Unloads(2))]
               };
    }

    /// <summary>
    /// Creates a state of a supplier and a consumer that lacks one thing supply needs.
    /// </summary>
    /// <param name="missing">What is lacking</param>
    /// <returns>The state</returns>
    private static StoredProfileState Without(string missing)
    {
        ContractTickIsland[] islands = [Island(1, 2.00f), Island(2, -2.00f)];

        return missing switch
               {
                   "routes" => State(islands, [], null),
                   "empty set" => State(islands, [], []),
                   "goods" => State(islands, [], [Route(1, Station(Session, 1, [], []), Station(Session, 2, [], []))]),
                   _ => State(null, [Listed(1, "Island 1"), Listed(2, "Island 2")], [Supply(1, 2)])
               };
    }

    /// <summary>
    /// Gives items forwards or backwards.
    /// </summary>
    /// <typeparam name="T">The type of the items</typeparam>
    /// <param name="items">The items</param>
    /// <param name="reversed">Whether to reverse them</param>
    /// <returns>The items</returns>
    private static T[] Order<T>(T[] items, bool reversed)
    {
        return reversed
                   ? [.. items.Reverse()]
                   : items;
    }

    /// <summary>
    /// Gives the key of an island of the session.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <returns>The key</returns>
    private static IslandKey Key(byte islandId)
    {
        return new IslandKey(Session, islandId, 0);
    }

    /// <summary>
    /// Gives the islands among some whose deficit of the good is covered.
    /// </summary>
    /// <param name="coverage">The coverage</param>
    /// <param name="islandIds">The islands asked for</param>
    /// <returns>The IDs, separated by commas</returns>
    private static string CoveredIslands(DeficitCoverage coverage, params byte[] islandIds)
    {
        return string.Join(',', islandIds.Where(id => coverage.IsCovered(Key(id), Good)));
    }

    #endregion // Methods
}