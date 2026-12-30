using System.Globalization;
using System.Text.RegularExpressions;

using AngleSharp.Dom;

using Bunit;

using Censio.Contracts;
using Censio.Server.Components;
using Censio.Server.Components.Layout;
using Censio.Server.Components.Pages;
using Censio.Server.Data;
using Censio.Server.Data.Tests;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the charts of one good of an island, <see cref="GoodTrend" />.
/// </summary>
[TestClass]
public sealed partial class GoodTrendTests
{
    #region Constants

    /// <summary>
    /// The session GUID of the shown island.
    /// </summary>
    private const int Session = 3245;

    /// <summary>
    /// The product GUID of the shown good.
    /// </summary>
    private const int Good = 1001;

    /// <summary>
    /// The selector of the drawn charts.
    /// </summary>
    private const string ChartSelector = "svg.mud-chart-line";

    /// <summary>
    /// The text the page shows for a profile that is not found.
    /// </summary>
    private const string NotFound = "Not found.";

    /// <summary>
    /// How long the test waits to see that nothing changes, in milliseconds.
    /// </summary>
    private const int NegativeWaitMilliseconds = 400;

    /// <summary>
    /// The accessible name of the time-axis switch.
    /// </summary>
    private const string TimeAxisGroup = "Time axis";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The profile of the tests.
    /// </summary>
    private static readonly Guid _profile = new("11111111-1111-4111-8111-111111111111");

    /// <summary>
    /// Another profile.
    /// </summary>
    private static readonly Guid _otherProfile = new("22222222-2222-4222-8222-222222222222");

    /// <summary>
    /// The time of the last point the fake gives.
    /// </summary>
    private static readonly DateTimeOffset _pointEnd = new(2026, 11, 13, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// The hover points of two charts of two points in each of three lines.
    /// </summary>
    private static readonly int[] _twoSmallCharts = [6, 6];

    /// <summary>
    /// The hover points of two charts of three points in each of three lines.
    /// </summary>
    private static readonly int[] _twoLargerCharts = [9, 9];

    /// <summary>
    /// The English chart headings.
    /// </summary>
    private static readonly string[] _englishHeadings = ["This island", "All islands of the region"];

    /// <summary>
    /// The German chart headings.
    /// </summary>
    private static readonly string[] _germanHeadings = ["Diese Insel", "Alle Inseln der Region"];

    /// <summary>
    /// The German names of the lines of a good chart.
    /// </summary>
    private static readonly string[] _germanLegend = ["Produktion", "Verbrauch", "Delta"];

    /// <summary>
    /// The attributes that hold an address.
    /// </summary>
    private static readonly string[] _addressAttributes = ["src", "href", "xlink:href", "action", "srcset", "data"];

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="GoodTrendTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public GoodTrendTests(TestContext testContext)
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
    /// The page shows the good's name as heading and title, the island and region as links with the profile under it, the
    /// range line, and the headings and legends of both charts, in the language shown.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="goodName">The shown name of the good</param>
    /// <param name="regionName">The shown name of the region</param>
    /// <param name="range">The range line</param>
    /// <param name="headings">The chart headings, joined by <c>|</c></param>
    /// <param name="legend">The names of the lines, joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [TestCategory("AC2")]
    [DataRow(UiLanguage.English, "Wood", "Latium", "Last 24 hours up to the latest tick", "This island|All islands of the region", "Production|Consumption|Delta")]
    [DataRow(UiLanguage.German, "Holz", "Latium DE", "Letzte 24 Stunden bis zum letzten Tick", "Diese Insel|Alle Inseln der Region", "Produktion|Verbrauch|Delta")]
    public async Task GoodTrendShowsHeadingLinksAndChartHeadings(UiLanguage language, string goodName, string regionName, string range, string headings, string legend)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Good, "Wood", "Holz", null), PageTestHost.RegionEntry(Session, 900001, "Latium", "Latium DE"));
        await StoreProfileAsync(host);

        var head = host.Context.Render<HeadOutlet>();

        // Act
        var page = RenderGood(host, language);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, page.FindAll(ChartSelector), "Both charts should be drawn"), PageTestHost.WaitBound);

        var line = page.FindAll("p").Single(paragraph => paragraph.QuerySelector("a") is not null);

        Assert.AreEqual(goodName, page.Find("h1").TextContent.Trim(), "The heading should be the good's shown name");
        Assert.AreEqual($"Censio – {goodName}", head.Find("title").TextContent, "The page title should name the good");
        Assert.AreEqual($"Isle A · {regionName} · Test profile", WhitespaceRun().Replace(line.TextContent, " ").Trim(), "The line should name the island, the region and the profile");
        Assert.AreSequenceEqual([PageAddress.IslandLink(_profile, new IslandKey(Session, 1, 0)), PageAddress.RegionLink(_profile, Session)], line.QuerySelectorAll("a").Select(link => link.GetAttribute("href")).ToList(), "The island should link to its detail and the region to its islands");
        Assert.Contains(range, page.FindAll("p").Select(paragraph => paragraph.TextContent.Trim()).ToList(), $"The page should show the range line '{range}'");
        Assert.AreSequenceEqual(headings.Split('|'), page.FindAll("h2").Select(heading => heading.TextContent.Trim()).ToList(), "The page should show the heading of each chart");
        Assert.AreSequenceEqual(legend.Split('|'), TrendChartTests.LegendNames(page.Find(".censio-chart-legend")), "The chart should name its three lines in the language shown");
    }

    /// <summary>
    /// The headings of both charts keep their spacing: neither they nor an element around them carries the spacing class
    /// the island page gives its chart.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task GoodTrendChartHeadingsKeepTheirSpacing()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreProfileAsync(host);

        // Act
        var page = RenderGood(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("h2").Count == 2, PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("h2").Where(heading => IslandDetailTests.SpacedBy(heading) is not null).ToList(), "No chart heading of a good's page should be spaced down");
    }

    /// <summary>
    /// A stored icon reads neither chart and keeps both charts' read numbers and chart components.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task GoodTrendStoredIconReadsNoTrendsAndKeepsCharts()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Good, "Wood", "Holz", IconReference()));
        await StoreProfileAsync(host);

        var page = RenderGood(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("2|2", $"{page.FindAll(ChartSelector).Count}|{fake.GoodQueries.Count}", "Both charts should be drawn from one read each"), PageTestHost.WaitBound);

        var queriesBefore = fake.GoodQueries.Count;
        var before = ChartsOf(page);
        var rendersBefore = page.RenderCount;

        // Act
        await host.StoreIconAsync(IconReference());

        // Assert
        await page.WaitForStateAsync(() => page.RenderCount > rendersBefore, PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        var after = ChartsOf(page);

        Assert.HasCount(queriesBefore, fake.GoodQueries, "A stored icon should read neither chart");
        Assert.AreSequenceEqual(before.Select(chart => chart.ReadNumber).ToList(), [.. after.Select(chart => chart.ReadNumber)], "Both charts should keep their read numbers");
        Assert.AreSame(before[0].Chart, after[0].Chart, "The chart of the island should not be created again");
        Assert.AreSame(before[1].Chart, after[1].Chart, "The chart of the region should not be created again");
    }

    /// <summary>
    /// Choosing another range in the controls reads both charts again with that range, shows the new range line and
    /// selection, and redraws both charts, without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task GoodTrendRangeChangeRereadsBothChartsWithRange()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var layout = RenderGoodInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(layout), "Both charts should be drawn"), PageTestHost.WaitBound);

        // Act
        await PageTestHost.ChooseAsync(layout, "Period", "Last 7 days");

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.HasCount(4, fake.GoodQueries, "Both charts should be read again"), PageTestHost.WaitBound);
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(layout), "Both charts should be drawn again"), PageTestHost.WaitBound);

        var queries = fake.GoodQueries.Skip(2).Select(query => $"{query.RangeStart.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)} {query.Resolution}").ToList();
        var expected = new[] { "2026-11-06T12:00:00.0000000Z Hours", "2026-11-06T12:00:00.0000000Z Hours" };

        Assert.AreSequenceEqual(expected, queries, "Both reads should ask for the week at hourly resolution");
        Assert.AreEqual("Last 7 days", string.Join('|', PageTestHost.Selected(layout, "Period")), "The new range should be selected");
        Assert.Contains("Last 7 days up to the latest tick", layout.FindAll("p").Select(paragraph => paragraph.TextContent.Trim()).ToList(), "The range line should name the new range");
    }

    /// <summary>
    /// Without an initial choice the frame selects the game-time axis and both charts are drawn on it: their time axis
    /// carries no label.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task GoodTrendDefaultChoiceDrawsGameTimeAxis()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 3)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        // Act
        var layout = RenderGoodInFrame(host);

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoLargerCharts, PointCounts(layout), "Both charts should be drawn"), PageTestHost.WaitBound);

        var axes = layout.FindComponents<TrendChart>().Select(chart => chart.Instance.Axis).ToList();

        Assert.AreEqual("Game time", string.Join('|', PageTestHost.Selected(layout, TimeAxisGroup)), "The game-time axis should be selected");
        Assert.AreSequenceEqual([ChartAxis.GameTime, ChartAxis.GameTime], axes, "Both charts should be given the game-time axis");
        Assert.IsEmpty(layout.FindAll(".mud-charts-xaxis > *").Where(label => label.TextContent.Length > 0).ToList(), "The game-time axis should carry no time label");
    }

    /// <summary>
    /// Choosing only a range from the default choice keeps the game-time axis selected and stores it with the range.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task GoodTrendRangeChoiceKeepsAndStoresGameTime()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var layout = RenderGoodInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(layout), "Both charts should be drawn"), PageTestHost.WaitBound);

        // Act
        await PageTestHost.ChooseAsync(layout, "Period", "Last 7 days");

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.HasCount(2, host.Context.JSInterop.Invocations["censio.storePreference"], "The choice should store both chart cookies"), PageTestHost.WaitBound);

        var stored = host.Context.JSInterop.Invocations["censio.storePreference"].Select(invocation => $"{invocation.Arguments[0]}={invocation.Arguments[1]}").Order().ToList();
        var expected = new[] { $"{UiPreferences.ChartAxisCookieName}=game", $"{UiPreferences.ChartRangeCookieName}=week" };

        Assert.AreEqual("Game time", string.Join('|', PageTestHost.Selected(layout, TimeAxisGroup)), "The game-time axis should stay selected");
        Assert.AreSequenceEqual(expected, stored, "The range choice should store the range and the game-time axis");
    }

    /// <summary>
    /// Choosing the real-time axis redraws both charts from the reads they hold: no chart is read again, the charts stay
    /// drawn and their time axis carries time labels.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task GoodTrendAxisChangeRedrawsWithoutRead()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 3)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var layout = RenderGoodInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoLargerCharts, PointCounts(layout), "Both charts should be drawn"), PageTestHost.WaitBound);

        var callsBefore = fake.CallCount;

        // Act
        await PageTestHost.ChooseAsync(layout, TimeAxisGroup, "Real time");

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.Contains(label => label.TextContent.Contains(':'), layout.FindAll(".mud-charts-xaxis > *"), "The real-time axis should carry time labels"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual(callsBefore, fake.CallCount, "An axis change should read no chart");
        Assert.AreSequenceEqual(_twoLargerCharts, PointCounts(layout), "Both charts should stay drawn");
        Assert.AreEqual("Real time", string.Join('|', PageTestHost.Selected(layout, TimeAxisGroup)), "The new axis should be selected");
    }

    /// <summary>
    /// A range chosen while a chart read runs cancels that read, and the charts show the read of the new range.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task GoodTrendRangeChangeCancelsEarlierRead()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        fake.Hold();

        var layout = RenderGoodInFrame(host);

        await fake.WaitForCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        await PageTestHost.ChooseAsync(layout, "Period", "Last hour");
        await fake.WaitForCallsAsync(2, PageTestHost.WaitBound, TestContext.CancellationToken);

        var cancelledWhileHeld = fake.CancelledCount;

        fake.GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 3);
        fake.Release();

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoLargerCharts, PointCounts(layout), "The charts should show the read of the new range"), PageTestHost.WaitBound);

        Assert.AreEqual(1, cancelledWhileHeld, "The read of the earlier range should have been cancelled");
        Assert.AreEqual("2026-11-13T11:00:00.0000000Z", fake.GoodQueries[^1].RangeStart.UtcDateTime.ToString("O", CultureInfo.InvariantCulture), "The last read should be the one of the last hour");
    }

    /// <summary>
    /// Several quick choices end with the charts of the last one.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task GoodTrendQuickChoicesShowOnlyLast()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        fake.Hold();

        var layout = RenderGoodInFrame(host);

        await fake.WaitForCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        await PageTestHost.ChooseAsync(layout, "Period", "Last hour");
        await PageTestHost.ChooseAsync(layout, "Period", "Last 7 days");
        fake.Release();

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(layout), "Both charts should be drawn"), PageTestHost.WaitBound);

        var lastTwo = fake.GoodQueries.Skip(fake.GoodQueries.Count - 2).Select(query => query.Resolution).ToList();

        Assert.AreEqual("Last 7 days", string.Join('|', PageTestHost.Selected(layout, "Period")), "The last choice should be selected");
        Assert.AreSequenceEqual([HistoryTrendResolution.Hours, HistoryTrendResolution.Hours], lastTwo, "The charts should be read last for the last choice");
        Assert.Contains("Last 7 days up to the latest tick", layout.FindAll("p").Select(paragraph => paragraph.TextContent.Trim()).ToList(), "The range line should name the last choice");
    }

    /// <summary>
    /// After a failed read a choice reads the charts again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task GoodTrendChoiceAfterFailedReadReadsAgain()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2),
                       Failure = new InvalidOperationException("The history is gone")
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var layout = RenderGoodInFrame(host);
        var failed = UiTexts.For(UiLanguage.English).ReadFailed;

        await layout.WaitForAssertionAsync(() => Assert.AreEqual(2, CountOf(PageTestHost.Text(layout), failed), "Both charts should show the reload text"), PageTestHost.WaitBound);

        fake.Failure = null;

        // Act
        await PageTestHost.ChooseAsync(layout, "Period", "Last hour");

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(layout), "Both charts should be drawn after the new read"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A new tick on the week range reads only the newest hour again, from the hour of the last point held, and keeps the
    /// older hours.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task GoodTrendTickOnWeekReadsNewestHourOnly()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = HourlyTrend(10, 11, 12)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var layout = RenderGoodInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoLargerCharts, PointCounts(layout), "Both charts should be drawn"), PageTestHost.WaitBound);
        await PageTestHost.ChooseAsync(layout, "Period", "Last 7 days");
        await layout.WaitForAssertionAsync(() => Assert.HasCount(4, fake.GoodQueries, "The week should be read whole"), PageTestHost.WaitBound);
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoLargerCharts, PointCounts(layout), "Both charts should be drawn for the week"), PageTestHost.WaitBound);

        fake.GoodTrend = HourlyTrend(12);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 120, IslandA(), IslandB()));

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.HasCount(6, fake.GoodQueries, "Both charts should be read again for the new tick"), PageTestHost.WaitBound);
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoLargerCharts, PointCounts(layout), "Both charts should keep their three hours"), PageTestHost.WaitBound);

        var starts = fake.GoodQueries.Select(query => query.RangeStart.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)).ToList();

        Assert.AreEqual("2026-11-06T12:00:00.0000000Z", starts[2], "The choice should read the whole week");
        Assert.AreEqual("2026-11-13T12:00:00.0000000Z", starts[4], "The tick should read from the hour of the last point held for the island chart");
        Assert.AreEqual("2026-11-13T12:00:00.0000000Z", starts[5], "The tick should read from the hour of the last point held for the region chart");
    }

    /// <summary>
    /// A malformed or unknown profile, island or good shows the not-found text without charts or as-of line, and reads no
    /// chart.
    /// </summary>
    /// <param name="profile">The profile segment, <c>own</c> for the stored profile</param>
    /// <param name="session">The session segment</param>
    /// <param name="island">The island segment</param>
    /// <param name="area">The area segment</param>
    /// <param name="good">The good segment</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow("own", "3245", "1", "0", "x7q")]
    [DataRow("own", "3245", "1", "0", "12345678901")]
    [DataRow("own", "3245", "1", "0", "")]
    [DataRow("own", "3245", "9", "0", "1001")]
    [DataRow("own", "9999", "1", "0", "1001")]
    [DataRow("own", "3245", "1", "-1", "1001")]
    [DataRow("own", "x7q", "1", "0", "1001")]
    [DataRow("not-a-profile", "3245", "1", "0", "1001")]
    [DataRow("33333333-3333-4333-8333-333333333333", "3245", "1", "0", "1001")]
    public async Task GoodTrendMalformedOrUnknownAddressShowsNotFound(string profile, string session, string island, string area, string good)
    {
        // Arrange
        var fake = new FakeHistoryTrends();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        // Act
        var page = host.Render<GoodTrend>(UiLanguage.English,
                                          parameters => parameters.Add(component => component.Profile, profile == "own" ? _profile.ToString() : profile)
                                                                  .Add(component => component.Session, session)
                                                                  .Add(component => component.Island, island)
                                                                  .Add(component => component.Area, area)
                                                                  .Add(component => component.Good, good));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(NotFound, PageTestHost.Text(page), "An unknown or malformed address should show the not-found text"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.IsEmpty(page.FindAll("h2"), "A page that is not found should show no chart heading");
        Assert.IsEmpty(page.FindAll(ChartSelector), "A page that is not found should show no chart");
        Assert.DoesNotContain("As of", PageTestHost.Text(page), "A page that is not found should show no as-of line");
        Assert.AreEqual(0, fake.CallCount, "A page that is not found should read no chart");
    }

    /// <summary>
    /// The charts show the loading text while their reads run, the no-values text for a range without a value, the reload
    /// text for a failed read, and a profile without a tick shows the no-data text and no chart, in both languages.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="state">The state: <c>Loading</c>, <c>NoValues</c>, <c>Failed</c> or <c>NoData</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(UiLanguage.English, "Loading")]
    [DataRow(UiLanguage.German, "Loading")]
    [DataRow(UiLanguage.English, "NoValues")]
    [DataRow(UiLanguage.German, "NoValues")]
    [DataRow(UiLanguage.English, "Failed")]
    [DataRow(UiLanguage.German, "Failed")]
    [DataRow(UiLanguage.English, "NoData")]
    [DataRow(UiLanguage.German, "NoData")]
    public async Task GoodTrendStatesShowTexts(UiLanguage language, string state)
    {
        // Arrange
        var fake = new FakeHistoryTrends();
        var texts = UiTexts.For(language);

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        var (expectedText, expectedCount) = await ArrangeStateAsync(host, fake, texts, state);

        // Act
        var page = RenderGood(host, language);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(expectedCount, CountOf(PageTestHost.Text(page), expectedText), $"The page should show '{expectedText}' {expectedCount} time(s) in the state {state}"), PageTestHost.WaitBound);
        Assert.IsEmpty(page.FindAll(ChartSelector), $"No chart should be drawn in the state {state}");
    }

    /// <summary>
    /// After a chart read failed, a notice of the server state reads no chart again and the charts keep the reload text.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task GoodTrendNoticeAfterFailedReadReadsNoMore()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       Failure = new InvalidOperationException("The history is gone")
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var page = RenderGood(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual(2, CountOf(PageTestHost.Text(page), UiTexts.For(UiLanguage.English).ReadFailed), "Both charts should show the reload text"), PageTestHost.WaitBound);

        var callsAfterFailure = fake.CallCount;

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 120, IslandA(), IslandB()));
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(callsAfterFailure, fake.CallCount, "A notice should not read a chart again after a read failed");
        Assert.AreEqual(2, CountOf(PageTestHost.Text(page), UiTexts.For(UiLanguage.English).ReadFailed), "The charts should keep the reload text");
    }

    /// <summary>
    /// A tick of the page's profile stored while the page is open reads and redraws every chart without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task GoodTrendTickOfProfileRedrawsCharts()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var page = RenderGood(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(page), "Both charts should show three lines of two points"), PageTestHost.WaitBound);

        fake.GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd.AddMinutes(2), 3);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 120, IslandA(), IslandB()));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoLargerCharts, PointCounts(page), "Both charts should show the new point"), PageTestHost.WaitBound);
        Assert.AreEqual(4, fake.CallCount, "Each chart should have been read once more");
    }

    /// <summary>
    /// A tick of another profile changes nothing on the page and reads no chart.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task GoodTrendTickOfOtherProfileChangesNothing()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var page = RenderGood(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(page), "Both charts should show three lines of two points"), PageTestHost.WaitBound);

        var markup = await ReadSettledMarkupAsync(page, TestContext.CancellationToken).WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        await host.StoreProfileAsync(_otherProfile, "Other profile");
        await host.StoreTicksAsync(PageTestHost.Tick(_otherProfile, 300, IslandA(), IslandB()));
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(2, fake.CallCount, "No chart should be read for a tick of another profile");
        Assert.AreEqual(markup, page.Markup, "The page should not change");
    }

    /// <summary>
    /// A notice that arrives while the charts are being read causes exactly one more read of each chart.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task GoodTrendNoticeDuringReadReadsOnceMore()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        fake.Hold();

        var page = RenderGood(host, UiLanguage.English);

        await fake.WaitForCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 120, IslandA(), IslandB()));
        fake.Release();

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(4, fake.CallCount, "Each chart should be read once more after the notice"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual(4, fake.CallCount, "The notice should cause one more read of each chart, not more");
        Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(page), "Both charts should be drawn");
    }

    /// <summary>
    /// A theme switch in the frame recolours the charts at once, without a read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    [TestCategory("AC2")]
    public async Task GoodTrendThemeSwitchRedrawsWithoutRead()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var layout = RenderGoodInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(TrendPalette.For(TrendKind.Good, UiTheme.Light), LineColours(layout, 0), "The chart should start in the light palette"), PageTestHost.WaitBound);

        var callsBefore = fake.CallCount;

        // Act
        await layout.Find("button[aria-label='Switch to the dark theme']").ClickAsync(new MouseEventArgs());

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(TrendPalette.For(TrendKind.Good, UiTheme.Dark), LineColours(layout, 0), "The first chart should take the dark palette"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(TrendPalette.For(TrendKind.Good, UiTheme.Dark), LineColours(layout, 1), "The second chart should take the dark palette");
        Assert.AreSequenceEqual([.. TrendPalette.For(TrendKind.Good, UiTheme.Dark), .. TrendPalette.For(TrendKind.Good, UiTheme.Dark)], TrendChartTests.LegendColours(layout.FindAll(".censio-chart-legend .censio-legend-marker")), "The legends of both charts should take the dark palette");
        Assert.AreEqual(callsBefore, fake.CallCount, "A theme switch should read no chart");
    }

    /// <summary>
    /// A language switch in the frame retranslates the headings and the legends of the charts at once, without a read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    [TestCategory("AC2")]
    public async Task GoodTrendLanguageSwitchRedrawsWithoutRead()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var layout = RenderGoodInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_englishHeadings, layout.FindAll("h2").Select(heading => heading.TextContent.Trim()).ToList(), "The charts should start in English"), PageTestHost.WaitBound);

        var callsBefore = fake.CallCount;

        // Act
        await layout.Find("button[aria-label='Language']").ClickAsync(new MouseEventArgs());
        await layout.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == "Deutsch").ClickAsync(new MouseEventArgs());

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_germanHeadings, layout.FindAll("h2").Select(heading => heading.TextContent.Trim()).ToList(), "The headings should be German after the switch"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(_germanLegend, TrendChartTests.LegendNames(layout.Find(".censio-chart-legend")), "The legend should be German after the switch");
        Assert.AreEqual(callsBefore, fake.CallCount, "A language switch should read no chart");
    }

    /// <summary>
    /// A new good in the address of the open page shows the loading text in both charts until the reads of that good end,
    /// not the charts of the good before.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task GoodTrendOtherGoodShowsLoadingUntilItsRead()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var page = RenderGood(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(page), "Both charts should be drawn"), PageTestHost.WaitBound);

        fake.Hold();

        // Act
        page.Render(parameters => parameters.Add(component => component.Good, "1002"));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(2, CountOf(PageTestHost.Text(page), UiTexts.For(UiLanguage.English).Loading), "Both charts should show the loading text while the other good is read"), PageTestHost.WaitBound);
        await fake.WaitForCallsAsync(3, PageTestHost.WaitBound, TestContext.CancellationToken);

        Assert.IsEmpty(page.FindAll(ChartSelector), "The charts of the good before should be gone");

        fake.Release();

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(page), "The charts of the other good should be drawn once read"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A read that ends after the page moved to another good is dropped: only the charts of the new good are shown.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task GoodTrendReadOfGoodLeftBehindIsDropped()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        fake.Hold();

        var page = RenderGood(host, UiLanguage.English);

        await fake.WaitForCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        page.Render(parameters => parameters.Add(component => component.Good, "1002"));

        // Act
        fake.Release();

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(page), "Only the charts of the other good should be drawn"), PageTestHost.WaitBound);
        Assert.AreEqual(1002, fake.GoodQueries[^1].ProductGuid, "The last read should be the one of the other good");
    }

    /// <summary>
    /// Names that hold markup or script are shown as text on the page.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC11")]
    public async Task GoodTrendMarkupInNamesIsText()
    {
        // Arrange
        const string goodName = "<img src=x onerror=alert(1)>";
        const string regionName = "<b>Region</b>";
        const string islandName = "<script>alert(2)</script>Isle";
        const string profileName = "<i onclick=alert(3)>Profile</i>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Good, goodName, goodName, null), PageTestHost.RegionEntry(Session, 900001, regionName, regionName));
        await host.StoreProfileAsync(_profile, profileName);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, islandName, Entry()), PageTestHost.Island(Session, 2, "Isle B", Entry())));

        // Act
        var page = RenderGood(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, page.FindAll(ChartSelector), "Both charts should be drawn"), PageTestHost.WaitBound);

        var line = page.FindAll("p").Single(paragraph => paragraph.QuerySelector("a") is not null);

        Assert.AreEqual(goodName, page.Find("h1").TextContent.Trim(), "The heading should show the good's characters");
        Assert.AreEqual($"{islandName} · {regionName} · {profileName}", WhitespaceRun().Replace(line.TextContent, " ").Trim(), "The line should show the names' characters");
        Assert.IsEmpty(page.FindAll("img, b, i, script, [onerror], [onclick]"), "The page should hold no element a name could bring in");
    }

    /// <summary>
    /// The page and its charts load nothing from another site: every address in them leads to the server's own paths or a
    /// fragment, and the page holds no script, style sheet or frame of its own.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    public async Task GoodTrendLoadsResourcesFromServerOnly()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreProfileAsync(host);

        // Act
        var page = RenderGood(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, page.FindAll(ChartSelector), "Both charts should be drawn"), PageTestHost.WaitBound);

        var addresses = page.FindAll("[src], [href], [xlink\\:href], [action], [srcset], [data]").SelectMany(element => _addressAttributes.Select(name => element.GetAttribute(name))).OfType<string>().ToList();
        var styles = page.FindAll("[style]").Select(element => element.GetAttribute("style")!).Where(style => style.Contains("url(", StringComparison.OrdinalIgnoreCase) || style.Contains("@import", StringComparison.OrdinalIgnoreCase)).ToList();

        Assert.IsNotEmpty(addresses, "The page should link to the island and the region, or the test would prove less");
        Assert.IsEmpty(addresses.Where(address => address.StartsWith('/') == false || address.StartsWith("//", StringComparison.Ordinal)).ToList(), "Every address should lead to the server's own paths");
        Assert.IsEmpty(styles, "No style should load a resource");
        Assert.IsEmpty(page.FindAll("script, link, iframe, object, embed, style, image, use"), "The page should hold no script, style sheet, frame or image of its own");
    }

    /// <summary>
    /// A prerendered page reads no chart: its charts show the loading text until the page is interactive.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC13")]
    public async Task GoodTrendPrerenderReadsNoChart()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        host.Context.SetRendererInfo(new RendererInfo("Static", false));

        // Act
        var page = RenderGood(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.IsNotEmpty(page.FindAll("p a"), "The page should show its links once its view is read"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual(0, fake.CallCount, "A prerendered page should read no chart");
        Assert.AreEqual(2, CountOf(PageTestHost.Text(page), UiTexts.For(UiLanguage.English).Loading), "Both charts should show the loading text");
        Assert.IsEmpty(page.FindAll(ChartSelector), "A prerendered page should draw no chart");
    }

    /// <summary>
    /// A page opened over chart reads that block their calling thread renders the loading text in both charts and handles
    /// other work on its dispatcher while the read is blocked; the charts are drawn once the reads end.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task GoodTrendBlockingReadShowsLoading()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2),
                       BlocksCaller = true
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        fake.Hold();

        IRenderedComponent<GoodTrend> page;

        try
        {
            // Act
            var render = Task.Run(() => RenderGood(host, UiLanguage.English), TestContext.CancellationToken);

            page = await render.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            await fake.WaitForCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await PageTestHost.WaitForDispatcherAsync(page, TestContext.CancellationToken);

            Assert.AreEqual(2, CountOf(PageTestHost.Text(page), UiTexts.For(UiLanguage.English).Loading), "Both charts should show the loading text while the read is blocked");
            Assert.IsEmpty(page.FindAll(ChartSelector), "No chart should be drawn while the read is blocked");
        }
        finally
        {
            fake.Release();
        }

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(page), "Both charts should be drawn once the reads end"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A range chosen while a chart read blocks its thread is taken at once: it is shown as selected, the running read ends
    /// by cancellation, and the charts show the read of the new range.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task GoodTrendRangeChoiceDuringBlockingReadCancelsIt()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2),
                       BlocksCaller = true
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        fake.Hold();

        IRenderedComponent<MainLayout> layout;

        try
        {
            var render = Task.Run(() => RenderGoodInFrame(host), TestContext.CancellationToken);

            layout = await render.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            await fake.WaitForCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            // Act
            var choice = Task.Run(() => PageTestHost.ChooseAsync(layout, "Period", "Last hour"), TestContext.CancellationToken);

            await choice.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await fake.WaitForCancelledAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            Assert.AreEqual(1, fake.CancelledCount, "The read of the earlier range should end by cancellation");
            Assert.AreEqual("Last hour", string.Join('|', PageTestHost.Selected(layout, "Period")), "The new range should be selected while the read is blocked");

            fake.GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 3);
        }
        finally
        {
            fake.Release();
        }

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoLargerCharts, PointCounts(layout), "The charts should show the read of the new range"), PageTestHost.WaitBound);
        Assert.AreEqual("2026-11-13T11:00:00.0000000Z", fake.GoodQueries[^1].RangeStart.UtcDateTime.ToString("O", CultureInfo.InvariantCulture), "The last read should be the one of the last hour");
    }

    /// <summary>
    /// A page is disposed while a chart read blocks its thread: the disposal completes, the read ends by cancellation,
    /// nothing is logged and the next chart read starts.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task GoodTrendDisposedDuringBlockingReadCancelsIt()
    {
        // Arrange
        using var provider = new RecordingLoggerProvider();
        using var factory = LoggerFactory.Create(logging => logging.AddProvider(provider));

        var fake = new FakeHistoryTrends
                   {
                       BlocksCaller = true
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake, trendLogger: factory.CreateLogger<TrendReader>());

        await StoreProfileAsync(host);

        fake.Hold();

        try
        {
            var render = Task.Run(() => RenderGood(host, UiLanguage.English), TestContext.CancellationToken);

            await render.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
            await fake.WaitForCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            // Act
            var disposal = Task.Run(() => host.Context.DisposeComponentsAsync(), TestContext.CancellationToken);

            await disposal.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await fake.WaitForCancelledAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            Assert.AreEqual(1, fake.CancelledCount, "The read of the disposed page should end by cancellation");

            var laterRead = host.StartFiguresReadAsync(_profile, new IslandKey(Session, 1, 0), _pointEnd, TestContext.CancellationToken);

            await fake.WaitForCallsAsync(2, PageTestHost.WaitBound, TestContext.CancellationToken);

            fake.Release();

            var read = await laterRead.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            Assert.IsFalse(read.IsFailed, "The next chart read should give its chart");
            Assert.IsEmpty(provider.Logger.Entries, "A cancelled read should log nothing");
        }
        finally
        {
            fake.Release();
        }
    }

    /// <summary>
    /// An open page moved to another good while a chart read blocks its thread ends that read by cancellation and shows the
    /// charts of the other good.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task GoodTrendMoveDuringBlockingReadShowsOtherGood()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2),
                       BlocksCaller = true
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        fake.Hold();

        IRenderedComponent<GoodTrend> page;

        try
        {
            var render = Task.Run(() => RenderGood(host, UiLanguage.English), TestContext.CancellationToken);

            page = await render.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            await fake.WaitForCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            // Act
            var move = Task.Run(() => page.Render(parameters => parameters.Add(component => component.Good, "1002")), TestContext.CancellationToken);

            await move.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await fake.WaitForCancelledAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            Assert.AreEqual(1, fake.CancelledCount, "The read of the good left should end by cancellation");
        }
        finally
        {
            fake.Release();
        }

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(page), "The charts of the other good should be drawn"), PageTestHost.WaitBound);
        Assert.AreEqual(1002, fake.GoodQueries[^1].ProductGuid, "The last read should be the one of the other good");
    }

    /// <summary>
    /// A tick stored while the charts are shown, whose chart read blocks its thread, leaves the drawn charts in place
    /// without the loading text, and the dispatcher handles other work meanwhile.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task GoodTrendTickDuringBlockingReadKeepsCharts()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd, 2),
                       BlocksCaller = true
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreProfileAsync(host);

        var page = RenderGood(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(page), "Both charts should be drawn"), PageTestHost.WaitBound);

        fake.Hold();

        Task tick;

        try
        {
            // Act
            tick = Task.Run(() => host.StoreTicksAsync(PageTestHost.Tick(_profile, 120, IslandA(), IslandB())), TestContext.CancellationToken);

            await fake.WaitForCallsAsync(3, PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await PageTestHost.WaitForDispatcherAsync(page, TestContext.CancellationToken);

            Assert.AreSequenceEqual(_twoSmallCharts, PointCounts(page), "The drawn charts should stay while the read is blocked");
            Assert.DoesNotContain(UiTexts.For(UiLanguage.English).Loading, PageTestHost.Text(page), "Drawn charts should not show the loading text");

            fake.GoodTrend = FakeHistoryTrends.CreateGoodTrend(_pointEnd.AddMinutes(2), 3);
        }
        finally
        {
            fake.Release();
        }

        await tick.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(_twoLargerCharts, PointCounts(page), "Both charts should show the new point once the reads end"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Renders the page of the shown good.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<GoodTrend> RenderGood(PageTestHost host, UiLanguage language)
    {
        return host.Render<GoodTrend>(language,
                                      parameters => parameters.Add(component => component.Profile, _profile.ToString())
                                                              .Add(component => component.Session, Session.ToString())
                                                              .Add(component => component.Island, "1")
                                                              .Add(component => component.Area, "0")
                                                              .Add(component => component.Good, Good.ToString()));
    }

    /// <summary>
    /// Renders the page of the shown good as the body of the frame, which starts in the light theme and English.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>The rendered frame</returns>
    private static IRenderedComponent<MainLayout> RenderGoodInFrame(PageTestHost host)
    {
        return host.Context.Render<MainLayout>(parameters => parameters.AddCascadingValue(UiTheme.Light)
                                                                       .AddCascadingValue(UiLanguage.English)
                                                                       .Add(frame => frame.Body, RenderGoodBody));
    }

    /// <summary>
    /// Renders the page of the shown good.
    /// </summary>
    /// <param name="builder">The render tree builder</param>
    private static void RenderGoodBody(RenderTreeBuilder builder)
    {
        builder.OpenComponent<GoodTrend>(0);
        builder.AddComponentParameter(1, nameof(GoodTrend.Profile), _profile.ToString());
        builder.AddComponentParameter(2, nameof(GoodTrend.Session), Session.ToString());
        builder.AddComponentParameter(3, nameof(GoodTrend.Island), "1");
        builder.AddComponentParameter(4, nameof(GoodTrend.Area), "0");
        builder.AddComponentParameter(5, nameof(GoodTrend.Good), Good.ToString());
        builder.CloseComponent();
    }

    /// <summary>
    /// Gives an icon reference: 64 lowercase hex characters.
    /// </summary>
    /// <returns>The reference</returns>
    private static string IconReference()
    {
        return new string('a', 64);
    }

    /// <summary>
    /// Gives the read number and the component of each shown chart, the island's first.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The read numbers and chart components</returns>
    private static List<(int ReadNumber, MudBlazor.MudChart<double> Chart)> ChartsOf(IRenderedComponent<GoodTrend> page)
    {
        var numbers = page.FindComponents<TrendChart>().Select(chart => chart.Instance.ReadNumber).ToList();
        var charts = page.FindComponents<MudBlazor.MudChart<double>>().Select(chart => chart.Instance).ToList();

        return [.. numbers.Select((number, index) => (number, charts[index]))];
    }

    /// <summary>
    /// Creates the entry of the shown good.
    /// </summary>
    /// <returns>The entry</returns>
    private static ContractTickEntry Entry()
    {
        return PageTestHost.Entry(Good, 1.5f, 2.5f, -1f, 3, 90f);
    }

    /// <summary>
    /// Creates the shown island.
    /// </summary>
    /// <returns>The island</returns>
    private static ContractTickIsland IslandA()
    {
        return PageTestHost.Island(Session, 1, "Isle A", Entry());
    }

    /// <summary>
    /// Creates the other island of the region.
    /// </summary>
    /// <returns>The island</returns>
    private static ContractTickIsland IslandB()
    {
        return PageTestHost.Island(Session, 2, "Isle B", Entry());
    }

    /// <summary>
    /// Counts the hover points of each drawn chart.
    /// </summary>
    /// <param name="component">The rendered page or frame</param>
    /// <returns>The counts, one per chart</returns>
    private static List<int> PointCounts(IRenderedComponent<GoodTrend> component)
    {
        return [.. component.FindAll(ChartSelector).Select(chart => chart.QuerySelectorAll("circle").Length)];
    }

    /// <summary>
    /// Counts the hover points of each drawn chart of the frame.
    /// </summary>
    /// <param name="component">The rendered frame</param>
    /// <returns>The counts, one per chart</returns>
    private static List<int> PointCounts(IRenderedComponent<MainLayout> component)
    {
        return [.. component.FindAll(ChartSelector).Select(chart => chart.QuerySelectorAll("circle").Length)];
    }

    /// <summary>
    /// Creates a good trend of hourly points.
    /// </summary>
    /// <param name="hours">The hours of the day of the tests</param>
    /// <returns>The trend</returns>
    private static HistoryTrend<HistoryGoodPoint> HourlyTrend(params int[] hours)
    {
        return new HistoryTrend<HistoryGoodPoint>
               {
                   Points = [
                                .. hours.Select(hour => new HistoryGoodPoint
                                                        {
                                                            Time = _pointEnd.AddHours(hour - 12),
                                                            IsHourly = true,
                                                            Generation = hour,
                                                            Consumption = 1,
                                                            Delta = 0,
                                                            FirstGameTime = 1_750_000_000 + (hour * 3_600_000),
                                                            GameTime = 1_750_000_000 + (hour * 3_600_000) + 3_000_000
                                                        })
                            ],
                   TotalCount = hours.Length
               };
    }

    /// <summary>
    /// Gives the colours of the lines of a drawn chart in line order.
    /// </summary>
    /// <param name="layout">The rendered frame</param>
    /// <param name="chartIndex">The index of the chart</param>
    /// <returns>The colours</returns>
    private static List<string> LineColours(IRenderedComponent<MainLayout> layout, int chartIndex)
    {
        var charts = layout.FindAll(ChartSelector);

        return chartIndex < charts.Count
                   ? [.. charts[chartIndex].QuerySelectorAll("path.mud-chart-line").Select(line => line.GetAttribute("stroke") ?? string.Empty)]
                   : [];
    }

    /// <summary>
    /// Counts how often a text occurs in another one.
    /// </summary>
    /// <param name="text">The text</param>
    /// <param name="needle">The text to count</param>
    /// <returns>The number of occurrences</returns>
    private static int CountOf(string text, string needle)
    {
        return Regex.Count(text, Regex.Escape(needle));
    }

    /// <summary>
    /// Stores the profile with the shown island and another island of its region in one tick.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>A task that completes when the profile is stored</returns>
    private static async Task StoreProfileAsync(PageTestHost host)
    {
        await host.StoreProfileAsync(_profile, "Test profile");
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, IslandA(), IslandB()));
    }

    /// <summary>
    /// Brings the host into a state and gives the text the charts show in it and how often.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="fake">The fake chart reads</param>
    /// <param name="texts">The texts of the language shown</param>
    /// <param name="state">The state</param>
    /// <returns>The text to expect and its number of occurrences</returns>
    private static async Task<(string Text, int Count)> ArrangeStateAsync(PageTestHost host, FakeHistoryTrends fake, UiTexts texts, string state)
    {
        if (state == "NoData")
        {
            await host.StoreProfileAsync(_profile, "Hello only");

            return (texts.NoData, 1);
        }

        await StoreProfileAsync(host);

        switch (state)
        {
            case "Loading":
                {
                    fake.Hold();

                    return (texts.Loading, 2);
                }

            case "Failed":
                {
                    fake.Failure = new InvalidOperationException("The history is gone");

                    return (texts.ReadFailed, 2);
                }

            default:
                {
                    return (texts.ChartNoValues, 2);
                }
        }
    }

    /// <summary>
    /// Waits until the markup of the page stays the same for a while, so that no render of it is still to come.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="cancellationToken">The cancellation token</param>
    /// <returns>The settled markup</returns>
    private static async Task<string> ReadSettledMarkupAsync(IRenderedComponent<GoodTrend> page, CancellationToken cancellationToken)
    {
        string markup;

        do
        {
            markup = page.Markup;

            await Task.Delay(NegativeWaitMilliseconds, cancellationToken);
        }
        while (markup != page.Markup);

        return markup;
    }

    /// <summary>
    /// Gets the expression of a run of whitespace.
    /// </summary>
    /// <returns>The expression</returns>
    [GeneratedRegex("\\s+")]
    private static partial Regex WhitespaceRun();

    #endregion // Methods
}