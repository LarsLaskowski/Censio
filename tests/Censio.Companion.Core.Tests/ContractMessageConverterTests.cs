using System.Globalization;

using Censio.Contracts;
using Censio.Pipe;
using Censio.Pipe.Tests;

namespace Censio.Companion.Core.Tests;

/// <summary>
/// Tests for <see cref="ContractMessageConverter" />.
/// </summary>
[TestClass]
public sealed class ContractMessageConverterTests
{
    #region Fields

    /// <summary>
    /// A profile identity.
    /// </summary>
    private static readonly Guid _profile = Guid.Parse("aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee");

    /// <summary>
    /// A receive time with seven fractional digits.
    /// </summary>
    private static readonly DateTimeOffset _time = new DateTimeOffset(2026, 11, 12, 10, 20, 30, TimeSpan.Zero).AddTicks(1234567);

    /// <summary>
    /// The finite values of the eight floats of an entry, in field order, distinct and not exactly representable in a short form.
    /// </summary>
    private static readonly float[] _floats = [1f / 3f, 0.1f, -2.5f, 123456.79f, -0f, float.Epsilon, float.MaxValue, float.MinValue];

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="ContractMessageConverterTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public ContractMessageConverterTests(TestContext testContext)
    {
        TestContext = testContext;
    }

    #endregion // Constructors

    #region Properties

    /// <summary>
    /// Gets the test context.
    /// </summary>
    public TestContext TestContext { get; }

    /// <summary>
    /// Gets the non-finite cases: the index of the float field (generation, consumption, delta, perfect generation, perfect
    /// consumption, income, summed productivity, average productivity) and the value the game sent.
    /// </summary>
    private static IEnumerable<object[]> NonFiniteRows => Enumerable.Range(0, 8).SelectMany(index => new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity }.Select(value => new object[] { index, value }));

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Each of the six pipe states maps to the contract pipe state of the same name, and the status is written and read back.
    /// </summary>
    /// <param name="state">The pipe state</param>
    /// <param name="expected">The contract pipe state</param>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(PipeConnectionState.WaitingForGame, ContractPipeState.WaitingForGame)]
    [DataRow(PipeConnectionState.Connected, ContractPipeState.Connected)]
    [DataRow(PipeConnectionState.Receiving, ContractPipeState.Receiving)]
    [DataRow(PipeConnectionState.PipeBusy, ContractPipeState.PipeBusy)]
    [DataRow(PipeConnectionState.ProtocolMismatch, ContractPipeState.ProtocolMismatch)]
    [DataRow(PipeConnectionState.Error, ContractPipeState.Error)]
    public void ContractMessageConverterStatusMapsEveryPipeState(PipeConnectionState state, ContractPipeState expected)
    {
        // Arrange
        // Act
        var status = ContractMessageConverter.ToStatus(state);

        // Assert
        Assert.AreEqual(expected, status.PipeState, $"The state {state} should map to {expected}");
        Assert.AreEqual(expected, RoundTrip<ContractStatus>(status, state.ToString()).PipeState, $"The status {expected} should read back");
    }

    /// <summary>
    /// An undefined pipe state has no contract pipe state and is rejected.
    /// </summary>
    [TestMethod]
    public void ContractMessageConverterStatusOfUndefinedPipeStateThrows()
    {
        // Arrange
        var state = (PipeConnectionState)99;

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => ContractMessageConverter.ToStatus(state), "An undefined pipe state should be rejected");

        // Assert
        Assert.AreEqual("state", exception.ParamName, "The exception should name the parameter");
        Assert.AreEqual(state, exception.ActualValue, "The exception should carry the undefined state");
    }

    /// <summary>
    /// A pipe tick converts to a contract tick that carries every island with key, session ID and name, every entry with
    /// its eleven values and both maps, the receive time and the game time, exact, also after a write and a read.
    /// </summary>
    [TestMethod]
    [TestCategory("AC2")]
    public void ContractMessageConverterTickCarriesEveryValueOfThePipeTick()
    {
        // Arrange
        var tick = CreateFullTick();

        // Act
        var converted = ContractMessageConverter.ToTick(tick, _profile);

        // Assert
        Assert.AreNotEqual(Guid.Empty, converted.Id, "The tick should get an identity");
        Assert.AreEqual(_profile, converted.ProfileId, "The tick should carry the profile it was converted for");
        Assert.AreEqual(DescribePipe(tick), DescribeContract(converted), "The converted tick should carry every value of the pipe tick");

        var read = RoundTrip<ContractTick>(converted, "full tick");

        Assert.AreEqual(converted.Id, read.Id, "The identity should read back");
        Assert.AreEqual(_profile, read.ProfileId, "The profile should read back");
        Assert.AreEqual(DescribePipe(tick), DescribeContract(read), "The tick read back should carry every value of the pipe tick");
    }

    /// <summary>
    /// A non-finite float in any of the eight float fields crosses as no value, never 0, through write and read; every other
    /// value stays unchanged.
    /// </summary>
    /// <param name="field">The index of the float field</param>
    /// <param name="value">The non-finite value the game sent</param>
    [TestMethod]
    [TestCategory("AC3")]
    [DynamicData(nameof(NonFiniteRows))]
    public void ContractMessageConverterNonFiniteFloatCrossesAsNoValue(int field, float value)
    {
        // Arrange
        var tick = CreateTick(CreateIsland(new PipeIslandKey(180023, 1, 0), 2, "Isle", CreateEntry(1010017, WithValue(field, value))));

        // Act
        var converted = ContractMessageConverter.ToTick(tick, _profile);

        // Assert
        var entry = RoundTrip<ContractTick>(converted, $"field {field} {value}").Islands[0].Entries[0];

        Assert.AreSequenceEqual(ExpectedBits(field), [.. Floats(entry).Select(Bits)], $"Field {field} should read back as no value and every other float unchanged: {value}");
        Assert.AreEqual(17, entry.BuildingCount, "The building count should stay unchanged");
        Assert.AreEqual(-250, entry.Maintenance, "The maintenance should stay unchanged");
        Assert.AreEqual(int.MaxValue, entry.Profit, "The profit should stay unchanged");
    }

    /// <summary>
    /// Session events and ticks converted separately from equal input get different identities, none of them all zero.
    /// </summary>
    [TestMethod]
    [TestCategory("AC9")]
    public void ContractMessageConverterSessionEventsTakenSeparatelyGetDifferentIdentities()
    {
        // Arrange
        var tick = CreateFullTick();

        // Act
        var identities = new[]
                         {
                             ContractMessageConverter.ToSessionEnd(_profile, _time).Id,
                             ContractMessageConverter.ToSessionEnd(_profile, _time).Id,
                             ContractMessageConverter.ToSessionStart(_profile, _time).Id,
                             ContractMessageConverter.ToSessionStart(_profile, _time).Id,
                             ContractMessageConverter.ToTick(tick, _profile).Id,
                             ContractMessageConverter.ToTick(tick, _profile).Id
                         };

        // Assert
        Assert.DoesNotContain(Guid.Empty, identities, "No message should get the all-zero identity");
        Assert.HasCount(identities.Length, identities.Distinct().ToArray(), "Every message taken separately should get its own identity");
    }

    /// <summary>
    /// A session start and a session end carry the receive time and the profile the caller gives, also after a write and a read.
    /// </summary>
    [TestMethod]
    [TestCategory("AC9")]
    public void ContractMessageConverterSessionEventCarriesItsReceiveTime()
    {
        // Arrange
        var startTime = _time.AddTicks(3);
        var endTime = _time.AddSeconds(7).AddTicks(9);

        // Act
        var events = new ContractMessage[] { ContractMessageConverter.ToSessionStart(_profile, startTime), ContractMessageConverter.ToSessionEnd(_profile, endTime) };

        // Assert
        Assert.AreEqual($"{_profile}|{startTime.UtcTicks}|{TimeSpan.Zero}", DescribeEvent(events[0]), "The session start should carry the profile and receive time it was given");
        Assert.AreEqual($"{_profile}|{endTime.UtcTicks}|{TimeSpan.Zero}", DescribeEvent(events[1]), "The session end should carry the profile and receive time it was given");
        Assert.AreEqual(DescribeEvent(events[0]), DescribeEvent(RoundTrip<ContractSessionStart>(events[0], "session start")), "The session start should read back with its profile and receive time");
        Assert.AreEqual(DescribeEvent(events[1]), DescribeEvent(RoundTrip<ContractSessionEnd>(events[1], "session end")), "The session end should read back with its profile and receive time");
    }

    /// <summary>
    /// The trade routes convert to a contract message that keeps the routes in their order, each with its ID, name, folder
    /// and four counts as the game sent them, and its stations in route order by their island key; the receive time is
    /// taken in UTC, the profile is the caller's, and the message reads back unchanged after a write.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void ContractMessageConverterToTradeRoutesKeepsRoutesInOrder()
    {
        // Arrange
        var message = CreateTradeRoutes();
        var receiveTime = _time.ToOffset(TimeSpan.FromHours(2));

        // Act
        var converted = ContractMessageConverter.ToTradeRoutes(message, _profile, receiveTime);

        // Assert
        Assert.AreNotEqual(Guid.Empty, converted.Id, "The trade routes should get an identity");
        Assert.AreEqual(_profile, converted.ProfileId, "The trade routes should carry the profile they were converted for");
        Assert.AreEqual(_time.UtcTicks, converted.ReceiveTime.UtcTicks, "The trade routes should carry the receive time they were given");
        Assert.AreEqual(TimeSpan.Zero, converted.ReceiveTime.Offset, "The receive time should be taken in UTC");
        Assert.AreEqual(DescribePipeRoutes(message), DescribeContractRoutes(converted), "The routes and their stations should keep their order and values");

        var read = RoundTrip<ContractTradeRoutes>(converted, "trade routes");

        Assert.AreEqual(converted.Id, read.Id, "The identity should read back");
        Assert.AreEqual(DescribePipeRoutes(message), DescribeContractRoutes(read), "The routes read back should keep their order and values");
    }

    /// <summary>
    /// Trade routes without routes convert to a message without routes, and equal trade routes converted twice get
    /// different identities.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void ContractMessageConverterToTradeRoutesTakenSeparatelyGetDifferentIdentities()
    {
        // Arrange
        var message = new TradeRoutesMessage
                      {
                          Routes = []
                      };

        // Act
        var converted = new[] { ContractMessageConverter.ToTradeRoutes(message, _profile, _time), ContractMessageConverter.ToTradeRoutes(message, _profile, _time) };

        // Assert
        Assert.IsEmpty(converted[0].Routes, "Trade routes without routes should convert without routes");
        Assert.AreNotEqual(converted[0].Id, converted[1].Id, "Trade routes converted separately should get their own identities");
    }

    /// <summary>
    /// A message written again under another profile differs from the original only in its profile: its message identity,
    /// receive time and every other value stay, so the server sees a resent message; a status carries no profile and gives
    /// <see langword="null" /> (spec AC4).
    /// </summary>
    /// <param name="kind">The kind of the message: tick, tradeRoutes, sessionStart, sessionEnd or status</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow("tick", DisplayName = "Tick")]
    [DataRow("tradeRoutes", DisplayName = "Trade routes")]
    [DataRow("sessionStart", DisplayName = "Session start")]
    [DataRow("sessionEnd", DisplayName = "Session end")]
    [DataRow("status", DisplayName = "Status")]
    public void ContractMessageConverterWithProfileReplacesOnlyProfile(string kind)
    {
        // Arrange
        var other = Guid.Parse("bbbbbbbb-cccc-4ddd-8eee-ffffffffffff");
        ContractMessage message = kind switch
                                  {
                                      "tick" => ContractMessageConverter.ToTick(CreateFullTick(), _profile),
                                      "tradeRoutes" => ContractMessageConverter.ToTradeRoutes(CreateTradeRoutes(), _profile, _time),
                                      "sessionStart" => ContractMessageConverter.ToSessionStart(_profile, _time),
                                      "sessionEnd" => ContractMessageConverter.ToSessionEnd(_profile, _time),
                                      _ => ContractMessageConverter.ToStatus(PipeConnectionState.Receiving)
                                  };

        // Act
        var result = ContractMessageConverter.WithProfile(message, other);

        // Assert
        if (kind == "status")
        {
            Assert.IsNull(result, "A status carries no profile and should give no message");

            return;
        }

        Assert.IsNotNull(result, $"The message should be written again under the profile: {kind}");
        Assert.AreEqual(message.GetType(), result.GetType(), $"The kind of the message should stay: {kind}");

        var expected = WrittenText(message).Replace(_profile.ToString("D"), other.ToString("D"), StringComparison.Ordinal);

        Assert.AreNotEqual(expected, WrittenText(message), $"The original should name its profile, or the comparison proves nothing: {kind}");
        Assert.AreEqual(expected, WrittenText(result), $"Only the profile should change, the message identity and every value stay: {kind}");
    }

    /// <summary>
    /// A station of the contract carries each good once per direction, in pipe order, and nothing else of the good: a good
    /// repeated per ship slot, or in both directions, stands once in each list.
    /// </summary>
    [TestMethod]
    [TestCategory("AC9")]
    public void ContractMessageConverterTradeRoutesCarryDistinctGoodsByDirection()
    {
        // Arrange
        var station = CreateGoodsStation((1010017, true), (1010019, false), (1010017, true), (1010017, false), (1010021, true), (1010019, false));
        var message = new TradeRoutesMessage
                      {
                          Routes = [CreateRoute(7, "Via", "North", [0, 0, 1, 0], station, CreateGoodsStation())]
                      };

        // Act
        var converted = ContractMessageConverter.ToTradeRoutes(message, _profile, _time);

        // Assert
        var written = WrittenText(converted);

        Assert.Contains("""{"sessionGuid":180023,"islandId":2,"areaIndex":0,"loads":[1010017,1010021],"unloads":[1010019,1010017]}""", written, "Each good should cross once per direction, in pipe order, with nothing else");
        Assert.Contains("""{"sessionGuid":180023,"islandId":2,"areaIndex":0,"loads":[],"unloads":[]}""", written, "A station without goods should carry empty lists");
    }

    /// <summary>
    /// The largest trade-routes frames the pipe reader accepts, and a real one, are converted, written and read: a frame
    /// full of stations, a frame full of stations of 256 goods, and the last trade routes of a recording.
    /// </summary>
    /// <param name="frame">The frame: stations, goods or fixture</param>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow("stations", DisplayName = "As many stations as 1 MiB holds")]
    [DataRow("goods", DisplayName = "256 goods a station until 1 MiB is full")]
    [DataRow("fixture", DisplayName = "A frame of the recording")]
    public async Task ContractMessageConverterLargestFramesCrossTheContract(string frame)
    {
        // Arrange
        var message = await LargestTradeRoutesAsync(frame, TestContext.CancellationToken);
        var stations = message.Routes.SelectMany(route => route.Stations).ToList();
        var expected = stations.Sum(station => station.Goods.Where(good => good.Loading).Select(good => good.ProductGuid).Distinct().Count()
                                               + station.Goods.Where(good => good.Loading == false).Select(good => good.ProductGuid).Distinct().Count());

        // Act
        var converted = ContractMessageConverter.ToTradeRoutes(message, _profile, _time);

        // Assert
        var read = RoundTrip<ContractTradeRoutes>(converted, frame);
        var readStations = read.Routes.SelectMany(route => route.Stations).ToList();

        Assert.HasCount(stations.Count, readStations, $"Every station should cross: {frame}");
        Assert.AreEqual(expected, readStations.Sum(station => station.Loads.Count + station.Unloads.Count), $"Every good of every station should cross once per direction: {frame}");
    }

    /// <summary>
    /// Writes a message and reads it back, asserting neither step refuses it.
    /// </summary>
    /// <typeparam name="T">The expected message type</typeparam>
    /// <param name="message">The message</param>
    /// <param name="context">What the case was, for the messages</param>
    /// <returns>The message read back</returns>
    private static T RoundTrip<T>(ContractMessage message, string context)
        where T : ContractMessage
    {
        var written = ContractWriter.Write(message);

        Assert.IsNull(written.Error, "The message should be written: " + context);

        var read = ContractReader.Read(written.Utf8Json.Span);

        Assert.IsNull(read.Error, "The message should be read back: " + context);

        return Assert.IsInstanceOfType<T>(read.Message, "The message should read back with its type: " + context);
    }

    /// <summary>
    /// Returns the bits of the finite float values with one field as no value.
    /// </summary>
    /// <param name="field">The index of the field without a value</param>
    /// <returns>The eight descriptions</returns>
    private static string[] ExpectedBits(int field)
    {
        var bits = _floats.Select(value => Bits(value)).ToArray();

        bits[field] = Bits(null);

        return bits;
    }

    /// <summary>
    /// Returns the finite float values with one field replaced.
    /// </summary>
    /// <param name="field">The index of the field</param>
    /// <param name="value">The value of the field</param>
    /// <returns>The eight values</returns>
    private static float[] WithValue(int field, float value)
    {
        var values = _floats.ToArray();

        values[field] = value;

        return values;
    }

    /// <summary>
    /// Creates a pipe tick of the receive time and game time of these tests.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <returns>The tick</returns>
    private static PipeTick CreateTick(params PipeTickIsland[] islands)
    {
        return new PipeTick
               {
                   GameTime = 987654321012,
                   ReceiveTime = _time,
                   Islands = islands,
                   CloseReason = PipeTickCloseReason.GameTimeChanged
               };
    }

    /// <summary>
    /// Creates a pipe tick of every value: islands of distinct keys, an island without entries, a repeated product GUID,
    /// negative GUIDs, a name of replacement characters and maps given in descending order.
    /// </summary>
    /// <returns>The tick</returns>
    private static PipeTick CreateFullTick()
    {
        return CreateTick(CreateIsland(new PipeIslandKey(180023, 1, 0), 2, "Isle Alpha", CreateEntry(1010017, _floats), CreateEntry(1010017, [.. _floats.Reverse()])),
                          CreateIsland(new PipeIslandKey(-180045, 255, 255), 255, new string((char)0xFFFD, 255), CreateEntry(-5, _floats)),
                          CreateIsland(new PipeIslandKey(180023, 2, 0), 0, string.Empty));
    }

    /// <summary>
    /// Creates a pipe island.
    /// </summary>
    /// <param name="key">The key</param>
    /// <param name="sessionId">The session ID</param>
    /// <param name="name">The name</param>
    /// <param name="entries">The entries</param>
    /// <returns>The island</returns>
    private static PipeTickIsland CreateIsland(PipeIslandKey key, byte sessionId, string name, params ProductionEntry[] entries)
    {
        return new PipeTickIsland
               {
                   Key = key,
                   SessionId = sessionId,
                   Name = name,
                   Entries = entries
               };
    }

    /// <summary>
    /// Creates a pipe entry of eight float values, fixed integers and maps in descending GUID order.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="floats">The eight float values in field order</param>
    /// <returns>The entry</returns>
    private static ProductionEntry CreateEntry(int productGuid, float[] floats)
    {
        return new ProductionEntry
               {
                   ProductGuid = productGuid,
                   Generation = floats[0],
                   Consumption = floats[1],
                   Delta = floats[2],
                   PerfectGeneration = floats[3],
                   PerfectConsumption = floats[4],
                   BuildingCount = 17,
                   Maintenance = -250,
                   Income = floats[5],
                   Profit = int.MaxValue,
                   SummedProductivity = floats[6],
                   AverageProductivity = floats[7],
                   WorkforceAmounts = new Dictionary<int, int>
                                      {
                                          [1010053] = 0,
                                          [1010052] = 40,
                                          [-9] = int.MinValue
                                      },
                   BuildingAmounts = new Dictionary<int, int>
                                     {
                                         [1010343] = 3
                                     }
               };
    }

    /// <summary>
    /// Returns the eight floats of a contract entry in field order.
    /// </summary>
    /// <param name="entry">The entry</param>
    /// <returns>The values</returns>
    private static float?[] Floats(ContractTickEntry entry)
    {
        return [entry.Generation, entry.Consumption, entry.Delta, entry.PerfectGeneration, entry.PerfectConsumption, entry.Income, entry.SummedProductivity, entry.AverageProductivity];
    }

    /// <summary>
    /// Describes a float by its bits, or a dash for no value.
    /// </summary>
    /// <param name="value">The value</param>
    /// <returns>The description</returns>
    private static string Bits(float? value)
    {
        return value is null ? "-" : BitConverter.SingleToInt32Bits(value.Value).ToString("x8", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Describes a map in GUID order.
    /// </summary>
    /// <param name="map">The map</param>
    /// <returns>The description</returns>
    private static string DescribeMap(IReadOnlyDictionary<int, int> map)
    {
        return string.Join(",", map.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}={pair.Value}"));
    }

    /// <summary>
    /// Describes every value of a pipe tick that crosses the contract.
    /// </summary>
    /// <param name="tick">The tick</param>
    /// <returns>The description</returns>
    private static string DescribePipe(PipeTick tick)
    {
        var islands = tick.Islands.Select(island => $"{island.Key.SessionGuid}/{island.Key.IslandId}/{island.Key.AreaIndex}/{island.SessionId}/{island.Name.Length}:{island.Name}[{string.Join(" ", island.Entries.Select(entry => $"{entry.ProductGuid}:{Bits(entry.Generation)},{Bits(entry.Consumption)},{Bits(entry.Delta)},{Bits(entry.PerfectGeneration)},{Bits(entry.PerfectConsumption)},{entry.BuildingCount},{entry.Maintenance},{Bits(entry.Income)},{entry.Profit},{Bits(entry.SummedProductivity)},{Bits(entry.AverageProductivity)},w{DescribeMap(entry.WorkforceAmounts)},b{DescribeMap(entry.BuildingAmounts)}"))}]");

        return $"{tick.ReceiveTime.UtcTicks}|{tick.ReceiveTime.Offset}|{tick.GameTime}|{string.Join(";", islands)}";
    }

    /// <summary>
    /// Describes every value of a contract tick in the form of <see cref="DescribePipe" />.
    /// </summary>
    /// <param name="tick">The tick</param>
    /// <returns>The description</returns>
    private static string DescribeContract(ContractTick tick)
    {
        var islands = tick.Islands.Select(island => $"{island.SessionGuid}/{island.IslandId}/{island.AreaIndex}/{island.SessionId}/{island.Name.Length}:{island.Name}[{string.Join(" ", island.Entries.Select(entry => $"{entry.ProductGuid}:{Bits(entry.Generation)},{Bits(entry.Consumption)},{Bits(entry.Delta)},{Bits(entry.PerfectGeneration)},{Bits(entry.PerfectConsumption)},{entry.BuildingCount},{entry.Maintenance},{Bits(entry.Income)},{entry.Profit},{Bits(entry.SummedProductivity)},{Bits(entry.AverageProductivity)},w{DescribeMap(entry.WorkforceAmounts)},b{DescribeMap(entry.BuildingAmounts)}"))}]");

        return $"{tick.ReceiveTime.UtcTicks}|{tick.ReceiveTime.Offset}|{tick.GameTime}|{string.Join(";", islands)}";
    }

    /// <summary>
    /// Creates trade routes of every value: a repeated route ID and name, an empty name and folder, counts at the ends of
    /// the int32 range and lost ships above ships, stations of distinct and repeated keys with goods, flags and owners, and
    /// a route without stations.
    /// </summary>
    /// <returns>The trade routes</returns>
    private static TradeRoutesMessage CreateTradeRoutes()
    {
        return new TradeRoutesMessage
               {
                   Routes = [
                                CreateRoute(7, "Via Appia", "North", [3, 1, 2, 1], CreateStation(180023, 2, 0), CreateStation(-180045, 255, 255), CreateStation(180023, 2, 0)),
                                CreateRoute(3, string.Empty, string.Empty, [int.MaxValue, int.MinValue, 1, 4]),
                                CreateRoute(7, "Via Appia", "South", [0, -1, 2, 0], CreateStation(180023, 1, 0))
                            ]
               };
    }

    /// <summary>
    /// Creates a pipe trade route.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="name">The name</param>
    /// <param name="folder">The folder</param>
    /// <param name="counts">The major problems, minor problems, ships and lost ships</param>
    /// <param name="stations">The stations in route order</param>
    /// <returns>The route</returns>
    private static TradeRoute CreateRoute(int id, string name, string folder, int[] counts, params TradeRouteStation[] stations)
    {
        return new TradeRoute
               {
                   Id = id,
                   Name = name,
                   Folder = folder,
                   MajorProblems = counts[0],
                   MinorProblems = counts[1],
                   Ships = counts[2],
                   LostShips = counts[3],
                   Stations = stations
               };
    }

    /// <summary>
    /// Creates a pipe station with goods, a session ID, an owner and flags that do not cross the contract.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="islandId">The island ID</param>
    /// <param name="areaIndex">The area index</param>
    /// <returns>The station</returns>
    private static TradeRouteStation CreateStation(int sessionGuid, byte islandId, byte areaIndex)
    {
        return new TradeRouteStation
               {
                   Id = 9,
                   SessionId = 4,
                   IslandId = islandId,
                   AreaIndex = areaIndex,
                   SessionGuid = sessionGuid,
                   Owner = 41,
                   ThrowOverboard = true,
                   WaitUntilFull = true,
                   WaitUntilEmpty = false,
                   Goods = [
                               new TradeRouteGood
                               {
                                   ProductGuid = 1010017,
                                   Amount = 50,
                                   Loading = true
                               }
                           ]
               };
    }

    /// <summary>
    /// Creates a pipe station with goods.
    /// </summary>
    /// <param name="goods">The product GUID and the loading flag of each good</param>
    /// <returns>The station</returns>
    private static TradeRouteStation CreateGoodsStation(params (int ProductGuid, bool Loading)[] goods)
    {
        return new TradeRouteStation
               {
                   Id = 9,
                   SessionId = 4,
                   IslandId = 2,
                   AreaIndex = 0,
                   SessionGuid = 180023,
                   Owner = 41,
                   ThrowOverboard = true,
                   WaitUntilFull = true,
                   WaitUntilEmpty = false,
                   Goods = [
                               .. goods.Select(good => new TradeRouteGood
                                                       {
                                                           ProductGuid = good.ProductGuid,
                                                           Amount = 50,
                                                           Loading = good.Loading
                                                       })
                           ]
               };
    }

    /// <summary>
    /// Parses a trade-routes frame of routes of 256 stations, after checking that the frame reader accepts its length and
    /// that it is full.
    /// </summary>
    /// <param name="stations">The stations</param>
    /// <returns>The pipe message</returns>
    private static TradeRoutesMessage ParseFullFrame(IReadOnlyList<TradeRouteStation> stations)
    {
        var routes = stations.Chunk(256).Select(chunk => CreateRoute(7, string.Empty, string.Empty, [0, 0, 1, 0], chunk)).ToList();
        var frame = new PipeFrameBuilder().Byte((byte)PipeMessageType.TradeRoutes).TradeRoutes(routes).Build();

        Assert.IsLessThanOrEqualTo(PipeProtocol.MaxFrameLength, frame.Length, "The frame should be one the pipe reader accepts");
        Assert.IsGreaterThan(PipeProtocol.MaxFrameLength - 2400, frame.Length, "The frame should be full, or it proves no bound");

        return Assert.IsInstanceOfType<TradeRoutesMessage>(PipeMessageParser.Parse(frame).Message, "The frame should parse");
    }

    /// <summary>
    /// Builds the stations of a frame full of stations without goods: a station takes 20 bytes, a route without name and
    /// folder 32.
    /// </summary>
    /// <returns>The stations</returns>
    private static List<TradeRouteStation> StationsFillingAFrame()
    {
        const int stationBytes = 20;
        const int routeBytes = 32;
        var room = PipeProtocol.MaxFrameLength - 5;
        var routes = (room / (256 * stationBytes)) + 1;

        return [.. Enumerable.Repeat(CreateGoodsStation(), (room - (routes * routeBytes)) / stationBytes)];
    }

    /// <summary>
    /// Builds the stations of a frame full of stations of 256 distinct goods in two routes, the last one with as many as
    /// still fit: a good takes 9 bytes.
    /// </summary>
    /// <returns>The stations</returns>
    private static List<TradeRouteStation> StationsFillingAFrameWithGoods()
    {
        const int stationBytes = 20;
        const int fullBytes = stationBytes + (256 * 9);
        const int routeBytes = 32;
        var goods = Enumerable.Range(1, 256).Select(guid => (guid, guid % 2 == 0)).ToArray();
        var room = PipeProtocol.MaxFrameLength - 5 - (2 * routeBytes);
        var count = room / fullBytes;
        var rest = Math.Max((room - (count * fullBytes) - stationBytes) / 9, 0);

        return [.. Enumerable.Repeat(CreateGoodsStation(goods), count), CreateGoodsStation([.. goods.Take(rest)])];
    }

    /// <summary>
    /// Gets the trade routes of a case of the largest frames.
    /// </summary>
    /// <param name="frame">The frame: stations, goods or fixture</param>
    /// <param name="cancellationToken">A token to cancel the reading</param>
    /// <returns>The pipe message</returns>
    private static async Task<TradeRoutesMessage> LargestTradeRoutesAsync(string frame, CancellationToken cancellationToken)
    {
        return frame switch
               {
                   "stations" => ParseFullFrame(StationsFillingAFrame()),
                   "goods" => ParseFullFrame(StationsFillingAFrameWithGoods()),
                   _ => await ReadLastFixtureTradeRoutesAsync(cancellationToken)
               };
    }

    /// <summary>
    /// Reads the last trade routes of the recording with trade routes.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the reading</param>
    /// <returns>The pipe message</returns>
    private static async Task<TradeRoutesMessage> ReadLastFixtureTradeRoutesAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Pipe", "protocol-3-trade-routes.jsonl");

        using var replay = new PipeReplayStream(File.OpenRead(path), PipeReplaySpeed.Maximum, new PipeReplayClock(DateTimeOffset.UnixEpoch), TimeProvider.System);

        var reader = new PipeMessageReader(replay);
        TradeRoutesMessage? last = null;
        var result = await reader.ReadAsync(cancellationToken);

        while (result.Kind != PipeReadResultKind.EndOfStream)
        {
            last = result.Message as TradeRoutesMessage ?? last;
            result = await reader.ReadAsync(cancellationToken);
        }

        return last ?? throw new InvalidOperationException("The recording holds no trade routes");
    }

    /// <summary>
    /// Describes the routes of pipe trade routes with the values that cross the contract, in their order.
    /// </summary>
    /// <param name="message">The pipe trade routes</param>
    /// <returns>The description</returns>
    private static string DescribePipeRoutes(TradeRoutesMessage message)
    {
        return string.Join(";", message.Routes.Select(route => $"{route.Id}/{route.Name.Length}:{route.Name}/{route.Folder.Length}:{route.Folder}/{route.MajorProblems},{route.MinorProblems},{route.Ships},{route.LostShips}[{string.Join(" ", route.Stations.Select(station => $"{station.SessionGuid}/{station.IslandId}/{station.AreaIndex}"))}]"));
    }

    /// <summary>
    /// Describes the routes of contract trade routes in the form of <see cref="DescribePipeRoutes" />.
    /// </summary>
    /// <param name="message">The contract trade routes</param>
    /// <returns>The description</returns>
    private static string DescribeContractRoutes(ContractTradeRoutes message)
    {
        return string.Join(";", message.Routes.Select(route => $"{route.Id}/{route.Name.Length}:{route.Name}/{route.Folder.Length}:{route.Folder}/{route.MajorProblems},{route.MinorProblems},{route.Ships},{route.LostShips}[{string.Join(" ", route.Stations.Select(station => $"{station.SessionGuid}/{station.IslandId}/{station.AreaIndex}"))}]"));
    }

    /// <summary>
    /// Writes a message as the contract writer does.
    /// </summary>
    /// <param name="message">The message</param>
    /// <returns>The JSON text</returns>
    private static string WrittenText(ContractMessage message)
    {
        return System.Text.Encoding.UTF8.GetString(ContractWriter.Write(message).Utf8Json.Span);
    }

    /// <summary>
    /// Describes the profile and receive time of a session event.
    /// </summary>
    /// <param name="message">The session start or session end</param>
    /// <returns>The description</returns>
    private static string DescribeEvent(ContractMessage message)
    {
        return message switch
               {
                   ContractSessionStart start => $"{start.ProfileId}|{start.ReceiveTime.UtcTicks}|{start.ReceiveTime.Offset}",
                   ContractSessionEnd end => $"{end.ProfileId}|{end.ReceiveTime.UtcTicks}|{end.ReceiveTime.Offset}",
                   _ => message.GetType().Name
               };
    }

    #endregion // Methods
}