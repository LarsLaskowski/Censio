using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace Censio.Pipe.Tests;

/// <summary>
/// Tests for <see cref="PipeRecordingAnonymiser" />.
/// </summary>
[TestClass]
public sealed class PipeRecordingAnonymiserTests
{
    #region Constants

    /// <summary>
    /// A draw that goes upwards, with a magnitude of three quarters.
    /// </summary>
    private const double Up = 0.75;

    /// <summary>
    /// A draw that goes downwards, with a magnitude of one quarter.
    /// </summary>
    private const double Down = 0.25;

    /// <summary>
    /// The factor of an upwards draw of <see cref="Up" />: 1.01 + 0.19 × 0.75.
    /// </summary>
    private const double UpFactor = 1.1525;

    /// <summary>
    /// The factor of a downwards draw of <see cref="Down" />: 0.80 + 0.19 × 0.25.
    /// </summary>
    private const double DownFactor = 0.8475;

    /// <summary>
    /// The factor of the lower range for a magnitude of <see cref="Up" />: 0.80 + 0.19 × 0.75.
    /// </summary>
    private const double LowerUpFactor = 0.9425;

    /// <summary>
    /// The relative tolerance of a factor computed from float32 values.
    /// </summary>
    private const double FactorTolerance = 1e-6;

    /// <summary>
    /// The offset of the generation in an entry.
    /// </summary>
    private const int GenerationOffset = 4;

    /// <summary>
    /// The offset of the consumption in an entry.
    /// </summary>
    private const int ConsumptionOffset = 8;

    /// <summary>
    /// The offset of the delta in an entry.
    /// </summary>
    private const int DeltaOffset = 12;

    /// <summary>
    /// The offset of the perfect generation in an entry.
    /// </summary>
    private const int PerfectGenerationOffset = 16;

    /// <summary>
    /// The offset of the perfect consumption in an entry.
    /// </summary>
    private const int PerfectConsumptionOffset = 20;

    /// <summary>
    /// The offset of the income in an entry.
    /// </summary>
    private const int IncomeOffset = 32;

    /// <summary>
    /// The offset of the summed productivity in an entry.
    /// </summary>
    private const int SummedProductivityOffset = 40;

    /// <summary>
    /// The offset of the average productivity in an entry.
    /// </summary>
    private const int AverageProductivityOffset = 44;

    /// <summary>
    /// The length of the scalar fields of an entry, before its maps.
    /// </summary>
    private const int EntryScalarsLength = 48;

    /// <summary>
    /// The bits of the standard positive NaN.
    /// </summary>
    private const uint PositiveNaNBits = 0x7FC00000;

    /// <summary>
    /// The bits of the standard negative NaN (.NET's <see cref="float.NaN" />).
    /// </summary>
    private const uint NegativeNaNBits = 0xFFC00000;

    /// <summary>
    /// The bits of positive infinity.
    /// </summary>
    private const uint PositiveInfinityBits = 0x7F800000;

    /// <summary>
    /// The bits of negative infinity.
    /// </summary>
    private const uint NegativeInfinityBits = 0xFF800000;

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The start of the recordings.
    /// </summary>
    private static readonly DateTimeOffset _start = new DateTimeOffset(2026, 11, 1, 17, 9, 0, TimeSpan.Zero).AddTicks(1234567);

    /// <summary>
    /// The start a header gets when neither a frame nor the input's header gives one.
    /// </summary>
    private static readonly DateTimeOffset _defaultStarted = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// The shift of a first draw of <see cref="Up" />: 30 days + 0.75 × 335 days = 281.25 days.
    /// </summary>
    private static readonly TimeSpan _upOffset = TimeSpan.FromTicks(TimeSpan.TicksPerDay * 1125 / 4);

    /// <summary>
    /// A map without pairs.
    /// </summary>
    private static readonly KeyValuePair<int, int>[] _noPairs = [];

    /// <summary>
    /// Problem, ship and lost-ship counts of 0.
    /// </summary>
    private static readonly (int Major, int Minor, int Ships, int Lost) _noCounts = (0, 0, 0, 0);

    /// <summary>
    /// An empty map of amounts.
    /// </summary>
    private static readonly Dictionary<int, int> _noAmounts = [];

    /// <summary>
    /// A version 2 frame.
    /// </summary>
    private static readonly byte[] _version2 = [0, 2, 0, 0, 0];

    /// <summary>
    /// A version 3 frame.
    /// </summary>
    private static readonly byte[] _version3 = [0, 3, 0, 0, 0];

    /// <summary>
    /// A session-end frame.
    /// </summary>
    private static readonly byte[] _sessionEnd = [2];

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="PipeRecordingAnonymiserTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public PipeRecordingAnonymiserTests(TestContext testContext)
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
    /// Gets the contents of a recording's second pass that differ from its first pass, with a description.
    /// </summary>
    private static IEnumerable<object[]> ChangedSecondPasses
    {
        get
        {
            yield return ["another name", RecordingOf(_version2, SessionStart("Mallory"), StandardIsland(1, "Ostia", 100))];
            yield return ["another island name", RecordingOf(_version2, SessionStart("Alice"), StandardIsland(1, "Roma", 100))];
            yield return ["one frame more", RecordingOf(_version2, SessionStart("Alice"), StandardIsland(1, "Ostia", 100), _sessionEnd)];
            yield return ["one frame less", RecordingOf(_version2, SessionStart("Alice"))];
            yield return ["a frame that cannot be anonymised", RecordingOf(_version2, SessionStart("Alice"), [9, 1, 2])];
            yield return ["no recording", Encoding.UTF8.GetBytes("garbage\n")];
        }
    }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// The replay of an anonymised recording gives the items of the original's replay — versions, session events,
    /// ticks with their island keys, game times and close reasons — with every receive time earlier by the offset.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC4")]
    public async Task PipeRecordingAnonymiserReplayGivesSameItemsAsOriginal()
    {
        // Arrange
        var recording = RecordingOf(ReplayScenario());
        var original = await ReplayAsync(recording);

        // Act
        var (result, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        var replayed = await ReplayAsync(output);

        // Assert
        Assert.AreEqual(PipeAnonymiseResultKind.Anonymised, result.Kind, "The recording should be anonymised");
        Assert.AreEqual(8L, result.FrameCount, "Every frame should be counted");
        Assert.HasCount(2, original.Where(item => item.Tick is not null).ToList(), "The original should replay as two ticks");
        Assert.AreSequenceEqual(original.Select(item => DescribeShape(item, _upOffset)).ToList(),
                                replayed.Select(item => DescribeShape(item, TimeSpan.Zero)).ToList(),
                                "The anonymised replay should give the original's items, receive times earlier by the offset");
    }

    /// <summary>
    /// The output has the input's line count and, frame by frame, its type, the version and session-end frames, and of
    /// an island frame its key, game time, entries, product GUIDs, building counts, building map and workforce GUIDs.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task PipeRecordingAnonymiserKeepsLinesAndStructure()
    {
        // Arrange
        var frames = ReplayScenario();
        var recording = RecordingOf(frames);

        // Act
        var (_, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.HasCount(frames.Length + 1, OutputLines(output), "The output should have the input's line count");
        Assert.AreSequenceEqual(frames.Select(DescribeStructure).ToList(),
                                OutputFrames(output).Select(line => DescribeStructure(line.Frame)).ToList(),
                                "Every frame should keep its type and structure");
    }

    /// <summary>
    /// Every map pair is written in wire order, a repeated GUID included: workforce amounts change, building pairs are
    /// copied.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC3")]
    public async Task PipeRecordingAnonymiserRepeatedMapGuidKeepsEveryPair()
    {
        // Arrange
        var island = Island(1, "Ostia", 100, EntryBytes(StandardEntry(10), [new(7, 10), new(7, 20), new(8, 30)], [new(5, 1), new(5, 2)]));

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version2, island), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        var entry = WalkIsland(OutputFrames(output)[1].Frame).Entries[0];
        string[] expectedWorkforce = ["7=12", "7=23", "8=35"];
        string[] expectedBuildings = ["5=1", "5=2"];

        Assert.AreSequenceEqual(expectedWorkforce, entry.Workforce.Select(DescribePair).ToArray(), "Every workforce pair should stay in wire order with its amount changed by the factor of 1.1525");
        Assert.AreSequenceEqual(expectedBuildings, entry.Buildings.Select(DescribePair).ToArray(), "Every building pair should be copied in wire order");
    }

    /// <summary>
    /// Bytes after the last field of a frame are dropped, for each of the four frame types.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task PipeRecordingAnonymiserTrailingBytesAreDropped()
    {
        // Arrange
        byte[] version = [.. _version2, 0xAA, 0xBB];
        byte[] start = [.. SessionStart("Alice"), 0xAA];
        byte[] end = [.. _sessionEnd, 0xAA, 0xBB];
        byte[] island = [.. StandardIsland(1, "Ostia", 100), 0xAA, 0xBB];

        // Act
        var (result, output) = await AnonymiseAsync(RecordingOf(version, start, end, island), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        var frames = OutputFrames(output);

        Assert.AreEqual(PipeAnonymiseResultKind.Anonymised, result.Kind, "Frames with trailing bytes should be anonymised");
        Assert.AreSequenceEqual(_version2, frames[0].Frame, "The version frame should end after its version");
        Assert.AreSequenceEqual(SessionStart("Player 1"), frames[1].Frame, "The session start should be the type byte, the length byte and the invented name");
        Assert.AreSequenceEqual(_sessionEnd, frames[2].Frame, "The session end should be its type byte alone");
        Assert.AreEqual(frames[3].Frame.Length, WalkIsland(frames[3].Frame).End, "The island frame should end after its last field");
    }

    /// <summary>
    /// An empty frame holds nothing and is copied, before and after the version.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task PipeRecordingAnonymiserEmptyFrameIsCopied()
    {
        // Arrange
        var recording = RecordingOf([], _version2, [], _sessionEnd);

        // Act
        var (result, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(PipeAnonymiseResultKind.Anonymised, result.Kind, "A recording with empty frames should be anonymised");
        Assert.AreEqual(4L, result.FrameCount, "Every frame should be counted");
        Assert.AreSequenceEqual(new[] { string.Empty, "AAIAAAA=", string.Empty, "Ag==" }, OutputFrames(output).Select(line => Convert.ToBase64String(line.Frame)).ToArray(), "The empty frames should be copied in their lines");
    }

    /// <summary>
    /// A header-only recording gives a header-only output whose start is the input's start shifted, or the default start
    /// shifted when the input's is missing or unusable.
    /// </summary>
    /// <param name="startedJson">The JSON of the started field, or an empty text for none</param>
    /// <param name="expectedStarted">The start before the shift</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(",\"started\":\"2026-11-01T17:09:00.1234567Z\"", "2026-11-01T17:09:00.1234567Z")]
    [DataRow(",\"started\":\"x\"", "2000-01-01T00:00:00Z")]
    [DataRow("", "2000-01-01T00:00:00Z")]
    public async Task PipeRecordingAnonymiserHeaderOnlyGivesHeaderOnly(string startedJson, string expectedStarted)
    {
        // Arrange
        var recording = Encoding.UTF8.GetBytes($"{{\"format\":\"{PipeRecordingFormat.FormatName}\",\"version\":1{startedJson}}}\n");
        var expected = PipeRecordingFormat.FormatHeader(DateTimeOffset.Parse(expectedStarted, CultureInfo.InvariantCulture) - _upOffset);

        // Act
        var (result, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(PipeAnonymiseResultKind.Anonymised, result.Kind, "A header-only recording should be anonymised");
        Assert.AreEqual(0L, result.FrameCount, "No frame should be counted");
        Assert.AreEqual(expected, Encoding.UTF8.GetString(output), "The output should be the header alone with the shifted start");
    }

    /// <summary>
    /// Every output line is formatted anew: unknown fields, escapes, offsets, the byte order mark and carriage returns of
    /// the input do not reach the output, and the header's start is the first frame's shifted time.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task PipeRecordingAnonymiserOutputLinesAreFormattedAnew()
    {
        // Arrange
        var text = string.Concat("""{"format":"censio-pipe-recording","note":"a\"b\\c\/d","version":1,"started":"2026-11-01T19:09:00.1234567+02:00"}""",
                                 "\r\n",
                                 """{"x":{"y":["\/",1.5]},"time":"2026-11-01T19:09:01.1234567+02:00","frame":"AAIAAAA=","z":"\n"}""",
                                 "\r\n",
                                 """{"time":"2026-11-01T17:09:02.1234567Z","frame":"Ag==","w":null}""",
                                 "\r\n");
        byte[] recording = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text)];
        var firstTime = _start.AddSeconds(1) - _upOffset;
        var expected = string.Concat(PipeRecordingFormat.FormatHeader(firstTime),
                                     PipeRecordingFormat.FormatFrameLine(firstTime, _version2),
                                     PipeRecordingFormat.FormatFrameLine(_start.AddSeconds(2) - _upOffset, _sessionEnd));

        // Act
        var (result, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.Contains("a\\\"b\\\\c\\/d", text, "The input should hold its JSON escapes");
        Assert.AreEqual(PipeAnonymiseResultKind.Anonymised, result.Kind, "The recording should be anonymised");
        Assert.AreEqual(expected, Encoding.UTF8.GetString(output), "Every output line should be made by the format methods alone");
        Assert.AreEqual((byte)'{', output[0], "The output should start without a byte order mark");
    }

    /// <summary>
    /// One original name always gets the same invented name in a file, whichever island carries it.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task PipeRecordingAnonymiserSameNameGetsSameInventedName()
    {
        // Arrange
        var recording = RecordingOf(_version2,
                                    SessionStart("Alice"),
                                    StandardIsland(1, "Ostia", 100),
                                    StandardIsland(2, "Ostia", 100),
                                    StandardIsland(1, "Ostia", 200),
                                    _sessionEnd,
                                    SessionStart("Alice"));

        // Act
        var (_, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        string[] expected = ["-", "Player 1", "Island 1", "Island 1", "Island 1", "-", "Player 1"];

        Assert.AreSequenceEqual(expected, OutputFrames(output).Select(line => NameOf(line.Frame)).ToArray(), "One original name should get one invented name");
    }

    /// <summary>
    /// Two names get two invented names, numbered in the order of first appearance, so a rename and a change of figure
    /// stay visible.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task PipeRecordingAnonymiserTwoNamesGetTwoInventedNames()
    {
        // Arrange
        var recording = RecordingOf(_version2,
                                    SessionStart("Alice"),
                                    StandardIsland(1, "Ostia", 100),
                                    StandardIsland(1, "Ostia Nova", 200),
                                    _sessionEnd,
                                    SessionStart("Bob"),
                                    StandardIsland(1, "Ostia Nova", 300),
                                    StandardIsland(2, "Ostia", 300));

        // Act
        var (_, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        string[] expected = ["-", "Player 1", "Island 1", "Island 2", "-", "Player 2", "Island 2", "Island 1"];

        Assert.AreSequenceEqual(expected, OutputFrames(output).Select(line => NameOf(line.Frame)).ToArray(), "Two names should get two invented names in the order of first appearance");
    }

    /// <summary>
    /// A number whose invented name equals an original name of the file, ignoring case, is skipped.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task PipeRecordingAnonymiserOriginalEqualToInventedNameIsSkipped()
    {
        // Arrange
        var recording = RecordingOf(_version2,
                                    SessionStart("PLAYER 1"),
                                    StandardIsland(1, "Island 1", 100),
                                    StandardIsland(2, "island 2", 100),
                                    StandardIsland(3, "Ostia", 100));

        // Act
        var (_, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        string[] expected = ["-", "Player 2", "Island 3", "Island 4", "Island 5"];

        Assert.AreSequenceEqual(expected, OutputFrames(output).Select(line => NameOf(line.Frame)).ToArray(), "No invented name should equal an original name of the file, ignoring case");
    }

    /// <summary>
    /// An empty name stays empty and takes no number.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task PipeRecordingAnonymiserEmptyNameStaysEmpty()
    {
        // Arrange
        var recording = RecordingOf(_version2,
                                    SessionStart(string.Empty),
                                    StandardIsland(1, string.Empty, 100),
                                    StandardIsland(2, "Ostia", 100),
                                    SessionStart("Bob"));

        // Act
        var (_, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        string[] expected = ["-", string.Empty, string.Empty, "Island 1", "Player 1"];

        Assert.AreSequenceEqual(expected, OutputFrames(output).Select(line => NameOf(line.Frame)).ToArray(), "An empty name should stay empty");
    }

    /// <summary>
    /// The multiplied amounts of an entry share one factor in the bounds; each entry draws its own.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task PipeRecordingAnonymiserFloatAmountsShareOneEntryFactor()
    {
        // Arrange
        var first = StandardEntry(10);
        var second = StandardEntry(11);
        var island = Island(1, "Ostia", 100, EntryBytes(first, _noPairs, _noPairs), EntryBytes(second, _noPairs, _noPairs));

        // Draws: the offset; the first entry's factor (side, magnitude) and maintenance (side, magnitude); then the
        // second entry's, all downwards.
        var random = new ScriptedPipeAnonymiserRandom(Down, 0.5, Up, Up, Up, Up);

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version2, island), random);

        // Assert
        var entries = ParseIsland(OutputFrames(output)[1].Frame).Entries;
        var firstRatios = MultipliedRatios(first, entries[0]);
        var secondRatios = MultipliedRatios(second, entries[1]);

        Assert.AreEqual(UpFactor, firstRatios.Min(), UpFactor * FactorTolerance, "Every multiplied amount of the first entry should share the upwards factor");
        Assert.AreEqual(UpFactor, firstRatios.Max(), UpFactor * FactorTolerance, "Every multiplied amount of the first entry should share the upwards factor");
        Assert.AreEqual(DownFactor, secondRatios.Min(), DownFactor * FactorTolerance, "Every multiplied amount of the second entry should share the downwards factor");
        Assert.AreEqual(DownFactor, secondRatios.Max(), DownFactor * FactorTolerance, "Every multiplied amount of the second entry should share the downwards factor");
    }

    /// <summary>
    /// Delta, average productivity and profit are derived from the perturbed values; with a building count of 0 the
    /// average is 0; with a non-finite generation or summed productivity the delta or average is multiplied instead.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task PipeRecordingAnonymiserDerivedValuesFollowRelations()
    {
        // Arrange
        var noBuildings = new ProductionEntry
                          {
                              ProductGuid = 11,
                              Generation = 1000f,
                              Consumption = 800f,
                              Delta = 200f,
                              PerfectGeneration = 1200f,
                              PerfectConsumption = 900f,
                              BuildingCount = 0,
                              Maintenance = 100,
                              Income = 500f,
                              Profit = 400,
                              SummedProductivity = 300f,
                              AverageProductivity = 75f,
                              WorkforceAmounts = _noAmounts,
                              BuildingAmounts = _noAmounts
                          };
        var infinite = new ProductionEntry
                       {
                           ProductGuid = 12,
                           Generation = float.PositiveInfinity,
                           Consumption = 800f,
                           Delta = 7f,
                           PerfectGeneration = 1200f,
                           PerfectConsumption = 900f,
                           BuildingCount = 2,
                           Maintenance = 100,
                           Income = 500f,
                           Profit = 400,
                           SummedProductivity = float.PositiveInfinity,
                           AverageProductivity = 50f,
                           WorkforceAmounts = _noAmounts,
                           BuildingAmounts = _noAmounts
                       };
        var island = Island(1,
                            "Ostia",
                            100,
                            EntryBytes(StandardEntry(10), _noPairs, _noPairs),
                            EntryBytes(noBuildings, _noPairs, _noPairs),
                            EntryBytes(infinite, _noPairs, _noPairs));

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version2, island), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        var entries = ParseIsland(OutputFrames(output)[1].Frame).Entries;
        var standard = entries[0];

        Assert.IsLessThanOrEqualTo(DeltaTolerance(standard), DeltaDeviation(standard), "The delta should be the perturbed generation minus the perturbed consumption");
        Assert.IsLessThanOrEqualTo(AverageTolerance(standard), AverageDeviation(standard), "The average should be 100 times the perturbed summed productivity over the building count");
        Assert.AreEqual(115, standard.Maintenance, "The maintenance of 100 should change by the factor of 1.1525, rounded");
        Assert.AreEqual(461, standard.Profit, "The profit should be 400 plus the change of income minus maintenance (461.25 - 400), rounded");
        Assert.IsLessThanOrEqualTo(1.0, Math.Abs(standard.Profit - (standard.Income - standard.Maintenance)), "The profit should stay within 1 of income minus maintenance");
        Assert.AreEqual(0f, entries[1].AverageProductivity, "The average should be 0 with a building count of 0");
        Assert.AreEqual(float.PositiveInfinity, entries[2].Generation, "An infinite generation should stay infinite");
        Assert.AreEqual((float)(7 * UpFactor), entries[2].Delta, 1e-5f, "The delta should be multiplied when the generation is not finite");
        Assert.AreEqual((float)(50 * UpFactor), entries[2].AverageProductivity, 1e-4f, "The average should be multiplied when the perturbed summed productivity is not finite");
    }

    /// <summary>
    /// A finite, non-zero float that a rule would write equal to its original moves to the adjacent float: away from zero
    /// with a factor above 1, towards zero with a factor below 1, the other way when that step would give 0 or an
    /// infinity; the delta and the average stay related to the written values within 2^-22 plus 2^-148.
    /// </summary>
    /// <param name="description">The case</param>
    /// <param name="values">Generation, consumption, delta, summed and average productivity of the original entry</param>
    /// <param name="draw">The draw of every side and magnitude</param>
    /// <param name="field">The field that would keep its original value</param>
    /// <param name="awayFromZero">Whether the field should step away from zero</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow("delta rounding to its original, factor above 1", new[] { 1e6f, 999999.875f, 0.125f, 300f, 75f }, Up, "Delta", true)]
    [DataRow("delta rounding to its original, factor below 1", new[] { 1e6f, 999999.9375f, 0.0625f, 300f, 75f }, Down, "Delta", false)]
    [DataRow("average equal to its original", new[] { 1000f, 800f, 200f, 300f, 8643.75f }, Up, "AverageProductivity", true)]
    [DataRow("delta of float.MaxValue, factor above 1", new[] { 2.9525582e38f, -1.04e31f, float.MaxValue, 300f, 75f }, Up, "Delta", false)]
    [DataRow("subnormal generation, factor above 1", new[] { float.Epsilon, 0f, 0f, 300f, 75f }, Up, "Generation", true)]
    [DataRow("subnormal generation, factor below 1", new[] { float.Epsilon, 0f, 0f, 300f, 75f }, Down, "Generation", true)]
    [DataRow("subnormal delta, factor above 1", new[] { 2.8e-45f, 1.4e-45f, 1.4e-45f, 300f, 75f }, Up, "Delta", true)]
    public async Task PipeRecordingAnonymiserDerivedValueEqualToOriginalIsStepped(string description, float[] values, double draw, string field, bool awayFromZero)
    {
        // Arrange
        var original = SteppedEntry(values);
        var island = Island(1, "Ostia", 100, EntryBytes(original, _noPairs, _noPairs));
        var originalValue = FieldValue(original, field);

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version2, island), new ScriptedPipeAnonymiserRandom(draw));

        // Assert
        var entry = ParseIsland(OutputFrames(output)[1].Frame).Entries[0];

        Assert.AreEqual(BitConverter.SingleToUInt32Bits(Step(originalValue, awayFromZero)), BitConverter.SingleToUInt32Bits(FieldValue(entry, field)), $"The {field} should be the adjacent float of its original ({description})");
        Assert.IsLessThanOrEqualTo(DeltaTolerance(entry), DeltaDeviation(entry), $"The delta should stay related to the written generation and consumption ({description})");
        Assert.IsLessThanOrEqualTo(AverageTolerance(entry), AverageDeviation(entry), $"The average should stay related to the written summed productivity ({description})");
    }

    /// <summary>
    /// Maintenance and workforce amounts below 5 change by exactly 1 in magnitude and keep their sign; 1 always becomes 2.
    /// </summary>
    /// <param name="original">The original amount</param>
    /// <param name="draw">The draw of every side and magnitude</param>
    /// <param name="expected">The expected amount</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(1, Up, 2)]
    [DataRow(1, Down, 2)]
    [DataRow(2, Up, 3)]
    [DataRow(2, Down, 1)]
    [DataRow(4, Up, 5)]
    [DataRow(4, Down, 3)]
    [DataRow(-3, Up, -4)]
    [DataRow(-3, Down, -2)]
    public async Task PipeRecordingAnonymiserSmallIntegersChangeByOne(int original, double draw, int expected)
    {
        // Arrange
        var island = Island(1, "Ostia", 100, EntryBytes(Entry(10, 1000f, original, 500f, 400), [new(1, original)], _noPairs));

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version2, island), new ScriptedPipeAnonymiserRandom(draw));

        // Assert
        var frame = OutputFrames(output)[1].Frame;

        Assert.AreEqual(expected, ParseIsland(frame).Entries[0].Maintenance, "The maintenance should change by 1 in magnitude");
        Assert.AreEqual(expected, WalkIsland(frame).Entries[0].Workforce[0].Value, "The workforce amount should change by 1 in magnitude");
    }

    /// <summary>
    /// Maintenance and workforce amounts from 5 on change by 1 % to 20 %, rounded, at least 1 and with their sign kept;
    /// downwards where upwards would leave the 32-bit range.
    /// </summary>
    /// <param name="original">The original amount</param>
    /// <param name="draw">The draw of every side and magnitude</param>
    /// <param name="expectedMin">The smallest expected amount</param>
    /// <param name="expectedMax">The largest expected amount</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(5, Up, 6, 6)]
    [DataRow(5, Down, 4, 4)]
    [DataRow(1000, 0.5, 1104, 1106)]
    [DataRow(1000, Down, 942, 943)]
    [DataRow(int.MaxValue, Up, 1819992390, 1819992391)]
    [DataRow(int.MinValue, Up, -1819992392, -1819992391)]
    public async Task PipeRecordingAnonymiserLargeIntegersChangeWithinBounds(int original, double draw, int expectedMin, int expectedMax)
    {
        // Arrange
        var island = Island(1, "Ostia", 100, EntryBytes(Entry(10, 1000f, original, 500f, 400), [new(1, original)], _noPairs));

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version2, island), new ScriptedPipeAnonymiserRandom(draw));

        // Assert
        var frame = OutputFrames(output)[1].Frame;

        Assert.IsInRange(expectedMin, expectedMax, ParseIsland(frame).Entries[0].Maintenance, "The maintenance should change within the bounds of the draw");
        Assert.IsInRange(expectedMin, expectedMax, WalkIsland(frame).Entries[0].Workforce[0].Value, "The workforce amount should change within the bounds of the draw");
    }

    /// <summary>
    /// Zero stays zero and infinities stay; a NaN of any payload becomes the standard NaN with its sign, in a multiplied
    /// field, the delta and the average productivity.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task PipeRecordingAnonymiserZeroNaNAndInfinityAreKept()
    {
        // Arrange
        var positivePayloads = new PipeFrameBuilder().Int32Value(10)
                                                     .Raw(Bits(0x7FC00001))
                                                     .Float32Value(50f)
                                                     .Raw(Bits(0xFFE00123))
                                                     .Float32Value(float.PositiveInfinity)
                                                     .Float32Value(float.NegativeInfinity)
                                                     .Int32Value(2)
                                                     .Int32Value(0)
                                                     .Float32Value(0f)
                                                     .Int32Value(0)
                                                     .Float32Value(0f)
                                                     .Raw(Bits(0x7FFFFFFF))
                                                     .Map([new(1, 0)])
                                                     .Map(_noPairs)
                                                     .Build();
        var negativePayloads = new PipeFrameBuilder().Int32Value(11)
                                                     .Raw(Bits(0xFFC12345))
                                                     .Float32Value(0f)
                                                     .Raw(Bits(0x7FC00777))
                                                     .Float32Value(0f)
                                                     .Float32Value(0f)
                                                     .Int32Value(1)
                                                     .Int32Value(7)
                                                     .Float32Value(float.PositiveInfinity)
                                                     .Int32Value(3)
                                                     .Float32Value(5f)
                                                     .Raw(Bits(0xFFC0ABCD))
                                                     .Map(_noPairs)
                                                     .Map(_noPairs)
                                                     .Build();
        var island = Island(1, "Ostia", 100, positivePayloads, negativePayloads);

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version2, island), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        var frame = OutputFrames(output)[1].Frame;
        var wire = WalkIsland(frame);
        var first = wire.Entries[0];
        var second = wire.Entries[1];
        var parsed = ParseIsland(frame).Entries[0];

        Assert.AreEqual(0x7FC00001u, FloatBits(island, WalkIsland(island).Entries[0].Offset + GenerationOffset), "The input should hold the NaN payload");
        Assert.AreEqual(PositiveNaNBits, FloatBits(frame, first.Offset + GenerationOffset), "A positive NaN generation should become the standard positive NaN");
        Assert.AreEqual(NegativeNaNBits, FloatBits(frame, first.Offset + DeltaOffset), "A negative NaN delta should become the standard negative NaN");
        Assert.AreEqual(PositiveNaNBits, FloatBits(frame, first.Offset + AverageProductivityOffset), "A positive NaN average should become the standard positive NaN");
        Assert.AreEqual(PositiveInfinityBits, FloatBits(frame, first.Offset + PerfectGenerationOffset), "Positive infinity should stay");
        Assert.AreEqual(NegativeInfinityBits, FloatBits(frame, first.Offset + PerfectConsumptionOffset), "Negative infinity should stay");
        Assert.AreEqual(0u, FloatBits(frame, first.Offset + IncomeOffset), "A zero income should stay zero");
        Assert.AreEqual(0u, FloatBits(frame, first.Offset + SummedProductivityOffset), "A zero summed productivity should stay zero");
        Assert.AreEqual(0, parsed.Maintenance, "A zero maintenance should stay zero");
        Assert.AreEqual(0, parsed.Profit, "A zero profit with zero income and maintenance should stay zero");
        Assert.AreEqual(0, first.Workforce[0].Value, "A zero workforce amount should stay zero");
        Assert.AreEqual(NegativeNaNBits, FloatBits(frame, second.Offset + GenerationOffset), "A negative NaN generation should become the standard negative NaN");
        Assert.AreEqual(0u, FloatBits(frame, second.Offset + ConsumptionOffset), "A zero consumption should stay zero");
        Assert.AreEqual(PositiveNaNBits, FloatBits(frame, second.Offset + DeltaOffset), "A positive NaN delta should become the standard positive NaN");
        Assert.AreEqual(NegativeNaNBits, FloatBits(frame, second.Offset + AverageProductivityOffset), "A negative NaN average should become the standard negative NaN");
        Assert.AreEqual(PositiveInfinityBits, FloatBits(frame, second.Offset + IncomeOffset), "An infinite income should stay infinite");
    }

    /// <summary>
    /// The profit becomes an integer within 1 of the new income minus maintenance (D'), on the original's side of it; a
    /// non-zero profit never keeps its value, a zero one only while 0 is within 1 of D'; at the edge of the 32-bit range
    /// it moves 1 inwards; with a non-finite income the integer rule applies.
    /// </summary>
    /// <param name="income">The income; the maintenance is 0, so the original's income minus maintenance is the income</param>
    /// <param name="profit">The profit</param>
    /// <param name="draw">The draw of every side and magnitude</param>
    /// <param name="expected">The expected profit</param>
    /// <param name="maxDistance">The largest distance allowed between the profit and D'</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(-4.1f, -5, Up, -4, 1.0)]
    [DataRow(4.1f, 5, Up, 4, 1.0)]
    [DataRow(2.9f, 2, Up, 3, 1.0)]
    [DataRow(-2.9f, -2, Up, -3, 1.0)]
    [DataRow(1430.388f, 1429, Up, 1648, 1.0)]
    [DataRow(1708.0629f, 1707, Up, 1968, 1.0)]
    [DataRow(400f, 461, Up, 462, 1.0)]
    [DataRow(400f, 339, Down, 338, 1.0)]
    [DataRow(0.52f, 0, Up, 0, 1.0)]
    [DataRow(0.95f, 0, Up, 1, 1.0)]
    [DataRow(3e9f, int.MaxValue, Up, int.MaxValue - 1, double.PositiveInfinity)]
    [DataRow(-3e9f, int.MinValue, Up, int.MinValue + 1, double.PositiveInfinity)]
    [DataRow(float.PositiveInfinity, 400, Up, 461, double.PositiveInfinity)]
    public async Task PipeRecordingAnonymiserProfitStaysWithinOneOfNewIncomeMinusMaintenance(float income, int profit, double draw, int expected, double maxDistance)
    {
        // Arrange
        var island = Island(1, "Ostia", 100, EntryBytes(Entry(10, 1000f, 0, income, profit), _noPairs, _noPairs));

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version2, island), new ScriptedPipeAnonymiserRandom(draw));

        // Assert
        var entry = ParseIsland(OutputFrames(output)[1].Frame).Entries[0];
        var newDifference = (double)entry.Income - entry.Maintenance;

        Assert.AreEqual(0, entry.Maintenance, "A maintenance of 0 should stay 0");
        Assert.AreEqual(expected, entry.Profit, $"The profit should be the candidate the rule picks for D' = {newDifference}");
        Assert.IsLessThanOrEqualTo(maxDistance, Math.Abs(entry.Profit - newDifference), "The profit should stay within 1 of the new income minus maintenance");
    }

    /// <summary>
    /// A profit at the edge of the 32-bit range whose new income minus maintenance (D') is that edge exactly never keeps
    /// its value: it moves 1 inwards and stays within 1 of D'.
    /// </summary>
    /// <param name="income">The income</param>
    /// <param name="maintenance">The maintenance</param>
    /// <param name="profit">The profit</param>
    /// <param name="expected">The expected profit</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(1863326208f, -221, int.MaxValue, int.MaxValue - 1)]
    [DataRow(-1863326208f, 222, int.MinValue, int.MinValue + 1)]
    public async Task PipeRecordingAnonymiserProfitAtInt32EdgeNeverKeepsItsValue(float income, int maintenance, int profit, int expected)
    {
        // Arrange
        var island = Island(1, "Ostia", 100, EntryBytes(Entry(10, 1000f, maintenance, income, profit), _noPairs, _noPairs));

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version2, island), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        var entry = ParseIsland(OutputFrames(output)[1].Frame).Entries[0];
        var newDifference = (double)entry.Income - entry.Maintenance;

        Assert.AreEqual((double)profit, newDifference, $"The case needs D' at the edge of the 32-bit range (D' = {newDifference})");
        Assert.AreNotEqual(profit, entry.Profit, "A non-zero profit should never keep its value");
        Assert.AreEqual(expected, entry.Profit, "The profit should move 1 inwards from the edge");
        Assert.IsLessThanOrEqualTo(1.0, Math.Abs(entry.Profit - newDifference), "The profit should stay within 1 of the new income minus maintenance");
    }

    /// <summary>
    /// The amounts of a workforce GUID that repeats are drawn so that their sum stays in the 32-bit range, and every pair
    /// stays in wire order.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task PipeRecordingAnonymiserRepeatedWorkforceGuidSumStaysInRange()
    {
        // Arrange
        var island = Island(1, "Ostia", 100, EntryBytes(StandardEntry(10), [new(7, 2000000000), new(7, 100000000)], _noPairs));

        // Act
        var (result, output) = await AnonymiseAsync(RecordingOf(_version2, island), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        var frame = OutputFrames(output)[1].Frame;
        var pairs = WalkIsland(frame).Entries[0].Workforce;
        int[] expectedGuids = [7, 7];

        Assert.AreEqual(PipeAnonymiseResultKind.Anonymised, result.Kind, "The recording should be anonymised");
        Assert.AreEqual(PipeReadResultKind.Message, PipeMessageParser.Parse(frame).Kind, "The anonymised frame should parse, its merged sum within the 32-bit range");
        Assert.AreSequenceEqual(expectedGuids, pairs.Select(pair => pair.Key).ToArray(), "Both pairs should stay in wire order");
        Assert.IsLessThanOrEqualTo((long)int.MaxValue, pairs.Sum(pair => (long)pair.Value), "The sum of the GUID's amounts should stay in the 32-bit range");
        Assert.AreNotEqual(2000000000, pairs[0].Value, "The first amount should change");
        Assert.AreNotEqual(100000000, pairs[1].Value, "The second amount should change");
        Assert.IsGreaterThan(0, pairs.Min(pair => pair.Value), "Both amounts should keep their sign");
    }

    /// <summary>
    /// When a multiplied value would become infinite, the entry's factor is drawn from the lower range.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task PipeRecordingAnonymiserOverflowingFactorUsesLowerRange()
    {
        // Arrange
        var entry = Entry(10, 3e38f, 100, 500f, 400);
        var island = Island(1, "Ostia", 100, EntryBytes(entry, _noPairs, _noPairs));

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version2, island), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        var anonymised = ParseIsland(OutputFrames(output)[1].Frame).Entries[0];
        var ratios = MultipliedRatios(entry, anonymised);

        Assert.IsTrue(float.IsFinite(anonymised.Generation), "The generation should stay finite");
        Assert.AreEqual(LowerUpFactor, ratios.Min(), LowerUpFactor * FactorTolerance, "Every multiplied amount should share the factor of the lower range");
        Assert.AreEqual(LowerUpFactor, ratios.Max(), LowerUpFactor * FactorTolerance, "Every multiplied amount should share the factor of the lower range");
    }

    /// <summary>
    /// Every receive time and the header's start move earlier by one offset, so every pause is kept to the 100 ns.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task PipeRecordingAnonymiserReceiveTimesShiftByOneOffset()
    {
        // Arrange
        DateTimeOffset[] times = [_start, _start.AddSeconds(1.5), _start.AddSeconds(40).AddTicks(1), _start.AddSeconds(-10)];
        var recording = Recording([(_start, _version2), .. times.Select(time => (time, _sessionEnd))]);
        var expected = string.Concat(PipeRecordingFormat.FormatHeader(_start - _upOffset),
                                     PipeRecordingFormat.FormatFrameLine(_start - _upOffset, _version2),
                                     string.Concat(times.Select(time => PipeRecordingFormat.FormatFrameLine(time - _upOffset, _sessionEnd))));

        // Act
        var (_, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(expected, Encoding.UTF8.GetString(output), "Every time should move earlier by 281.25 days");
    }

    /// <summary>
    /// The offset lies between 30 and 365 days and is never a whole number of days.
    /// </summary>
    /// <param name="draw">The draw of the offset</param>
    /// <param name="expectedMinTicks">The smallest expected offset in ticks</param>
    /// <param name="expectedMaxTicks">The largest expected offset in ticks</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(0.0, (30 * TimeSpan.TicksPerDay) + 1, (30 * TimeSpan.TicksPerDay) + 1)]
    [DataRow(0.5, 395 * TimeSpan.TicksPerDay / 2, 395 * TimeSpan.TicksPerDay / 2)]
    [DataRow(0.9999999999999999, 364 * TimeSpan.TicksPerDay, (365 * TimeSpan.TicksPerDay) - 1)]
    public async Task PipeRecordingAnonymiserOffsetBoundsAreNotWholeDays(double draw, long expectedMinTicks, long expectedMaxTicks)
    {
        // Arrange
        var recording = Recording((_start, _version2), (_start.AddSeconds(1), _sessionEnd));

        // Act
        var (_, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(draw));

        // Assert
        var offset = _start - OutputFrames(output)[0].Time;

        Assert.IsInRange(expectedMinTicks, expectedMaxTicks, offset.Ticks, "The offset should follow the draw within 30 to 365 days");
        Assert.AreNotEqual(0L, offset.Ticks % TimeSpan.TicksPerDay, "The offset should not be a whole number of days");
    }

    /// <summary>
    /// A session end before the first version cannot be anonymised: only a version frame is decoded until a version 2.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task PipeRecordingAnonymiserSessionEndBeforeVersionIsNotAnonymisable()
    {
        // Arrange
        var recording = RecordingOf(_sessionEnd, _version2);

        // Act
        var (result, _) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(PipeAnonymiseResultKind.FrameNotAnonymisable, result.Kind, "A session end before the version should be refused");
        Assert.AreEqual(2L, result.LineNumber, "The refusal should name the line of the session end");
    }

    /// <summary>
    /// A recording of version 3 is anonymised as one of version 2: the version is kept, the names are replaced.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task PipeRecordingAnonymiserVersionThreeRecordingIsAnonymised()
    {
        // Arrange
        var recording = RecordingOf(_version3, SessionStart("Alice"), StandardIsland(1, "Ostia", 100), _sessionEnd);

        // Act
        var (result, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        var frames = OutputFrames(output);
        string[] expectedNames = ["-", "Player 1", "Island 1", "-"];

        Assert.AreEqual(PipeAnonymiseResultKind.Anonymised, result.Kind, "A version 3 recording should be anonymised");
        Assert.AreEqual(4L, result.FrameCount, "Every frame should be counted");
        Assert.AreSequenceEqual(_version3, frames[0].Frame, "The version 3 frame should be written unchanged");
        Assert.AreSequenceEqual(expectedNames, frames.Select(line => NameOf(line.Frame)).ToArray(), "The names after version 3 should be replaced");
        Assert.AreSequenceEqual(_sessionEnd, frames[3].Frame, "The session end should be written");
    }

    /// <summary>
    /// Route names become <c>Route n</c> and folder names <c>Folder n</c>, numbered per kind from 1 in the order of first
    /// appearance over the file; one original name keeps one invented name, also in a later frame.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task PipeRecordingAnonymiserRouteAndFolderNamesAreInvented()
    {
        // Arrange
        var first = TradeRoutesFrame(TradeRouteOf(1, "Via Appia", "North", _noCounts),
                                     TradeRouteOf(2, "Via Appia", string.Empty, _noCounts),
                                     TradeRouteOf(3, "Ostia Run", "North", _noCounts));
        var second = TradeRoutesFrame(TradeRouteOf(3, "Ostia Run", "South", _noCounts), TradeRouteOf(1, "Via Appia", "North", _noCounts));
        var recording = RecordingOf(_version3, SessionStart("Alice"), StandardIsland(1, "Ostia", 100), first, second, _sessionEnd);

        // Act
        var (result, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        string[] expected = ["-", "Player 1", "Island 1", "Route 1|Folder 1; Route 1|; Route 2|Folder 1", "Route 2|Folder 2; Route 1|Folder 1", "-"];

        Assert.AreEqual(PipeAnonymiseResultKind.Anonymised, result.Kind, "The recording should be anonymised");
        Assert.AreSequenceEqual(expected, OutputFrames(output).Select(line => NamesOf(line.Frame)).ToArray(), "Route and folder names should be invented per kind in the order of first appearance");
    }

    /// <summary>
    /// An invented name never equals an original name of the file of any kind, ignoring case: a route or folder number
    /// whose name is a figure, island or route name is skipped, and an island number whose name is a route name too.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task PipeRecordingAnonymiserInventedRouteNameSkipsOriginalOfAnotherKind()
    {
        // Arrange
        var routes = TradeRoutesFrame(TradeRouteOf(1, "Alpha", "Gamma", _noCounts),
                                      TradeRouteOf(2, "Beta", "Gamma", _noCounts),
                                      TradeRouteOf(3, "Route 3", "Gamma", _noCounts),
                                      TradeRouteOf(4, "island 1", "Gamma", _noCounts));
        var recording = RecordingOf(_version3, SessionStart("ROUTE 1"), StandardIsland(1, "folder 1", 100), routes);

        // Act
        var (_, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        string[] expected = ["-", "Player 1", "Island 2", "Route 2|Folder 2; Route 4|Folder 2; Route 5|Folder 2; Route 6|Folder 2"];

        Assert.AreSequenceEqual(expected, OutputFrames(output).Select(line => NamesOf(line.Frame)).ToArray(), "No invented name should equal an original name of any kind, ignoring case");
    }

    /// <summary>
    /// An empty route or folder name stays empty and takes no number.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task PipeRecordingAnonymiserEmptyRouteAndFolderNamesStayEmpty()
    {
        // Arrange
        var routes = TradeRoutesFrame(TradeRouteOf(1, string.Empty, string.Empty, _noCounts), TradeRouteOf(2, "Alpha", "Gamma", _noCounts));

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version3, routes), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual("|; Route 1|Folder 1", NamesOf(OutputFrames(output)[1].Frame), "An empty name should stay empty and take no number");
    }

    /// <summary>
    /// A trade-route frame is written from its decoded fields: route, station and good IDs and GUIDs, island keys, owners,
    /// named flags, loading, list lengths and order are kept, repeats included, and the written frame parses back to them.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task PipeRecordingAnonymiserTradeRoutesKeepStructure()
    {
        // Arrange
        var original = new TradeRoutesMessage
                       {
                           Routes = [
                                        TradeRouteOf(7,
                                                     "Via Appia",
                                                     "North",
                                                     (1, 2, 3, 1),
                                                     StationOf(11, 200, -1, (true, false, true), GoodOf(1010, 5, true), GoodOf(1010, 7, false)),
                                                     StationOf(11, 130, 0, (false, true, false), GoodOf(1020, 50, true))),
                                        TradeRouteOf(-8, "Ostia Run", "North", _noCounts),
                                        TradeRouteOf(7, "Via Appia", "South", (0, 0, 2, 0), StationOf(12, 255, 123456, (false, false, false)))
                                    ]
                       };
        var frame = new PipeFrameBuilder().Byte(4).TradeRoutes(original.Routes).Raw(0xAA, 0xBB).Build();

        // Act
        var (result, output) = await AnonymiseAsync(RecordingOf(_version3, frame, _sessionEnd), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(PipeAnonymiseResultKind.Anonymised, result.Kind, "The recording should be anonymised");
        Assert.AreEqual(DescribeTradeStructure(original), DescribeTradeStructure(ParseTradeRoutes(OutputFrames(output)[1].Frame)), "The structure of the routes should be kept");
    }

    /// <summary>
    /// The problem, ship and lost-ship counts and the goods amounts change by the integer rule, drawn strictly in frame
    /// order: per route its four counts, then its goods station by station. Every value takes a side and a magnitude
    /// draw, a zero included; a negative goods amount takes none. No non-zero original amount is written.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task PipeRecordingAnonymiserTradeRouteAmountsChange()
    {
        // Arrange
        var routes = TradeRoutesFrame(TradeRouteOf(7,
                                                   "Via Appia",
                                                   "North",
                                                   (2, 0, 100, 3),
                                                   StationOf(11, 200, 1, (false, false, false), GoodOf(1010, 3, true), GoodOf(1011, -7, true), GoodOf(1012, 50, false)),
                                                   StationOf(12, 201, 1, (false, false, false), GoodOf(1020, 4, true))),
                                      TradeRouteOf(8, "Ostia Run", "North", (1, 9, 2, 0)));
        var random = new ScriptedPipeAnonymiserRandom(Up,
                                                      Up,
                                                      Down,
                                                      0.5,
                                                      Up,
                                                      0.5,
                                                      Up,
                                                      Up,
                                                      Down,
                                                      0.5,
                                                      Up,
                                                      0.5,
                                                      Down,
                                                      Down,
                                                      Down,
                                                      0.5,
                                                      Down,
                                                      0.5,
                                                      Up,
                                                      Up,
                                                      Up,
                                                      0.5,
                                                      Down,
                                                      0.5);

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version3, routes), random);

        // Assert
        Assert.AreEqual("1/0/115/2 [4,-7,47|3]; 2/10/3/0 []", DescribeTradeAmounts(ParseTradeRoutes(OutputFrames(output)[1].Frame)), "Each amount should take its own draws in frame order");
        Assert.AreEqual(23, random.DrawCount, "The offset and two draws for each of the 11 amounts that are not negative should be drawn");
    }

    /// <summary>
    /// Where the original lost-ship count is at most the ship count, the written one is too: when the perturbed lost ships
    /// exceed the perturbed ships, they become the perturbed ships, or one less where that would be the original non-zero
    /// lost-ship count; never the original and never below 0. A lost-ship count above the ship count is perturbed freely.
    /// </summary>
    /// <param name="ships">The original ship count</param>
    /// <param name="lostShips">The original lost-ship count</param>
    /// <param name="shipsSide">The side draw of the ship count</param>
    /// <param name="lostSide">The side draw of the lost-ship count</param>
    /// <param name="expected">The written ship and lost-ship counts</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(2, 2, Down, Up, "1/1")]
    [DataRow(3, 2, Down, Up, "2/1")]
    [DataRow(2, 1, Down, Up, "1/0")]
    [DataRow(1, 1, Down, Up, "2/2")]
    [DataRow(4, 3, Up, Up, "5/4")]
    [DataRow(2, 0, Down, Up, "1/0")]
    [DataRow(0, 0, Up, Up, "0/0")]
    [DataRow(2, 4, Up, Up, "3/5")]
    public async Task PipeRecordingAnonymiserLostShipsStayAtMostShips(int ships, int lostShips, double shipsSide, double lostSide, string expected)
    {
        // Arrange
        var routes = TradeRoutesFrame(TradeRouteOf(7, "Via Appia", "North", (0, 0, ships, lostShips)));
        var random = new ScriptedPipeAnonymiserRandom(Up, Up, Up, Up, Up, Up, shipsSide, 0.5, lostSide, 0.5);

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version3, routes), random);

        // Assert
        Assert.AreEqual($"0/0/{expected} []", DescribeTradeAmounts(ParseTradeRoutes(OutputFrames(output)[1].Frame)), $"The ships {ships} and lost ships {lostShips} should be written by the lost-ship rule");
    }

    /// <summary>
    /// A negative goods amount (possibly a special value) is written unchanged and takes no draw.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task PipeRecordingAnonymiserNegativeGoodsAmountIsKept()
    {
        // Arrange
        var routes = TradeRoutesFrame(TradeRouteOf(7,
                                                   "Via Appia",
                                                   "North",
                                                   _noCounts,
                                                   StationOf(11, 200, 1, (false, false, false), GoodOf(1010, -1, true), GoodOf(1011, int.MinValue, true), GoodOf(1012, 5, false))));
        var random = new ScriptedPipeAnonymiserRandom(Up);

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version3, routes), random);

        // Assert
        Assert.AreEqual("0/0/0/0 [-1,-2147483648,6]", DescribeTradeAmounts(ParseTradeRoutes(OutputFrames(output)[1].Frame)), "The negative goods amounts should be kept");
        Assert.AreEqual(11, random.DrawCount, "The offset and two draws for each of the four counts and the positive amount should be drawn");
    }

    /// <summary>
    /// The flags of a station and a good are written from their named bits only; the unnamed bits are written as 0.
    /// </summary>
    /// <param name="stationFlags">The raw flags byte of the station</param>
    /// <param name="goodFlags">The raw flags byte of the good</param>
    /// <param name="expectedStationFlags">The written flags byte of the station</param>
    /// <param name="expectedGoodFlags">The written flags byte of the good</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow((byte)0xFD, (byte)0xFF, (byte)0x05, (byte)0x01)]
    [DataRow((byte)0xF8, (byte)0xFE, (byte)0x00, (byte)0x00)]
    [DataRow((byte)0xFA, (byte)0x80, (byte)0x02, (byte)0x00)]
    public async Task PipeRecordingAnonymiserUnnamedFlagBitsAreWrittenAsZero(byte stationFlags, byte goodFlags, byte expectedStationFlags, byte expectedGoodFlags)
    {
        // Arrange
        var route = TradeRouteOf(7, string.Empty, string.Empty, _noCounts);
        var good = GoodOf(1010, 0, false);
        var station = StationOf(11, 200, 1, (false, false, false), good);
        var frame = new PipeFrameBuilder().Byte(4)
                                          .Int32Value(1)
                                          .RouteFields(route)
                                          .Int32Value(1)
                                          .StationFields(station, stationFlags)
                                          .Int32Value(1)
                                          .Good(good, goodFlags)
                                          .Build();

        // Act
        var (_, output) = await AnonymiseAsync(RecordingOf(_version3, frame), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        var written = OutputFrames(output)[1].Frame;

        Assert.HasCount(60, written, "The frame without names should keep its length");
        Assert.AreEqual(expectedStationFlags, written[46], $"The station flags 0x{stationFlags:X2} should be written from their named bits");
        Assert.AreEqual(expectedGoodFlags, written[59], $"The good flags 0x{goodFlags:X2} should be written from their named bit");
    }

    /// <summary>
    /// An item-offer frame is written from its decoded fields: trader IDs, item GUIDs, repeats, list lengths and order
    /// kept, trailing bytes dropped.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task PipeRecordingAnonymiserItemOffersKeepStructure()
    {
        // Arrange
        ItemOffer[] offers = [OfferOf(7, 100, 100, -5), OfferOf(8), OfferOf(7, int.MaxValue)];
        var frame = new PipeFrameBuilder().Byte(5).ItemOffers(offers).Build();

        // Act
        var (result, output) = await AnonymiseAsync(RecordingOf(_version3, [.. frame, 0xAA, 0xBB], _sessionEnd), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(PipeAnonymiseResultKind.Anonymised, result.Kind, "The recording should be anonymised");
        Assert.AreSequenceEqual(frame, OutputFrames(output)[1].Frame, "The offers should be written as decoded, without the trailing bytes");
    }

    /// <summary>
    /// An island frame whose rewritten form, with its invented name, would exceed 1 MiB is refused with its line; one 8
    /// bytes shorter, whose rewritten form fits, is anonymised. The one-byte name <c>a</c> grows by 7 bytes when it
    /// becomes <c>Island 1</c>: 1,048,574 bytes become 1,048,581, and 1,048,566 become 1,048,573.
    /// </summary>
    /// <param name="lastBuildings">The number of building pairs of the last entry</param>
    /// <param name="expected">The expected result</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC10")]
    [DataRow(573, PipeAnonymiseResultKind.FrameNotAnonymisable)]
    [DataRow(572, PipeAnonymiseResultKind.Anonymised)]
    public async Task PipeRecordingAnonymiserIslandOverOneMebibyteAfterRewritingIsRefused(int lastBuildings, PipeAnonymiseResultKind expected)
    {
        // Arrange
        var frame = LargeIsland(lastBuildings);

        Assert.IsLessThanOrEqualTo(PipeProtocol.MaxFrameLength, frame.Length, "The original frame should fit into a frame");

        // Act
        var (result, output) = await AnonymiseAsync(RecordingOf(_version3, frame, _sessionEnd), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(expected, result.Kind, $"An island frame of {frame.Length} bytes, {frame.Length + 7} after rewriting, should give {expected}");
        Assert.AreEqual(expected == PipeAnonymiseResultKind.Anonymised ? null : 3L, result.LineNumber, "A refusal should name the line of the frame");
        Assert.HasCount(expected == PipeAnonymiseResultKind.Anonymised ? 4 : 2, OutputLines(output), "The frame over 1 MiB should not be written: only the header and the version line come before it");
    }

    /// <summary>
    /// A trade-route frame whose rewritten form, with its invented names, would exceed 1 MiB is refused with its line; one
    /// whose rewritten form fits is anonymised. 1,024 routes named <c>a</c> in folder <c>b</c> grow by 13 bytes each.
    /// </summary>
    /// <param name="goods">The number of goods of each route's one station</param>
    /// <param name="expected">The expected result</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC10")]
    [DataRow(106, PipeAnonymiseResultKind.Anonymised)]
    [DataRow(107, PipeAnonymiseResultKind.FrameNotAnonymisable)]
    public async Task PipeRecordingAnonymiserTradeRoutesOverOneMebibyteAfterRewritingAreRefused(int goods, PipeAnonymiseResultKind expected)
    {
        // Arrange
        var frame = LargeTradeRoutesFrame(goods);

        Assert.IsLessThanOrEqualTo(PipeProtocol.MaxFrameLength, frame.Length, "The original frame should fit into a frame");

        // Act
        var (result, _) = await AnonymiseAsync(RecordingOf(_version3, frame, _sessionEnd), new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(expected, result.Kind, $"A frame of {frame.Length} bytes, {frame.Length + (1024 * 13)} after rewriting, should give {expected}");
        Assert.AreEqual(expected == PipeAnonymiseResultKind.Anonymised ? null : 3L, result.LineNumber, "A refusal should name the line of the frame");
    }

    /// <summary>
    /// A malformed trade-route or item-offer frame is refused with its line: a count missing, negative or beyond the
    /// frame at the route, station, goods, offer and item level, and a short route field.
    /// </summary>
    /// <param name="type">The type byte of the reference frame</param>
    /// <param name="offset">The offset of the count written anew</param>
    /// <param name="value">The count written at the offset</param>
    /// <param name="length">The length the frame is cut to</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC10")]
    [DataRow((byte)4, 1, 1, 1)]
    [DataRow((byte)4, 1, 1, 4)]
    [DataRow((byte)4, 1, -1, 71)]
    [DataRow((byte)4, 1, int.MinValue, 71)]
    [DataRow((byte)4, 1, 2, 71)]
    [DataRow((byte)4, 1, 1, 36)]
    [DataRow((byte)4, 38, 1, 40)]
    [DataRow((byte)4, 38, -1, 71)]
    [DataRow((byte)4, 38, 2, 71)]
    [DataRow((byte)4, 58, 1, 60)]
    [DataRow((byte)4, 58, -1, 71)]
    [DataRow((byte)4, 58, 2, 71)]
    [DataRow((byte)5, 1, 1, 4)]
    [DataRow((byte)5, 1, -1, 17)]
    [DataRow((byte)5, 1, 2, 17)]
    [DataRow((byte)5, 9, 1, 11)]
    [DataRow((byte)5, 9, -1, 17)]
    [DataRow((byte)5, 9, 2, 17)]
    public async Task PipeRecordingAnonymiserMalformedTradeRoutesOrItemOffersAreRefused(byte type, int offset, int value, int length)
    {
        // Arrange
        var reference = ReferenceTradeFrame(type);

        Assert.HasCount(type == 4 ? 71 : 17, reference, "The reference frame should have the layout the offsets assume");
        Assert.AreEqual(PipeReadResultKind.Message, PipeMessageParser.Parse(reference).Kind, "The reference frame should be well formed");

        var frame = WithInt(reference, offset, value)[..length];
        var recording = RecordingOf(_version3, frame, _sessionEnd);

        // Act
        var (result, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(PipeAnonymiseResultKind.FrameNotAnonymisable, result.Kind, $"A malformed type {frame[0]} frame should be refused");
        Assert.AreEqual(3L, result.LineNumber, "The refusal should name the line of the malformed frame");
        Assert.IsEmpty(output, "A refused recording should write nothing");
    }

    /// <summary>
    /// Two runs with the system random source draw different offsets and factors.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task PipeRecordingAnonymiserTwoRunsWithSystemRandomDiffer()
    {
        // Arrange
        var recording = RecordingOf(_version2, StandardIsland(1, "Ostia", 100));

        // Act
        var (_, firstOutput) = await AnonymiseAsync(recording, new PipeAnonymiserRandom());
        var (_, secondOutput) = await AnonymiseAsync(recording, new PipeAnonymiserRandom());

        // Assert
        var first = OutputFrames(firstOutput);
        var second = OutputFrames(secondOutput);

        Assert.AreNotEqual(first[0].Time, second[0].Time, "The two runs should draw different offsets");
        Assert.AreNotEqual(ParseIsland(first[1].Frame).Entries[0].Generation, ParseIsland(second[1].Frame).Entries[0].Generation, "The two runs should draw different factors");
    }

    /// <summary>
    /// A receive time the offset would move before the earliest time is an invalid line.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [TestCategory("AC5")]
    public async Task PipeRecordingAnonymiserShiftBeforeEarliestTimeIsInvalidLine()
    {
        // Arrange
        var recording = Recording((_start, _version2), (DateTimeOffset.MinValue.AddDays(10), _sessionEnd));

        // Act
        var (result, _) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(0.0));

        // Assert
        Assert.AreEqual(PipeAnonymiseResultKind.RecordingProblem, result.Kind, "The recording should be refused");
        Assert.IsNotNull(result.Problem, "The problem should be set");
        Assert.AreEqual(PipeReplayProblemKind.InvalidLine, result.Problem.Kind, "The line should be invalid");
        Assert.AreEqual(3L, result.Problem.LineNumber, "The problem should name the line of the frame");
    }

    /// <summary>
    /// A recording that fails to be read, in either pass, is a read failure.
    /// </summary>
    /// <param name="pass">The pass in which the read fails</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(1)]
    [DataRow(2)]
    public async Task PipeRecordingAnonymiserReadErrorIsReadFailed(int pass)
    {
        // Arrange
        var content = RecordingOf(ReplayScenario());
        var recording = new TwoPassRecordingStream(content, content, content.Length / 2, pass);

        // Act
        var (result, _) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(PipeAnonymiseResultKind.RecordingProblem, result.Kind, "The recording should be refused");
        Assert.AreEqual(PipeReplayProblemKind.ReadFailed, result.Problem?.Kind, "A failing read should be a read failure");
    }

    /// <summary>
    /// A recording that differs between the two passes is a read failure.
    /// </summary>
    /// <param name="description">How the second pass differs</param>
    /// <param name="secondPass">The content of the second pass</param>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DynamicData(nameof(ChangedSecondPasses))]
    public async Task PipeRecordingAnonymiserFileChangedBetweenPassesIsReadFailed(string description, byte[] secondPass)
    {
        // Arrange
        var recording = new TwoPassRecordingStream(RecordingOf(_version2, SessionStart("Alice"), StandardIsland(1, "Ostia", 100)), secondPass);

        // Act
        var (result, _) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(2, recording.Pass, $"The recording should be read twice ({description})");
        Assert.AreEqual(PipeAnonymiseResultKind.RecordingProblem, result.Kind, $"The recording should be refused ({description})");
        Assert.AreEqual(PipeReplayProblemKind.ReadFailed, result.Problem?.Kind, $"A recording that changed should be a read failure ({description})");
    }

    /// <summary>
    /// A recording stream that cannot seek is a read failure.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task PipeRecordingAnonymiserNonSeekableRecordingIsReadFailed()
    {
        // Arrange
        var recording = new ChunkedStream(RecordingOf(_version2, _sessionEnd), 7);

        // Act
        var (result, _) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(PipeAnonymiseResultKind.RecordingProblem, result.Kind, "The recording should be refused");
        Assert.AreEqual(PipeReplayProblemKind.ReadFailed, result.Problem?.Kind, "A recording that cannot seek should be a read failure");
    }

    /// <summary>
    /// A header start so near the earliest time that the shift could pass it is not used: the default start is shifted
    /// instead.
    /// </summary>
    /// <returns>The task</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task PipeRecordingAnonymiserStartedNearEarliestTimeUsesDefault()
    {
        // Arrange
        var recording = Encoding.UTF8.GetBytes(PipeRecordingFormat.FormatHeader(DateTimeOffset.MinValue.AddDays(100)));

        // Act
        var (result, output) = await AnonymiseAsync(recording, new ScriptedPipeAnonymiserRandom(Up));

        // Assert
        Assert.AreEqual(PipeAnonymiseResultKind.Anonymised, result.Kind, "The recording should be anonymised");
        Assert.AreEqual(PipeRecordingFormat.FormatHeader(_defaultStarted - _upOffset), Encoding.UTF8.GetString(output), "The default start should be shifted instead");
    }

    /// <summary>
    /// Creates an entry with the given generation, consumption, delta, summed and average productivity, a building count
    /// of 4 and fixed other values.
    /// </summary>
    /// <param name="values">Generation, consumption, delta, summed and average productivity</param>
    /// <returns>The entry</returns>
    private static ProductionEntry SteppedEntry(float[] values)
    {
        return new ProductionEntry
               {
                   ProductGuid = 10,
                   Generation = values[0],
                   Consumption = values[1],
                   Delta = values[2],
                   PerfectGeneration = 1200f,
                   PerfectConsumption = 900f,
                   BuildingCount = 4,
                   Maintenance = 100,
                   Income = 500f,
                   Profit = 400,
                   SummedProductivity = values[3],
                   AverageProductivity = values[4],
                   WorkforceAmounts = _noAmounts,
                   BuildingAmounts = _noAmounts
               };
    }

    /// <summary>
    /// Gives a float field of an entry by its name.
    /// </summary>
    /// <param name="entry">The entry</param>
    /// <param name="field">The field name</param>
    /// <returns>The value</returns>
    private static float FieldValue(ProductionEntry entry, string field)
    {
        return field switch
               {
                   nameof(ProductionEntry.Generation) => entry.Generation,
                   nameof(ProductionEntry.Delta) => entry.Delta,
                   nameof(ProductionEntry.AverageProductivity) => entry.AverageProductivity,
                   _ => throw new ArgumentOutOfRangeException(nameof(field), field, "The field is not covered")
               };
    }

    /// <summary>
    /// Gives the adjacent float of a value, away from zero or towards it.
    /// </summary>
    /// <param name="value">The non-zero value</param>
    /// <param name="awayFromZero">Whether to step away from zero</param>
    /// <returns>The adjacent float</returns>
    private static float Step(float value, bool awayFromZero)
    {
        return awayFromZero == (value > 0) ? MathF.BitIncrement(value) : MathF.BitDecrement(value);
    }

    /// <summary>
    /// Gives the distance of the delta from the generation minus the consumption, in double.
    /// </summary>
    /// <param name="entry">The written entry</param>
    /// <returns>The distance</returns>
    private static double DeltaDeviation(ProductionEntry entry)
    {
        return Math.Abs(entry.Delta - ((double)entry.Generation - entry.Consumption));
    }

    /// <summary>
    /// Gives the allowed distance of the delta: 2^-22 times the largest of the three magnitudes, plus 2^-148 (two subnormal
    /// float32 steps).
    /// </summary>
    /// <param name="entry">The written entry</param>
    /// <returns>The tolerance</returns>
    private static double DeltaTolerance(ProductionEntry entry)
    {
        return Math.ScaleB(Math.Max(Math.Abs((double)entry.Generation), Math.Max(Math.Abs((double)entry.Consumption), Math.Abs((double)entry.Delta))), -22) + Math.ScaleB(1.0, -148);
    }

    /// <summary>
    /// Gives the distance of the average from 100 times the summed productivity over the building count, in double.
    /// </summary>
    /// <param name="entry">The written entry</param>
    /// <returns>The distance</returns>
    private static double AverageDeviation(ProductionEntry entry)
    {
        return Math.Abs(entry.AverageProductivity - (100.0 * entry.SummedProductivity / entry.BuildingCount));
    }

    /// <summary>
    /// Gives the allowed distance of the average: 2^-22 times the larger of the two magnitudes, plus 2^-148 (two subnormal
    /// float32 steps).
    /// </summary>
    /// <param name="entry">The written entry</param>
    /// <returns>The tolerance</returns>
    private static double AverageTolerance(ProductionEntry entry)
    {
        return Math.ScaleB(Math.Max(Math.Abs((double)entry.AverageProductivity), Math.Abs(100.0 * entry.SummedProductivity / entry.BuildingCount)), -22) + Math.ScaleB(1.0, -148);
    }

    /// <summary>
    /// Creates the frames of the replay scenario: a version, a repeated session end, a session start, two ticks of two
    /// islands, a rename, the last tick closed by the stream end.
    /// </summary>
    /// <returns>The frames</returns>
    private static byte[][] ReplayScenario()
    {
        return [
                   _version2,
                   _sessionEnd,
                   _sessionEnd,
                   SessionStart("Alice"),
                   StandardIsland(1, "Ostia", 100),
                   StandardIsland(2, "Roma", 100),
                   StandardIsland(1, "Ostia Nova", 200),
                   StandardIsland(2, "Roma", 200)
               ];
    }

    /// <summary>
    /// Creates a session-start frame.
    /// </summary>
    /// <param name="headline">The figure's name</param>
    /// <returns>The frame</returns>
    private static byte[] SessionStart(string headline)
    {
        return new PipeFrameBuilder().Byte(1).StringValue(headline).Build();
    }

    /// <summary>
    /// Creates an island frame.
    /// </summary>
    /// <param name="sessionGuid">The session GUID, which tells the islands apart</param>
    /// <param name="name">The island's name</param>
    /// <param name="gameTime">The game time</param>
    /// <param name="entries">The bytes of the entries</param>
    /// <returns>The frame</returns>
    private static byte[] Island(int sessionGuid, string name, long gameTime, params byte[][] entries)
    {
        return new PipeFrameBuilder().Byte(3)
                                     .Byte(7)
                                     .Byte(1)
                                     .Byte(0)
                                     .Int32Value(sessionGuid)
                                     .StringValue(name)
                                     .Int64Value(gameTime)
                                     .Int32Value(entries.Length)
                                     .Raw([.. entries.SelectMany(entry => entry)])
                                     .Build();
    }

    /// <summary>
    /// Creates an island frame with one standard entry, a repeated workforce GUID and a building pair.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="name">The island's name</param>
    /// <param name="gameTime">The game time</param>
    /// <returns>The frame</returns>
    private static byte[] StandardIsland(int sessionGuid, string name, long gameTime)
    {
        return Island(sessionGuid, name, gameTime, EntryBytes(StandardEntry(sessionGuid + 10), [new(1, 20), new(1, 30)], [new(3, 4)]));
    }

    /// <summary>
    /// Creates an entry of non-zero, distinct values.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <returns>The entry</returns>
    private static ProductionEntry StandardEntry(int productGuid)
    {
        return Entry(productGuid, 1000f, 100, 500f, 400);
    }

    /// <summary>
    /// Creates an entry with the given generation, maintenance, income and profit and fixed other values.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="generation">The generation</param>
    /// <param name="maintenance">The maintenance</param>
    /// <param name="income">The income</param>
    /// <param name="profit">The profit</param>
    /// <returns>The entry</returns>
    private static ProductionEntry Entry(int productGuid, float generation, int maintenance, float income, int profit)
    {
        return new ProductionEntry
               {
                   ProductGuid = productGuid,
                   Generation = generation,
                   Consumption = 800f,
                   Delta = 200f,
                   PerfectGeneration = 1200f,
                   PerfectConsumption = 900f,
                   BuildingCount = 4,
                   Maintenance = maintenance,
                   Income = income,
                   Profit = profit,
                   SummedProductivity = 300f,
                   AverageProductivity = 75f,
                   WorkforceAmounts = _noAmounts,
                   BuildingAmounts = _noAmounts
               };
    }

    /// <summary>
    /// Writes the bytes of an entry with the given wire pairs of its maps.
    /// </summary>
    /// <param name="entry">The scalar values</param>
    /// <param name="workforce">The workforce pairs</param>
    /// <param name="buildings">The building pairs</param>
    /// <returns>The bytes</returns>
    private static byte[] EntryBytes(ProductionEntry entry, KeyValuePair<int, int>[] workforce, KeyValuePair<int, int>[] buildings)
    {
        return new PipeFrameBuilder().Int32Value(entry.ProductGuid)
                                     .Float32Value(entry.Generation)
                                     .Float32Value(entry.Consumption)
                                     .Float32Value(entry.Delta)
                                     .Float32Value(entry.PerfectGeneration)
                                     .Float32Value(entry.PerfectConsumption)
                                     .Int32Value(entry.BuildingCount)
                                     .Int32Value(entry.Maintenance)
                                     .Float32Value(entry.Income)
                                     .Int32Value(entry.Profit)
                                     .Float32Value(entry.SummedProductivity)
                                     .Float32Value(entry.AverageProductivity)
                                     .Map(workforce)
                                     .Map(buildings)
                                     .Build();
    }

    /// <summary>
    /// Creates the little-endian bytes of a float's bits.
    /// </summary>
    /// <param name="bits">The bits</param>
    /// <returns>The bytes</returns>
    private static byte[] Bits(uint bits)
    {
        var bytes = new byte[sizeof(uint)];

        BinaryPrimitives.WriteUInt32LittleEndian(bytes, bits);

        return bytes;
    }

    /// <summary>
    /// Reads the bits of a float in a frame.
    /// </summary>
    /// <param name="frame">The frame</param>
    /// <param name="offset">The offset of the float</param>
    /// <returns>The bits</returns>
    private static uint FloatBits(byte[] frame, int offset)
    {
        return BinaryPrimitives.ReadUInt32LittleEndian(frame.AsSpan(offset));
    }

    /// <summary>
    /// Creates a recording from frames with their receive times; the header's start is the first time.
    /// </summary>
    /// <param name="lines">The frames with their receive times</param>
    /// <returns>The file bytes</returns>
    private static byte[] Recording(params (DateTimeOffset Time, byte[] Frame)[] lines)
    {
        var header = PipeRecordingFormat.FormatHeader(lines.Length > 0 ? lines[0].Time : _start);

        return Encoding.UTF8.GetBytes(string.Concat(header, string.Concat(lines.Select(line => PipeRecordingFormat.FormatFrameLine(line.Time, line.Frame)))));
    }

    /// <summary>
    /// Creates a recording of frames one second apart from the start on.
    /// </summary>
    /// <param name="frames">The frames</param>
    /// <returns>The file bytes</returns>
    private static byte[] RecordingOf(params byte[][] frames)
    {
        return Recording(frames.Select((frame, index) => (_start.AddSeconds(index), frame)).ToArray());
    }

    /// <summary>
    /// Splits an output into its lines without their line feeds.
    /// </summary>
    /// <param name="output">The output bytes</param>
    /// <returns>The lines</returns>
    private static List<string> OutputLines(byte[] output)
    {
        return Encoding.UTF8.GetString(output).Split('\n').SkipLast(1).ToList();
    }

    /// <summary>
    /// Reads the frame lines of an output.
    /// </summary>
    /// <param name="output">The output bytes</param>
    /// <returns>The receive times and frames in file order</returns>
    private static List<(DateTimeOffset Time, byte[] Frame)> OutputFrames(byte[] output)
    {
        return OutputLines(output).Skip(1)
                                  .Select(line => PipeRecordingFormat.TryParseFrameLine(Encoding.UTF8.GetBytes(line), out var time, out var frame)
                                                      ? (time, frame)
                                                      : throw new InvalidOperationException("The output holds an invalid frame line"))
                                  .ToList();
    }

    /// <summary>
    /// Parses an island frame.
    /// </summary>
    /// <param name="frame">The frame</param>
    /// <returns>The message</returns>
    private static AreaProductionStatisticsMessage ParseIsland(byte[] frame)
    {
        return PipeMessageParser.Parse(frame).Message as AreaProductionStatisticsMessage ?? throw new InvalidOperationException("The frame is no island frame");
    }

    /// <summary>
    /// Walks an island frame field by field and returns its wire layout.
    /// </summary>
    /// <param name="frame">The frame</param>
    /// <returns>The position behind the last field and, per entry, its offset and its map pairs in wire order</returns>
    private static (int End, List<(int Offset, List<KeyValuePair<int, int>> Workforce, List<KeyValuePair<int, int>> Buildings)> Entries) WalkIsland(byte[] frame)
    {
        var position = 9 + frame[8] + sizeof(long);
        var count = BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(position));
        var entries = new List<(int Offset, List<KeyValuePair<int, int>> Workforce, List<KeyValuePair<int, int>> Buildings)>();

        position += sizeof(int);

        for (var index = 0; index < count; index++)
        {
            var offset = position;

            position += EntryScalarsLength;

            var workforce = ReadPairs(frame, ref position);
            var buildings = ReadPairs(frame, ref position);

            entries.Add((offset, workforce, buildings));
        }

        return (position, entries);
    }

    /// <summary>
    /// Reads the pairs of a map in wire order.
    /// </summary>
    /// <param name="frame">The frame</param>
    /// <param name="position">The position of the map's count; behind the map afterwards</param>
    /// <returns>The pairs</returns>
    private static List<KeyValuePair<int, int>> ReadPairs(byte[] frame, ref int position)
    {
        var count = BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(position));
        var pairs = new List<KeyValuePair<int, int>>();

        position += sizeof(int);

        for (var index = 0; index < count; index++)
        {
            pairs.Add(new KeyValuePair<int, int>(BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(position)), BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(position + sizeof(int)))));
            position += 2 * sizeof(int);
        }

        return pairs;
    }

    /// <summary>
    /// Describes a map pair.
    /// </summary>
    /// <param name="pair">The pair</param>
    /// <returns>The description</returns>
    private static string DescribePair(KeyValuePair<int, int> pair)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{pair.Key}={pair.Value}");
    }

    /// <summary>
    /// Gives the name a frame carries, or "-" for a frame without a name.
    /// </summary>
    /// <param name="frame">The frame</param>
    /// <returns>The name</returns>
    private static string NameOf(byte[] frame)
    {
        return PipeMessageParser.Parse(frame).Message switch
               {
                   SessionStartMessage start => start.Headline,
                   AreaProductionStatisticsMessage area => area.AreaName,
                   _ => "-"
               };
    }

    /// <summary>
    /// Gives the ratios of the multiplied amounts of an anonymised entry to their originals.
    /// </summary>
    /// <param name="original">The original entry</param>
    /// <param name="anonymised">The anonymised entry</param>
    /// <returns>The ratios of generation, consumption, perfect generation, perfect consumption, income and summed productivity</returns>
    private static double[] MultipliedRatios(ProductionEntry original, ProductionEntry anonymised)
    {
        return [
                   (double)anonymised.Generation / original.Generation,
                   (double)anonymised.Consumption / original.Consumption,
                   (double)anonymised.PerfectGeneration / original.PerfectGeneration,
                   (double)anonymised.PerfectConsumption / original.PerfectConsumption,
                   (double)anonymised.Income / original.Income,
                   (double)anonymised.SummedProductivity / original.SummedProductivity
               ];
    }

    /// <summary>
    /// Describes what of a frame the anonymiser keeps: a version or session end whole, of an island frame its key, game
    /// time, entries, product GUIDs, building counts, building pairs and workforce GUIDs.
    /// </summary>
    /// <param name="frame">The frame</param>
    /// <returns>The description</returns>
    private static string DescribeStructure(byte[] frame)
    {
        var result = PipeMessageParser.Parse(frame);

        return result.Message switch
               {
                   AreaProductionStatisticsMessage area => DescribeIslandStructure(area, frame),
                   SessionStartMessage => "SessionStart",
                   null => $"Error {result.Error}",
                   _ => Convert.ToBase64String(frame)
               };
    }

    /// <summary>
    /// Describes what of an island frame the anonymiser keeps.
    /// </summary>
    /// <param name="area">The parsed frame</param>
    /// <param name="frame">The frame bytes</param>
    /// <returns>The description</returns>
    private static string DescribeIslandStructure(AreaProductionStatisticsMessage area, byte[] frame)
    {
        var wire = WalkIsland(frame).Entries;
        var entries = area.Entries.Select((entry, index) => string.Create(CultureInfo.InvariantCulture,
                                                                          $"{entry.ProductGuid} bc={entry.BuildingCount} w=[{string.Join(",", wire[index].Workforce.Select(pair => pair.Key))}] b=[{string.Join(",", wire[index].Buildings.Select(DescribePair))}]"));

        return string.Create(CultureInfo.InvariantCulture, $"Island {area.SessionId}/{area.IslandId}/{area.AreaIndex}/{area.SessionGuid} gt={area.Timestamp} [{string.Join(";", entries)}]");
    }

    /// <summary>
    /// Describes a replayed item without names and economic values, with its receive time moved earlier by a shift.
    /// </summary>
    /// <param name="item">The item</param>
    /// <param name="shift">The shift to subtract from a tick's receive time</param>
    /// <returns>The description</returns>
    private static string DescribeShape(PipeTickResult item, TimeSpan shift)
    {
        if (item.Tick is null)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{item.Kind} version={item.Version} error={item.Error} key={item.IslandKey}");
        }

        var islands = string.Join(";", item.Tick.Islands.Select(DescribeIslandShape));

        return string.Create(CultureInfo.InvariantCulture, $"Tick {item.Tick.CloseReason} game={item.Tick.GameTime} received={(item.Tick.ReceiveTime - shift).UtcTicks} [{islands}]");
    }

    /// <summary>
    /// Describes a replayed island without its name and economic values.
    /// </summary>
    /// <param name="island">The island</param>
    /// <returns>The description</returns>
    private static string DescribeIslandShape(PipeTickIsland island)
    {
        var entries = island.Entries.Select(entry => string.Create(CultureInfo.InvariantCulture,
                                                                   $"{entry.ProductGuid} bc={entry.BuildingCount} w=[{string.Join(",", entry.WorkforceAmounts.Keys.Order())}] b=[{string.Join(",", entry.BuildingAmounts.OrderBy(pair => pair.Key).Select(DescribePair))}]"));

        return string.Create(CultureInfo.InvariantCulture, $"{island.Key} session={island.SessionId} [{string.Join(",", entries)}]");
    }

    /// <summary>
    /// Creates a trade route.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="name">The route name</param>
    /// <param name="folder">The folder name</param>
    /// <param name="counts">The major and minor problem counts, the ship count and the lost-ship count</param>
    /// <param name="stations">The stations</param>
    /// <returns>The route</returns>
    private static TradeRoute TradeRouteOf(int id, string name, string folder, (int Major, int Minor, int Ships, int Lost) counts, params TradeRouteStation[] stations)
    {
        return new TradeRoute
               {
                   Id = id,
                   Name = name,
                   Folder = folder,
                   MajorProblems = counts.Major,
                   MinorProblems = counts.Minor,
                   Ships = counts.Ships,
                   LostShips = counts.Lost,
                   Stations = stations
               };
    }

    /// <summary>
    /// Creates a station whose island ID, area index and session GUID are derived from its ID and session ID.
    /// </summary>
    /// <param name="id">The station ID</param>
    /// <param name="sessionId">The session ID</param>
    /// <param name="owner">The owner</param>
    /// <param name="flags">The throw-overboard, wait-until-full and wait-until-empty flags</param>
    /// <param name="goods">The goods</param>
    /// <returns>The station</returns>
    private static TradeRouteStation StationOf(int id, byte sessionId, int owner, (bool ThrowOverboard, bool WaitUntilFull, bool WaitUntilEmpty) flags, params TradeRouteGood[] goods)
    {
        return new TradeRouteStation
               {
                   Id = id,
                   SessionId = sessionId,
                   IslandId = (byte)(255 - sessionId),
                   AreaIndex = (byte)(id % 3),
                   SessionGuid = -1000 * id,
                   Owner = owner,
                   ThrowOverboard = flags.ThrowOverboard,
                   WaitUntilFull = flags.WaitUntilFull,
                   WaitUntilEmpty = flags.WaitUntilEmpty,
                   Goods = goods
               };
    }

    /// <summary>
    /// Creates a good.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="amount">The amount</param>
    /// <param name="loading">Whether the good is loaded</param>
    /// <returns>The good</returns>
    private static TradeRouteGood GoodOf(int productGuid, int amount, bool loading)
    {
        return new TradeRouteGood
               {
                   ProductGuid = productGuid,
                   Amount = amount,
                   Loading = loading
               };
    }

    /// <summary>
    /// Creates an item offer.
    /// </summary>
    /// <param name="traderId">The trader ID</param>
    /// <param name="itemGuids">The item GUIDs</param>
    /// <returns>The offer</returns>
    private static ItemOffer OfferOf(int traderId, params int[] itemGuids)
    {
        return new ItemOffer
               {
                   TraderId = traderId,
                   ItemGuids = itemGuids
               };
    }

    /// <summary>
    /// Creates a trade-route frame of routes.
    /// </summary>
    /// <param name="routes">The routes</param>
    /// <returns>The frame</returns>
    private static byte[] TradeRoutesFrame(params TradeRoute[] routes)
    {
        return new PipeFrameBuilder().Byte(4).TradeRoutes(routes).Build();
    }

    /// <summary>
    /// Creates a well-formed frame of one element per level. Type 4: one route (station count at 38) of one station (goods
    /// count at 58) of one good, 71 bytes. Type 5: one offer (item count at 9) of one item, 17 bytes. The top count is at 1.
    /// </summary>
    /// <param name="type">The type byte, 4 or 5</param>
    /// <returns>The frame</returns>
    private static byte[] ReferenceTradeFrame(byte type)
    {
        var station = StationOf(11, 200, 1, (false, false, false), GoodOf(1010, 5, true));

        return type == (byte)PipeMessageType.TradeRoutes
                   ? TradeRoutesFrame(TradeRouteOf(7, "Route", "Folder", _noCounts, station))
                   : new PipeFrameBuilder().Byte(5).ItemOffers([OfferOf(8, 1000)]).Build();
    }

    /// <summary>
    /// Overwrites a little-endian 32-bit integer of a frame.
    /// </summary>
    /// <param name="frame">The frame</param>
    /// <param name="offset">The offset of the integer</param>
    /// <param name="value">The new value</param>
    /// <returns>A copy of the frame with the new value</returns>
    private static byte[] WithInt(byte[] frame, int offset, int value)
    {
        var copy = frame.ToArray();

        BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(offset), value);

        return copy;
    }

    /// <summary>
    /// Creates an island frame named <c>a</c> of 64 entries with distinct workforce and building GUIDs: 63 of 1,024 pairs
    /// per map and the last of 1,024 workforce pairs and a number of building pairs; 1,048,574 bytes for 573.
    /// </summary>
    /// <param name="lastBuildings">The number of building pairs of the last entry</param>
    /// <returns>The frame</returns>
    private static byte[] LargeIsland(int lastBuildings)
    {
        var entries = Enumerable.Range(0, 64)
                                .Select(index => EntryBytes(Entry(10 + index, 1000f, 50, 500f, 400), Pairs(index * 10000, 1024), Pairs((index * 10000) + 5000, index == 63 ? lastBuildings : 1024)))
                                .ToArray();

        return Island(1, "a", 100, entries);
    }

    /// <summary>
    /// Creates map pairs of consecutive GUIDs, each with the amount 3.
    /// </summary>
    /// <param name="firstGuid">The first GUID</param>
    /// <param name="count">The number of pairs</param>
    /// <returns>The pairs</returns>
    private static KeyValuePair<int, int>[] Pairs(int firstGuid, int count)
    {
        return [.. Enumerable.Range(firstGuid, count).Select(guid => new KeyValuePair<int, int>(guid, 3))];
    }

    /// <summary>
    /// Creates a trade-route frame of 1,024 routes named <c>a</c> in folder <c>b</c>, each with one station of a number of
    /// goods: 1,011 bytes per route for 107 goods.
    /// </summary>
    /// <param name="goods">The number of goods per station</param>
    /// <returns>The frame</returns>
    private static byte[] LargeTradeRoutesFrame(int goods)
    {
        var station = StationOf(11, 200, 1, (false, false, false), [.. Enumerable.Range(1, goods).Select(index => GoodOf(1000 + index, index, true))]);
        var route = TradeRouteOf(7, "a", "b", (1, 1, 2, 1), station);

        return TradeRoutesFrame([.. Enumerable.Repeat(route, PipeProtocol.MaxTradeRoutes)]);
    }

    /// <summary>
    /// Parses a trade-route frame.
    /// </summary>
    /// <param name="frame">The frame</param>
    /// <returns>The message</returns>
    private static TradeRoutesMessage ParseTradeRoutes(byte[] frame)
    {
        return PipeMessageParser.Parse(frame).Message as TradeRoutesMessage ?? throw new InvalidOperationException("The frame is no trade-route frame");
    }

    /// <summary>
    /// Gives the names a frame carries: per route its name and folder, or the name of <see cref="NameOf" />.
    /// </summary>
    /// <param name="frame">The frame</param>
    /// <returns>The names</returns>
    private static string NamesOf(byte[] frame)
    {
        return PipeMessageParser.Parse(frame).Message is TradeRoutesMessage routes
                   ? string.Join("; ", routes.Routes.Select(route => $"{route.Name}|{route.Folder}"))
                   : NameOf(frame);
    }

    /// <summary>
    /// Describes what of a trade-route message the anonymiser keeps: per route its ID; per station its ID, island key,
    /// owner and named flags; per good its GUID and loading flag; in order.
    /// </summary>
    /// <param name="message">The message</param>
    /// <returns>The description</returns>
    private static string DescribeTradeStructure(TradeRoutesMessage message)
    {
        return string.Join("; ", message.Routes.Select(route => string.Create(CultureInfo.InvariantCulture, $"route {route.Id} [{string.Join(", ", route.Stations.Select(DescribeStationStructure))}]")));
    }

    /// <summary>
    /// Describes what of a station the anonymiser keeps.
    /// </summary>
    /// <param name="station">The station</param>
    /// <returns>The description</returns>
    private static string DescribeStationStructure(TradeRouteStation station)
    {
        var goods = station.Goods.Select(good => string.Create(CultureInfo.InvariantCulture, $"{good.ProductGuid} loading {good.Loading}"));

        return string.Create(CultureInfo.InvariantCulture,
                             $"station {station.Id} {station.SessionId}/{station.IslandId}/{station.AreaIndex}/{station.SessionGuid} owner {station.Owner} {station.ThrowOverboard}/{station.WaitUntilFull}/{station.WaitUntilEmpty} goods [{string.Join(", ", goods)}]");
    }

    /// <summary>
    /// Describes the amounts of a trade-route message: per route its major and minor problem, ship and lost-ship counts and
    /// the goods amounts of its stations.
    /// </summary>
    /// <param name="message">The message</param>
    /// <returns>The description</returns>
    private static string DescribeTradeAmounts(TradeRoutesMessage message)
    {
        return string.Join("; ",
                           message.Routes.Select(route => string.Create(CultureInfo.InvariantCulture,
                                                                        $"{route.MajorProblems}/{route.MinorProblems}/{route.Ships}/{route.LostShips} [{string.Join("|", route.Stations.Select(station => string.Join(",", station.Goods.Select(good => good.Amount.ToString(CultureInfo.InvariantCulture)))))}]")));
    }

    /// <summary>
    /// Anonymises a recording held in memory.
    /// </summary>
    /// <param name="recording">The recording bytes</param>
    /// <param name="random">The random source</param>
    /// <returns>The result and the output bytes</returns>
    private Task<(PipeAnonymiseResult Result, byte[] Output)> AnonymiseAsync(byte[] recording, IPipeAnonymiserRandom random)
    {
        return AnonymiseAsync(new MemoryStream(recording), random);
    }

    /// <summary>
    /// Anonymises a recording stream into memory.
    /// </summary>
    /// <param name="recording">The recording stream</param>
    /// <param name="random">The random source</param>
    /// <returns>The result and the output bytes</returns>
    private async Task<(PipeAnonymiseResult Result, byte[] Output)> AnonymiseAsync(Stream recording, IPipeAnonymiserRandom random)
    {
        using var output = new MemoryStream();

        var result = await new PipeRecordingAnonymiser(random).AnonymiseAsync(recording, output, TestContext.CancellationToken);

        return (result, output.ToArray());
    }

    /// <summary>
    /// Replays a recording through the message reader and the tick assembler at maximum speed.
    /// </summary>
    /// <param name="recording">The recording bytes</param>
    /// <returns>All items, the end last</returns>
    private async Task<List<PipeTickResult>> ReplayAsync(byte[] recording)
    {
        var waits = new RecordingTimeProvider(_start);
        var clock = new PipeReplayClock(_start);

        using var stream = new PipeReplayStream(new MemoryStream(recording), PipeReplaySpeed.Maximum, clock, waits);
        using var assembler = new PipeTickAssembler(new PipeMessageReader(stream), clock);

        var drain = DrainAsync(assembler);

        await waits.RunWaitsAsync(drain, TestContext.CancellationToken);

        return await drain;
    }

    /// <summary>
    /// Reads a tick assembler to its end.
    /// </summary>
    /// <param name="assembler">The assembler</param>
    /// <returns>All results, the end last</returns>
    private async Task<List<PipeTickResult>> DrainAsync(PipeTickAssembler assembler)
    {
        var results = new List<PipeTickResult>();
        var result = await assembler.ReadAsync(TestContext.CancellationToken);

        results.Add(result);

        while (result.Kind != PipeTickResultKind.EndOfStream && results.Count < 1000)
        {
            result = await assembler.ReadAsync(TestContext.CancellationToken);

            results.Add(result);
        }

        return results;
    }

    #endregion // Methods
}