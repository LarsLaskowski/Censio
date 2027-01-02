using System.Globalization;
using System.Security.Cryptography;

using AngleSharp.Dom;

using Bunit;
using Bunit.TestDoubles;

using Censio.Contracts;
using Censio.Server.Components;
using Censio.Server.Components.Layout;
using Censio.Server.Components.Pages;
using Censio.Server.Data;
using Censio.Server.Data.Tests;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the goods table of an island, <see cref="IslandDetail" />.
/// </summary>
[TestClass]
public sealed class IslandDetailTests
{
    #region Constants

    /// <summary>
    /// The text of a value without a value.
    /// </summary>
    private const string Dash = "–";

    /// <summary>
    /// The session GUID of the shown island.
    /// </summary>
    private const int Session = 3245;

    /// <summary>
    /// The session GUID of another region.
    /// </summary>
    private const int OtherSession = 6627;

    /// <summary>
    /// The index of the delta cell in a row.
    /// </summary>
    private const int DeltaCell = 4;

    /// <summary>
    /// The index of the trend cell in a row.
    /// </summary>
    private const int TrendCell = 5;

    /// <summary>
    /// The decimals a delta's trend compares at.
    /// </summary>
    private const int DeltaDecimals = 2;

    /// <summary>
    /// The selector of the drawn sparklines.
    /// </summary>
    private const string SparklineSelector = "tbody svg.censio-sparkline";

    /// <summary>
    /// The selector of the drawn charts.
    /// </summary>
    private const string ChartSelector = "svg.mud-chart-line";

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
    /// The receive time of the tick at second 0, the latest tick of most tests.
    /// </summary>
    private static readonly DateTimeOffset _latestTick = new(2026, 11, 13, 12, 0, 0, TimeSpan.Zero);

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="IslandDetailTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public IslandDetailTests(TestContext testContext)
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
    /// The detail shows the island's name as heading and per good the icon, name, production, consumption, delta, trend,
    /// buildings and productivity, in this order and formatted for the shown language; a good with fewer than two points
    /// in the history shows a dash as its trend.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expectedHeaders">The header texts, joined by <c>|</c></param>
    /// <param name="expectedRow">The cell texts of the row, joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English, "|Good|Production|Consumption|Delta|Trend|Buildings|Productivity", "|Good 1001|1,234.50|2.50|+1.25|–|3|87%")]
    [DataRow(UiLanguage.German, "|Ware|Produktion|Verbrauch|Delta|Trend|Gebäude|Produktivität", "|Ware 1001|1.234,50|2,50|+1,25|–|3|87 %")]
    public async Task IslandDetailShowsColumnsInOrder(UiLanguage language, string expectedHeaders, string expectedRow)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1234.5f, 2.5f, 1.25f, 3, 87.4f));

        // Act
        var page = RenderIsland(host, language);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(expectedRow), PageTestHost.Describe(page), "The row should show the entry's values formatted for the language"), PageTestHost.WaitBound);

        Assert.AreEqual("Isle A", page.Find("h1").TextContent.Trim(), "The heading should name the island");
        Assert.AreEqual(expectedHeaders, string.Join('|', PageTestHost.Headers(page)), "The table should have the detail's columns in order");
    }

    /// <summary>
    /// An entry of product GUID 0 is no good: the island's table shows no row for it, so neither <c>Good 0</c> nor
    /// <c>Ware 0</c> appears, in either language.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expectedRow">The cell texts of the only row, joined by <c>|</c></param>
    /// <param name="fallbackName">The fallback name of product GUID 0 in the language</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, "|Good 1001|2.00|1.00|+1.00|–|1|100%", "Good 0")]
    [DataRow(UiLanguage.German, "|Ware 1001|2,00|1,00|+1,00|–|1|100 %", "Ware 0")]
    public async Task IslandDetailZeroProductGuidShowsNoFallbackName(UiLanguage language, string expectedRow, string fallbackName)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(0, 5f, 1f, 4f, 3, 50f), PageTestHost.Entry(1001, 2f, 1f, 1f, 1, 100f));

        // Act
        var page = RenderIsland(host, language);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(expectedRow), PageTestHost.Describe(page), "The table should hold the row of the good only"), PageTestHost.WaitBound);

        Assert.DoesNotContain(fallbackName, page.Find("table").TextContent, "The table should not name product GUID 0");
    }

    /// <summary>
    /// A value the tick holds as no value shows a dash.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task IslandDetailNullValueShowsDash()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, null, null, null, 0, null));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect($"|Good 1001|{Dash}|{Dash}|{Dash}|{Dash}|0|{Dash}"), PageTestHost.Describe(page), "Values without a value should show a dash"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// The delta carries its sign and the palette colour of its sign; zero takes the text colour.
    /// </summary>
    /// <param name="delta">The delta of the entry</param>
    /// <param name="expectedText">The shown delta</param>
    /// <param name="expectedColour">The colour of the delta</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(-0.5f, "-0.50", "error")]
    [DataRow(1.25f, "+1.25", "success")]
    [DataRow(0f, "0.00", "none")]
    public async Task IslandDetailDeltaHasSignAndColour(float delta, string expectedText, string expectedColour)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, delta, 1, 100f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        var cell = page.FindAll("tbody tr td")[DeltaCell];

        Assert.AreEqual(expectedText, cell.TextContent.Trim(), "The delta should carry its sign");
        Assert.AreEqual(expectedColour, PageTestHost.Colour(cell), "The delta should take the colour of its sign");
    }

    /// <summary>
    /// A delta that rounds to zero shows <c>0.00</c> in the text colour.
    /// </summary>
    /// <param name="delta">The delta of the entry</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(-0.004f)]
    [DataRow(0.004f)]
    public async Task IslandDetailTinyDeltaIsNeutralAndNoDeficit(float delta)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, delta, 1, 100f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        var cell = page.FindAll("tbody tr td")[DeltaCell];

        Assert.AreEqual("0.00", cell.TextContent.Trim(), "A delta that rounds to zero should show 0.00");
        Assert.AreEqual("none", PageTestHost.Colour(cell), "A delta that rounds to zero should take the text colour");
    }

    /// <summary>
    /// An island with more than 500 entries shows the first 500 entries of the tick ordered by name, and the line with the
    /// count.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task IslandDetailShowsFirst500EntriesByName()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", [.. Enumerable.Range(1, 501).Select(guid => PageTestHost.Entry(guid, 1f, 1f, 0f, 1, 100f))]);

        var expected = Enumerable.Range(1, 500).Select(guid => string.Create(CultureInfo.InvariantCulture, $"Good {guid}")).Order(StringComparer.OrdinalIgnoreCase).ToList();

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count > 0, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(expected, [.. PageTestHost.Rows(page).Select(cells => cells[1])], "The first 500 entries of the tick should be shown ordered by name");
        Assert.Contains("Showing 500 of 501 goods.", PageTestHost.Text(page), "The page should say how many goods it shows");
    }

    /// <summary>
    /// The island without values in the latest tick shows the no-values text instead of the table.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task IslandDetailIslandWithoutValuesShowsNoValuesText()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 10));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("No values for this island in the latest tick.", PageTestHost.Text(page), "An island without values should show the no-values text"), PageTestHost.WaitBound);
        Assert.IsEmpty(page.FindAll("table"), "An island without values should show no table");
        Assert.AreEqual("Isle A", page.Find("h1").TextContent.Trim(), "The heading should still name the island");
    }

    /// <summary>
    /// The island's overview chart is drawn from the read of its key figures.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task IslandDetailOverviewReadDrawsChart()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(ChartSelector), "The overview chart should be drawn"), PageTestHost.WaitBound);
        Assert.HasCount(1, fake.FiguresQueries, "The overview should be read once");
    }

    /// <summary>
    /// After the overview read failed, the chart shows the reload text, the goods table stays, and a notice of the server
    /// state reads no overview again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task IslandDetailOverviewFailedReadShowsReloadTextAndReadsNoMore()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       Failure = new InvalidOperationException("The history is gone")
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.Contains(UiTexts.For(UiLanguage.English).ReadFailed, PageTestHost.Text(page), "The chart should show the reload text"), PageTestHost.WaitBound);

        var callsAfterFailure = fake.FiguresQueries.Count;

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 120, PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 2f, 1f, 0f, 1, 100f))));
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        // Assert
        Assert.HasCount(callsAfterFailure, fake.FiguresQueries, "A notice should not read the overview again after a read failed");
        Assert.IsEmpty(page.FindAll(ChartSelector), "No chart should be drawn after a failed read");
        Assert.HasCount(1, page.FindAll("table"), "The goods table should still be shown");
    }

    /// <summary>
    /// An overview read that ends after the page moved to another island is dropped: the chart of the new island is shown once.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task IslandDetailOverviewReadOfIslandLeftBehindIsDropped()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f)), PageTestHost.Island(Session, 2, "Isle B", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f))));

        fake.Hold();

        var page = RenderIsland(host, UiLanguage.English);

        await fake.WaitForFiguresCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        page.Render(parameters => parameters.Add(component => component.Island, "2"));

        // Act
        fake.Release();

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(ChartSelector), "Only the chart of the other island should be drawn"), PageTestHost.WaitBound);
        Assert.AreEqual("Isle B", page.Find("h1").TextContent.Trim(), "The page should show the other island");
    }

    /// <summary>
    /// A new tick of the profile reads the overview once more.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task IslandDetailTickReadsOverviewAgain()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(2)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(ChartSelector), "The overview chart should be drawn"), PageTestHost.WaitBound);

        fake.FiguresTrend = CreateFiguresTrend(4);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 120, PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 2f, 1f, 0f, 1, 100f))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, fake.FiguresQueries, "The notice should read the overview once more"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A page opened over chart reads that block their calling thread renders its goods table and the loading text in the
    /// overview and handles other work on its dispatcher while the read is blocked; the chart is drawn once it ends.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task IslandDetailBlockingOverviewReadShowsLoading()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3),
                       BlocksCaller = true
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        fake.Hold();

        IRenderedComponent<IslandDetail> page;

        try
        {
            // Act
            var render = Task.Run(() => RenderIsland(host, UiLanguage.English), TestContext.CancellationToken);

            page = await render.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            await fake.WaitForFiguresCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await PageTestHost.WaitForDispatcherAsync(page, TestContext.CancellationToken);

            Assert.HasCount(1, page.FindAll("tbody tr"), "The goods table should be shown while the read is blocked");
            Assert.Contains(UiTexts.For(UiLanguage.English).Loading, PageTestHost.Text(page), "The overview should show the loading text while the read is blocked");
            Assert.IsEmpty(page.FindAll(ChartSelector), "No chart should be drawn while the read is blocked");
        }
        finally
        {
            fake.Release();
        }

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(ChartSelector), "The overview chart should be drawn once the read ends"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A range chosen while the overview read blocks its thread is taken at once: it is shown as selected, the running read
    /// ends by cancellation, and the chart shows the read of the new range.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task IslandDetailRangeChoiceDuringBlockingReadCancelsIt()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3),
                       BlocksCaller = true
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        fake.Hold();

        IRenderedComponent<MainLayout> layout;

        try
        {
            var render = Task.Run(() => RenderIslandInFrame(host), TestContext.CancellationToken);

            layout = await render.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            await fake.WaitForFiguresCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            // Act
            var choice = Task.Run(() => PageTestHost.ChooseAsync(layout, "Period", "Last hour"), TestContext.CancellationToken);

            await choice.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await fake.WaitForCancelledAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            Assert.AreEqual(1, fake.CancelledCount, "The read of the earlier range should end by cancellation");
            Assert.AreEqual("Last hour", string.Join('|', PageTestHost.Selected(layout, "Period")), "The new range should be selected while the read is blocked");

            fake.FiguresTrend = CreateFiguresTrend(4);
        }
        finally
        {
            fake.Release();
        }

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual([12], [.. layout.FindAll(ChartSelector).Select(chart => chart.QuerySelectorAll("circle").Length)], "The overview should show the read of the new range"), PageTestHost.WaitBound);
        Assert.AreEqual("2026-11-13T11:00:00.0000000Z", fake.FiguresQueries[^1].RangeStart.UtcDateTime.ToString("O", CultureInfo.InvariantCulture), "The last read should be the one of the last hour");
    }

    /// <summary>
    /// A page is disposed while the overview read blocks its thread: the disposal completes, the read ends by cancellation,
    /// nothing is logged and the next chart read starts.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task IslandDetailDisposedDuringBlockingReadCancelsIt()
    {
        // Arrange
        using var provider = new RecordingLoggerProvider();
        using var factory = LoggerFactory.Create(logging => logging.AddProvider(provider));

        var fake = new FakeHistoryTrends
                   {
                       BlocksCaller = true
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake, trendLogger: factory.CreateLogger<TrendReader>());

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        fake.Hold();

        try
        {
            var render = Task.Run(() => RenderIsland(host, UiLanguage.English), TestContext.CancellationToken);

            await render.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
            await fake.WaitForFiguresCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            // Act
            var disposal = Task.Run(() => host.Context.DisposeComponentsAsync(), TestContext.CancellationToken);

            await disposal.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await fake.WaitForCancelledAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

            Assert.AreEqual(1, fake.CancelledCount, "The read of the disposed page should end by cancellation");

            var laterRead = host.StartFiguresReadAsync(_profile, new IslandKey(Session, 1, 0), _latestTick, TestContext.CancellationToken);

            await fake.WaitForFiguresCallsAsync(2, PageTestHost.WaitBound, TestContext.CancellationToken);

            fake.Release();

            var read = await laterRead.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            Assert.IsFalse(read.IsFailed, "The next chart read should give its chart");
            Assert.AreEqual(0, fake.RowTrendCallCount, "The disposed page should read no row trends");
            Assert.IsEmpty(provider.Logger.Entries, "A cancelled read should log nothing");
        }
        finally
        {
            fake.Release();
        }
    }

    /// <summary>
    /// A tick stored while the overview chart is shown, whose chart read blocks its thread, leaves the drawn chart in place
    /// without the loading text, and the dispatcher handles other work meanwhile.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task IslandDetailTickDuringBlockingReadKeepsChart()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(2),
                       BlocksCaller = true
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(ChartSelector), "The overview chart should be drawn"), PageTestHost.WaitBound);
        await fake.WaitForRowTrendCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        fake.Hold();

        Task tick;

        try
        {
            // Act
            tick = Task.Run(() => host.StoreTicksAsync(PageTestHost.Tick(_profile, 120, PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 2f, 1f, 0f, 1, 100f)))), TestContext.CancellationToken);

            await fake.WaitForFiguresCallsAsync(2, PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await PageTestHost.WaitForDispatcherAsync(page, TestContext.CancellationToken);

            Assert.HasCount(1, page.FindAll(ChartSelector), "The drawn chart should stay while the read is blocked");
            Assert.DoesNotContain(UiTexts.For(UiLanguage.English).Loading, PageTestHost.Text(page), "A drawn chart should not show the loading text");

            fake.FiguresTrend = CreateFiguresTrend(4);
        }
        finally
        {
            fake.Release();
        }

        await tick.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual([12], [.. page.FindAll(ChartSelector).Select(chart => chart.QuerySelectorAll("circle").Length)], "The chart should show the new read once it ends"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A good shows its icon from the server only when the catalog names one whose PNG is stored; otherwise its icon cell
    /// stays empty.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task IslandDetailIconOnlyWhenStored()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Wood", "Holz", IconReference(1)), PageTestHost.GoodEntry(2, "Clay", "Lehm", IconReference(2)));
        await host.StoreIconAsync(IconReference(1));
        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1, 1f, 1f, 0f, 1, 100f), PageTestHost.Entry(2, 1f, 1f, 0f, 1, 100f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 2, PageTestHost.WaitBound);

        var rows = page.FindAll("tbody tr");

        Assert.AreSequenceEqual(PageTestHost.Expect("|Clay", "|Wood"), [.. PageTestHost.Rows(page).Select(cells => string.Join('|', cells.Take(2)))], "The goods should be named from the catalog and ordered by name");
        Assert.IsEmpty(rows[0].QuerySelectorAll("img"), "A good whose icon is not stored should show no icon");
        Assert.AreEqual($"/icons/{IconReference(1)}", rows[1].QuerySelector("td img")?.GetAttribute("src"), "A good whose icon is stored should show it from the server");
        Assert.AreEqual(string.Empty, rows[1].QuerySelector("td img")?.GetAttribute("alt"), "The icon should carry an empty alternative text");
    }

    /// <summary>
    /// A language switch in the frame changes the shown good names at once, without a navigation.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task IslandDetailLanguageSwitchChangesNames()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Wood", "Holz", null));
        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1, 1f, 1f, 0f, 1, 100f));

        var layout = host.Context.Render<MainLayout>(parameters => parameters.AddCascadingValue(UiTheme.Light)
                                                                             .AddCascadingValue(UiLanguage.English)
                                                                             .Add(frame => frame.Body, RenderIslandBody));

        await layout.WaitForAssertionAsync(() => Assert.AreEqual("Wood", GoodNames(layout).FirstOrDefault(), "The good should be named in English first"), PageTestHost.WaitBound);

        // Act
        await layout.Find("button[aria-label='Language']").ClickAsync(new MouseEventArgs());
        await layout.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == "Deutsch").ClickAsync(new MouseEventArgs());

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Holz"), GoodNames(layout), "The good should be named in German after the switch"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An island name with markup shows its characters in the heading, not markup.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task IslandDetailNameWithMarkupShowsCharacters()
    {
        // Arrange
        const string name = "<b>Bold</b> & <script>alert(1)</script>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, name, PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        Assert.AreEqual(name, page.Find("h1").TextContent.Trim(), "The heading should show the island name's characters");
        Assert.IsEmpty(page.FindAll("h1 b, h1 script"), "The heading should not render the island name as markup");
    }

    /// <summary>
    /// An island the profile's view lacks, or a malformed island address, shows the not-found text under the regions
    /// heading and title, without a table and without the as-of line.
    /// </summary>
    /// <param name="session">The session segment of the address</param>
    /// <param name="island">The island segment of the address</param>
    /// <param name="area">The area segment of the address</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow("3245", "9", "0")]
    [DataRow("9999", "1", "0")]
    [DataRow("3245", "1", "1")]
    [DataRow("x7q", "1", "0")]
    [DataRow("3245", "256", "0")]
    [DataRow("3245", "1", "-1")]
    public async Task IslandDetailUnknownOrMalformedIslandShowsNotFound(string session, string island, string area)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        var head = host.Context.Render<HeadOutlet>();

        // Act
        var page = RenderIsland(host, session, island, area);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("Not found.", PageTestHost.Text(page), "An unknown or malformed island should show the not-found text"), PageTestHost.WaitBound);

        Assert.AreEqual("Regions", page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.AreEqual("Censio – Regions", head.Find("title").TextContent, "The page title should be the regions title");
        Assert.IsEmpty(page.FindAll("table"), "An unknown or malformed island should show no table");
        Assert.DoesNotContain("As of", PageTestHost.Text(page), "A page that is not found should show no as-of line");
    }

    /// <summary>
    /// The detail of a profile that only said hello shows the no-data text under the regions heading in the shown language.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expectedHeading">The regions heading of the language</param>
    /// <param name="expectedText">The no-data text of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(UiLanguage.English, "Regions", "No data yet. The pages fill once the Companion sends data.")]
    [DataRow(UiLanguage.German, "Regionen", "Noch keine Daten. Die Seiten füllen sich, sobald der Companion Daten sendet.")]
    public async Task IslandDetailProfileWithoutTickShowsNoDataText(UiLanguage language, string expectedHeading, string expectedText)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreProfileAsync(_profile, "Hello only");

        // Act
        var page = RenderIsland(host, language);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expectedText, PageTestHost.Text(page), "A profile without a tick should show the no-data text"), PageTestHost.WaitBound);

        Assert.AreEqual(expectedHeading, page.Find("h1").TextContent.Trim(), "The heading should be the regions heading while no island is shown");
        Assert.IsEmpty(page.FindAll("table"), "A profile without a tick should show no table");
    }

    /// <summary>
    /// A new island in the address of the open page shows that island's goods under its name.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task IslandDetailAddressOfOtherIslandShowsItsGoods()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, "Isle B", PageTestHost.Entry(1002, 2f, 1f, 1f, 4, 100f))));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        // Act
        page.Render(parameters => parameters.Add(detail => detail.Island, "2"));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Isle B", page.Find("h1").TextContent.Trim(), "The heading should name the island of the new address"), PageTestHost.WaitBound);
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect($"|Good 1002|2.00|1.00|+1.00|{Dash}|4|100%"), PageTestHost.Describe(page), "The page should show the goods of the island of the new address"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An icon stored while the detail is open appears in the good's icon cell without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task IslandDetailStoredIconAppearsLive()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Wood", "Holz", IconReference(1)));
        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1, 1f, 1f, 0f, 1, 100f));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("tbody img"), "The good should show no icon before its PNG is stored");

        // Act
        await host.StoreIconAsync(IconReference(1));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"/icons/{IconReference(1)}", page.Find("tbody td img").GetAttribute("src"), "The stored icon should appear without a reload"), PageTestHost.WaitBound);
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// A stored icon shows in its row without a reload, reads neither the overview chart nor the row trends, and keeps the
    /// overview chart's read number and its chart component.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task IslandDetailStoredIconReadsNoTrendsAndKeepsChart()
    {
        // Arrange
        var fake = CreateReadyFake();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Wood", "Holz", IconReference(1)));
        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1, 1f, 1f, 3f, 1, 100f));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("1|1|1", $"{page.FindAll(SparklineSelector).Count}|{page.FindAll(ChartSelector).Count}|{fake.FiguresQueries.Count}", "The sparkline and the overview chart should be drawn from one read each"), PageTestHost.WaitBound);

        var figuresBefore = fake.FiguresQueries.Count;
        var rowsBefore = fake.RowTrendCallCount;
        var before = ChartOf(page);

        // Act
        await host.StoreIconAsync(IconReference(1));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"/icons/{IconReference(1)}", page.Find("tbody td img").GetAttribute("src"), "The stored icon should appear without a reload"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        var after = ChartOf(page);

        Assert.HasCount(figuresBefore, fake.FiguresQueries, "A stored icon should not read the overview chart");
        Assert.AreEqual(rowsBefore, fake.RowTrendCallCount, "A stored icon should not read the row trends");
        Assert.AreEqual(before.ReadNumber, after.ReadNumber, "The overview chart should keep its read number");
        Assert.AreSame(before.Chart, after.Chart, "The overview chart component should not be created again");
    }

    /// <summary>
    /// A catalog stored while the read of an icon notice runs still reads the overview chart and the row trends once that
    /// read ends: the pending read keeps the details of the notice that arrived during the read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task IslandDetailCatalogDuringIconReadReadsTrends()
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        var fake = CreateReadyFake();
        var state = CreateState(CreateTick(0));

        source.Hold(state);
        source.Store(_profile, StoredRead(state));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source, trends: fake);

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("1|1", $"{page.FindAll(SparklineSelector).Count}|{fake.FiguresQueries.Count}", "The page should be shown from the held state with one read of the details"), PageTestHost.WaitBound);

        source.EvictOnCheck(_profile);

        await host.StoreIconAsync(IconReference(1));
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Wood", "Holz", null));
        source.ReleaseReads();

        // Assert
        await fake.WaitForFiguresCallsAsync(2, PageTestHost.WaitBound, TestContext.CancellationToken);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.HasCount(2, fake.FiguresQueries, "The notice during the read should read the overview chart once after the read");
        Assert.HasCount(2, source.Reads, "The icon notice's read and one pending read should read the state");
    }

    /// <summary>
    /// An icon notice whose read shows a later latest tick than the one shown before reads the overview chart and the row
    /// trends, as any notice does.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task IslandDetailIconNoticeWithNewTickReadsTrends()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        var fake = CreateReadyFake();

        source.Hold(CreateState(CreateTick(0)));
        source.Store(_profile, StoredRead(CreateState(CreateTick(120))));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source, trends: fake);

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("1|1", $"{page.FindAll(SparklineSelector).Count}|{fake.RowTrendCallCount}", "The page should be shown from the held state with one read of the trends"), PageTestHost.WaitBound);

        source.EvictOnCheck(_profile);

        // Act
        await host.StoreIconAsync(IconReference(1));

        // Assert
        await fake.WaitForFiguresCallsAsync(2, PageTestHost.WaitBound, TestContext.CancellationToken);
        await fake.WaitForRowTrendCallsAsync(2, PageTestHost.WaitBound, TestContext.CancellationToken);

        Assert.HasCount(2, fake.FiguresQueries, "The new latest tick should read the overview chart once more");
        Assert.AreEqual(_latestTick.AddMinutes(2).AddTicks(1), fake.GoodsQueries[1].RangeEnd, "The trends should be read up to the new latest tick");
    }

    /// <summary>
    /// An icon notice that shows a view after none was shown reads the overview chart and the row trends.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task IslandDetailIconNoticeAfterNoViewReadsTrends()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        var fake = CreateReadyFake();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source, trends: fake);

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, source.Reads, "The unknown profile should be read once"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual(0, fake.CallCount, "A page without a view should read no trends");

        source.Store(_profile, StoredRead(CreateState(CreateTick(0))));

        // Act
        await host.StoreIconAsync(IconReference(1));

        // Assert
        await fake.WaitForFiguresCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(SparklineSelector), "The page should show the sparkline of its first view"), PageTestHost.WaitBound);

        Assert.HasCount(1, fake.FiguresQueries, "The first view should read the overview chart once");
        Assert.AreEqual(1, fake.RowTrendCallCount, "The first view should read the trends once");
    }

    /// <summary>
    /// A stored catalog still reads the overview chart again and gives it a new read number.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task IslandDetailStoredCatalogReadsOverviewAgain()
    {
        // Arrange
        var fake = CreateReadyFake();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Wood", "Holz", null));
        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1, 1f, 1f, 3f, 1, 100f));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("1|1", $"{page.FindAll(ChartSelector).Count}|{fake.FiguresQueries.Count}", "The overview chart should be drawn from one read"), PageTestHost.WaitBound);

        var numberBefore = ChartOf(page).ReadNumber;

        // Act
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Timber", "Holz", null));

        // Assert
        await fake.WaitForFiguresCallsAsync(2, PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.AreNotEqual(numberBefore, ChartOf(page).ReadNumber, "The overview chart should get a new read number"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Every good name in the goods table links to the good's page on the island.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task IslandDetailGoodNameLinksToGoodPage()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f), PageTestHost.Entry(-7, 2f, 1f, 0f, 1, 100f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 2, PageTestHost.WaitBound);

        var links = page.FindAll("tbody tr").Select(row => row.QuerySelectorAll("td")[1].QuerySelector("a")).ToList();
        var island = new IslandKey(Session, 1, 0);

        Assert.AreSequenceEqual(PageTestHost.Expect("Good -7", "Good 1001"), [.. links.Select(link => link?.TextContent.Trim() ?? string.Empty)], "Each good name should be a link, ordered by name");
        Assert.AreSequenceEqual(PageTestHost.Expect(PageAddress.GoodLink(_profile, island, -7), PageAddress.GoodLink(_profile, island, 1001)), [.. links.Select(link => link?.GetAttribute("href") ?? string.Empty)], "Each link should lead to the good's page on the island");
    }

    /// <summary>
    /// Choosing another range in the controls under the overview heading reads the overview again with that range and
    /// shows the new range line.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task IslandDetailRangeChangeRereadsOverview()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        var layout = RenderIslandInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.HasCount(1, layout.FindAll(ChartSelector), "The overview chart should be drawn"), PageTestHost.WaitBound);

        // Act
        await PageTestHost.ChooseAsync(layout, "Period", "Last hour");

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.HasCount(2, fake.FiguresQueries, "The overview should be read again"), PageTestHost.WaitBound);
        await layout.WaitForAssertionAsync(() => Assert.HasCount(1, layout.FindAll(ChartSelector), "The overview chart should be drawn again"), PageTestHost.WaitBound);

        Assert.AreEqual("2026-11-13T11:00:00.0000000Z", fake.FiguresQueries[1].RangeStart.UtcDateTime.ToString("O", CultureInfo.InvariantCulture), "The read should start an hour before the latest tick");
        Assert.AreEqual(HistoryTrendResolution.Points, fake.FiguresQueries[1].Resolution, "The hour should be read tick by tick");
        Assert.Contains("Last hour up to the latest tick", layout.FindAll("p").Select(paragraph => paragraph.TextContent.Trim()).ToList(), "The range line should name the new range");
    }

    /// <summary>
    /// Without an initial choice the frame selects the game-time axis and the overview chart is drawn on it: its time
    /// axis carries no label.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task IslandDetailDefaultChoiceDrawsGameTimeAxis()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        // Act
        var layout = RenderIslandInFrame(host);

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual([9], [.. layout.FindAll(ChartSelector).Select(chart => chart.QuerySelectorAll("circle").Length)], "The overview chart should be drawn with its three points per line"), PageTestHost.WaitBound);

        var axes = layout.FindComponents<TrendChart>().Select(chart => chart.Instance.Axis).ToList();

        Assert.AreEqual("Game time", string.Join('|', PageTestHost.Selected(layout, TimeAxisGroup)), "The game-time axis should be selected");
        Assert.AreSequenceEqual([ChartAxis.GameTime], axes, "The overview chart should be given the game-time axis");
        Assert.IsEmpty(layout.FindAll(".mud-charts-xaxis > *").Where(label => label.TextContent.Length > 0).ToList(), "The game-time axis should carry no time label");
    }

    /// <summary>
    /// Choosing the real-time axis redraws the overview from the read it holds: nothing is read again and the time axis
    /// carries time labels.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task IslandDetailAxisChangeRedrawsWithoutRead()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        var layout = RenderIslandInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.HasCount(1, layout.FindAll(ChartSelector), "The overview chart should be drawn"), PageTestHost.WaitBound);

        var callsBefore = fake.FiguresQueries.Count;

        // Act
        await PageTestHost.ChooseAsync(layout, TimeAxisGroup, "Real time");

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.Contains(label => label.TextContent.Contains(':'), layout.FindAll(".mud-charts-xaxis > *"), "The real-time axis should carry time labels"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.HasCount(callsBefore, fake.FiguresQueries, "An axis change should read nothing");
        Assert.HasCount(1, layout.FindAll(ChartSelector), "The overview chart should stay drawn");
    }

    /// <summary>
    /// Each shown good gets the sparkline of its delta at each point of the window of the latest tick and the arrow of its
    /// direction; the one read asks for the shown goods of the island over the fixed four hours, at most 240 points.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task IslandDetailTrendColumnDrawsEachShownGood()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3),
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3],
                                                         [1002] = [3, 2, 1]
                                                     })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f), PageTestHost.Entry(1002, 1f, 1f, 1f, 1, 100f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, page.FindAll(SparklineSelector), "Each shown good should get a sparkline"), PageTestHost.WaitBound);

        var query = fake.GoodsQueries[0];

        Assert.AreSequenceEqual(PageTestHost.Expect(ExpectedPath(1, 2, 3), ExpectedPath(3, 2, 1)), Paths(page), "Each good's sparkline should be its delta at each point of the window");
        Assert.AreSequenceEqual(PageTestHost.Expect("Rising", "Falling"), ArrowNames(page), "Each good's arrow should follow its delta");
        Assert.AreEqual("Last 4 hours up to the latest tick", page.FindAll("thead th")[TrendCell].GetAttribute("title"), "The trend heading should name the window as its tooltip");
        Assert.HasCount(1, fake.GoodsQueries, "The trends of the table should be one read");
        Assert.AreEqual(_profile, query.ProfileId, "The read should be of the page's profile");
        Assert.AreEqual(new HistoryIslandKey(Session, 1, 0), query.Island, "The read should be of the page's island");
        Assert.AreSequenceEqual(Goods(1001, 1002), [.. query.ProductGuids.Order()], "The read should ask for the shown goods");
        Assert.AreEqual("2026-11-13T08:00:00.0000000Z", query.RangeStart.UtcDateTime.ToString("O", CultureInfo.InvariantCulture), "The window should start at the hour four hours before the latest tick");
        Assert.AreEqual(_latestTick.AddTicks(1), query.RangeEnd, "The window should end just after the latest tick");
        Assert.AreEqual(TrendRange.SparklineMaxPoints, query.MaxPoints, "The read should ask for the newest 240 points at most");
    }

    /// <summary>
    /// A good the island carries twice gets its sparkline in the row of its first entry; the other row shows a dash, and the
    /// read asks for the good once.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task IslandDetailSecondRowOfRepeatedGoodShowsDash()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3]
                                                     })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f), PageTestHost.Entry(1001, 5f, 1f, -1f, 1, 100f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(SparklineSelector), "Only one row of the good should get a sparkline"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect("|Good 1001|1.00|1.00|+3.00|↑|1|100%", $"|Good 1001|5.00|1.00|-1.00|{Dash}|1|100%"), PageTestHost.Describe(page), "The row of the first entry should get the trend and the other row a dash");
        Assert.AreSequenceEqual(Goods(1001), [.. fake.GoodsQueries[0].ProductGuids], "The read should ask for the good once");
    }

    /// <summary>
    /// An island with more than 500 entries reads the trends of the 500 shown goods only.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task IslandDetailReadsTrendsOfShownRowsOnly()
    {
        // Arrange
        var fake = new FakeHistoryTrends();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", [.. Enumerable.Range(1, 501).Select(guid => PageTestHost.Entry(guid, 1f, 1f, 0f, 1, 100f))]);

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await fake.WaitForRowTrendCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        Assert.AreSequenceEqual(Enumerable.Range(1, 500).ToList(), [.. fake.GoodsQueries[0].ProductGuids.Order()], "The read should ask for the shown goods only");
        Assert.HasCount(500, page.FindAll("tbody tr"), "The table should show 500 goods");
    }

    /// <summary>
    /// The trend cells stay empty while the trends are not read yet, and on a prerendered page, which reads none.
    /// </summary>
    /// <param name="rendererName">The name of the renderer</param>
    /// <param name="isInteractive">Whether the renderer is interactive</param>
    /// <param name="expectedReads">The trend reads expected</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow("Server", true, 1)]
    [DataRow("Static", false, 0)]
    public async Task IslandDetailTrendCellsEmptyBeforeReadAndWhenPrerendered(string rendererName, bool isInteractive, int expectedReads)
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3]
                                                     })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f));

        fake.HoldRowTrends();
        host.Context.SetRendererInfo(new RendererInfo(rendererName, isInteractive));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);
        await fake.WaitForRowTrendCallsAsync(expectedReads, PageTestHost.WaitBound, TestContext.CancellationToken);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual("Trend", PageTestHost.Headers(page)[TrendCell], "The table should have the trend column");
        Assert.AreSequenceEqual(PageTestHost.Expect(string.Empty), TrendTexts(page), "The trend cell should be empty before the trends are read");
        Assert.IsEmpty(page.FindAll(SparklineSelector), "No sparkline should be drawn before the trends are read");
        Assert.AreEqual(expectedReads, fake.RowTrendCallCount, "Only an interactive page should read the trends");
    }

    /// <summary>
    /// A failed trend read shows a dash in every trend cell and the line of the failure under the table, logs the charts'
    /// warning once, and leaves the overview chart drawn.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [TestCategory("AC7")]
    public async Task IslandDetailFailedTrendReadShowsDashAndLine()
    {
        // Arrange
        using var provider = new RecordingLoggerProvider();
        using var factory = LoggerFactory.Create(logging => logging.AddProvider(provider));

        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3),
                       GoodsFailure = new InvalidOperationException("The history is gone")
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake, trendLogger: factory.CreateLogger<TrendReader>());

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f), PageTestHost.Entry(1002, 1f, 1f, 1f, 1, 100f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(Dash, Dash), TrendTexts(page), "Every trend cell should show a dash after a failed read"), PageTestHost.WaitBound);

        Assert.Contains("The trends cannot be read right now. Reload the page to try again.", page.FindAll("p").Select(paragraph => paragraph.TextContent.Trim()).ToList(), "The line of the failure should show under the table");
        Assert.HasCount(1, provider.Logger.Entries, "The failed read should log once");
        Assert.AreEqual("A chart could not be read from the database.", provider.Logger.Entries[0].Message, "The failed read should log the charts' warning");
        Assert.HasCount(1, page.FindAll(ChartSelector), "The overview chart should still be drawn");
    }

    /// <summary>
    /// A trend read cancelled by an address change shows and logs nothing: the read of the new island starts, the page
    /// shows no failure and the log stays empty.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task IslandDetailCancelledTrendReadShowsAndLogsNothing()
    {
        // Arrange
        using var provider = new RecordingLoggerProvider();
        using var factory = LoggerFactory.Create(logging => logging.AddProvider(provider));

        var fake = new FakeHistoryTrends
                   {
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3],
                                                         [1002] = [3, 2, 1]
                                                     })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake, trendLogger: factory.CreateLogger<TrendReader>());

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, "Isle B", PageTestHost.Entry(1002, 1f, 1f, 0f, 1, 100f))));

        fake.HoldRowTrends();

        var page = RenderIsland(host, UiLanguage.English);

        await fake.WaitForRowTrendCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        page.Render(parameters => parameters.Add(component => component.Island, "2"));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(1, fake.CancelledCount, "The address change should cancel the trend read of the earlier island"), PageTestHost.WaitBound);
        await fake.WaitForRowTrendCallsAsync(2, PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Isle B", page.Find("h1").TextContent.Trim(), "The page should show the other island"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(Goods(1002), [.. fake.GoodsQueries[1].ProductGuids], "The new read should ask for the goods of the new island");
        Assert.AreSequenceEqual(PageTestHost.Expect(string.Empty), TrendTexts(page), "The cancelled read should show nothing in the new island's trend cell");
        Assert.DoesNotContain("The trends cannot be read right now. Reload the page to try again.", PageTestHost.Text(page), "A cancelled read should show no failure");
        Assert.IsEmpty(provider.Logger.Entries, "A cancelled read should log nothing");
    }

    /// <summary>
    /// A stored tick of the page's profile reads the trends again, from the held read, and the arrow follows the new point
    /// without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task IslandDetailStoredTickRereadsTrends()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3]
                                                     })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Rising"), ArrowNames(page), "The arrow should rise first"), PageTestHost.WaitBound);

        fake.GoodsTrend = new HistoryTrend<HistoryGoodsPoint>
                          {
                              Points = [
                                           new HistoryGoodsPoint
                                           {
                                               Time = _latestTick.AddMinutes(2),
                                               IsHourly = false,
                                               Deltas = new Dictionary<int, double>
                                                        {
                                                            [1001] = -5
                                                        }
                                           }
                                       ],
                              TotalCount = 1
                          };

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 120, PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 1f, 1f, -5f, 1, 100f))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Falling"), ArrowNames(page), "The arrow should follow the new point without a reload"), PageTestHost.WaitBound);

        Assert.HasCount(2, fake.GoodsQueries, "The stored tick should read the trends once more");
        Assert.AreEqual(_latestTick.AddMinutes(2).AddTicks(1), fake.GoodsQueries[1].RangeEnd, "The read should end just after the new latest tick");
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// A range choice after the trends were read reads no trends, and the shown sparklines stay.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task IslandDetailRangeChoiceReadsNoTrends()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3),
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3]
                                                     })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f));

        var layout = RenderIslandInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.HasCount(1, layout.FindAll(SparklineSelector), "The sparkline should be drawn"), PageTestHost.WaitBound);

        // Act
        await PageTestHost.ChooseAsync(layout, "Period", "Last hour");

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.HasCount(2, fake.FiguresQueries, "The overview should be read again"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual(1, fake.RowTrendCallCount, "A range choice should read no trends");
        Assert.AreSequenceEqual(PageTestHost.Expect(ExpectedPath(1, 2, 3)), Paths(layout), "The shown sparkline should stay");
    }

    /// <summary>
    /// A range choice while the trend read runs neither cancels nor repeats it: its answer is shown.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task IslandDetailRangeChoiceDuringTrendReadKeepsIt()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3),
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3]
                                                     })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f));

        fake.HoldRowTrends();

        var layout = RenderIslandInFrame(host);

        await fake.WaitForRowTrendCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        await PageTestHost.ChooseAsync(layout, "Period", "Last hour");

        // Assert
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual(0, fake.CancelledCount, "A range choice should not cancel the running trend read");

        fake.ReleaseRowTrends();

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(ExpectedPath(1, 2, 3)), Paths(layout), "The answer of the running read should be shown"), PageTestHost.WaitBound);
        await layout.WaitForAssertionAsync(() => Assert.HasCount(2, fake.FiguresQueries, "The overview should be read again"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual(1, fake.RowTrendCallCount, "A range choice should not repeat the trend read");
    }

    /// <summary>
    /// A language switch in the frame redraws the arrow's name and the heading's tooltip in the new language without a read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task IslandDetailLanguageSwitchRedrawsTrendsWithoutRead()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3]
                                                     })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f));

        var layout = RenderIslandInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Rising"), ArrowNames(layout), "The arrow should be named in English first"), PageTestHost.WaitBound);

        // Act
        await layout.Find("button[aria-label='Language']").ClickAsync(new MouseEventArgs());
        await layout.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == "Deutsch").ClickAsync(new MouseEventArgs());

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Steigend"), ArrowNames(layout), "The arrow should be named in German after the switch"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual("Letzte 4 Stunden bis zum letzten Tick", layout.FindAll("thead th")[TrendCell].GetAttribute("title"), "The heading's tooltip should be German after the switch");
        Assert.AreSequenceEqual(PageTestHost.Expect(ExpectedPath(1, 2, 3)), Paths(layout), "The sparkline should stay drawn");
        Assert.AreEqual(1, fake.RowTrendCallCount, "A language switch should read no trends");
    }

    /// <summary>
    /// The goods table and the overview chart show while the trend read is held, with empty trend cells.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task IslandDetailTableShowsWhileTrendReadHeld()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        fake.HoldRowTrends();

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await fake.WaitForRowTrendCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("|Good 1001|1.00|1.00|0.00||1|100%"), PageTestHost.Describe(page), "The figures should show while the trend read is held"), PageTestHost.WaitBound);

        Assert.HasCount(1, page.FindAll(ChartSelector), "The overview chart should show while the trend read is held");
    }

    /// <summary>
    /// A stored tick updates the figures of the goods table while the trend read is held.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task IslandDetailStoredTickUpdatesFiguresWhileTrendReadHeld()
    {
        // Arrange
        var fake = new FakeHistoryTrends();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        fake.HoldRowTrends();

        var page = RenderIsland(host, UiLanguage.English);

        await fake.WaitForRowTrendCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 120, PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 2f, 1f, 1f, 1, 100f))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("|Good 1001|2.00|1.00|+1.00||1|100%"), PageTestHost.Describe(page), "The figures of the new tick should show while the trend read is held"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// The trends are read after the overview chart's read, and still read when that read failed.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task IslandDetailTrendsReadAfterOverviewAndDespiteItsFailure()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresFailure = new InvalidOperationException("The history is gone"),
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3]
                                                     })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f));

        fake.Hold();

        var page = RenderIsland(host, UiLanguage.English);

        await fake.WaitForCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        var firstReads = $"{fake.FiguresQueries.Count}|{fake.RowTrendCallCount}";

        // Act
        fake.Release();

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(ExpectedPath(1, 2, 3)), Paths(page), "The trends should be drawn despite the overview's failure"), PageTestHost.WaitBound);

        Assert.AreEqual("1|0", firstReads, "The overview should be read first, before the trends");
        Assert.Contains(UiTexts.For(UiLanguage.English).ReadFailed, PageTestHost.Text(page), "The overview should show its reload text");
        Assert.AreEqual(1, fake.RowTrendCallCount, "The trends should be read once");
    }

    /// <summary>
    /// An island page that shows the no-values text instead of the goods table has no trend cells and reads no trends.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task IslandDetailWithoutValuesReadsNoTrends()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3),
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3]
                                                     })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 10));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(ChartSelector), "The overview chart should be drawn"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.Contains("No values for this island in the latest tick.", PageTestHost.Text(page), "The page should show the no-values text");
        Assert.IsEmpty(TrendCells(page), "A page without values should have no trend cells");
        Assert.AreEqual(0, fake.RowTrendCallCount, "A page without values should read no trends");
    }

    /// <summary>
    /// An overview read that ends normally after the page moved to another island is dropped: it reads no trends of the
    /// island left behind.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task IslandDetailOverviewReadEndingAfterAddressChangeReadsNoTrends()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3),
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3]
                                                     }),
                       IsIgnoringCancellation = true
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     -10,
                                                     PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, "Isle B", PageTestHost.Entry(1002, 1f, 1f, 3f, 1, 100f))),
                                   PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f))));

        fake.Hold();

        var page = RenderIsland(host, UiLanguage.English);

        await fake.WaitForFiguresCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        page.Render(parameters => parameters.Add(component => component.Island, "2"));

        // Act
        fake.Release();

        // Assert
        await fake.WaitForFiguresCallsAsync(2, PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(ChartSelector), "The chart of the other island should be drawn"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual("Isle B", page.Find("h1").TextContent.Trim(), "The page should show the other island");
        Assert.HasCount(2, fake.FiguresQueries, "Each island should read its overview once");
        Assert.AreEqual(0, fake.CancelledCount, "The overview read of the island left behind should end normally");
        Assert.AreEqual(0, fake.RowTrendCallCount, "The overview read of the island left behind should read no trends");
    }

    /// <summary>
    /// An axis choice after the trends were read reads no trends, and the shown sparklines stay.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task IslandDetailAxisChoiceReadsNoTrends()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3),
                       GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                     {
                                                         [1001] = [1, 2, 3]
                                                     })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 3f, 1, 100f));

        var layout = RenderIslandInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.HasCount(1, layout.FindAll(SparklineSelector), "The sparkline should be drawn"), PageTestHost.WaitBound);

        // Act
        await PageTestHost.ChooseAsync(layout, TimeAxisGroup, "Real time");

        // Assert
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual(1, fake.RowTrendCallCount, "An axis choice should read no trends");
        Assert.AreSequenceEqual(PageTestHost.Expect(ExpectedPath(1, 2, 3)), Paths(layout), "The shown sparkline should stay");
    }

    /// <summary>
    /// Below the goods table a section lists the routes that stop at the island, routes with stations in other regions
    /// included, with the columns, order and problem colours of the trade routes page and each name linking to it.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The heading of the section</param>
    /// <param name="headers">The headers of the trade routes page</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(UiLanguage.English, "Trade routes", "Route|Folder|Ships|Lost ships|Major problems|Minor problems|Stations")]
    [DataRow(UiLanguage.German, "Handelsrouten", "Route|Ordner|Schiffe|Verlorene Schiffe|Große Probleme|Kleine Probleme|Stationen")]
    public async Task IslandDetailSectionListsRoutesThatStop(UiLanguage language, string heading, string headers)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile,
                                    _latestTick.AddSeconds(10),
                                    CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [], []), CreateStation(OtherSession, 1, [], [])),
                                    CreateRoute(2, "Broken", 1, CreateStation(OtherSession, 1, [], []), CreateStation(Session, 1, [], [])),
                                    CreateRoute(3, "Elsewhere", 0, CreateStation(Session, 2, [], []), CreateStation(OtherSession, 1, [], [])));

        // Act
        var page = RenderIsland(host, language);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        var section = page.Find("h2#trade-routes");
        var table = page.FindAll("table")[1];
        var order = page.FindAll("table, h2#trade-routes").Select(element => element.LocalName).ToList();

        Assert.AreEqual(heading, section.TextContent.Trim(), "The section should be headed by the routes");
        Assert.AreSequenceEqual(PageTestHost.Expect("table", "h2", "table"), order, "The section should stand below the goods table");
        Assert.AreEqual(headers, string.Join('|', table.QuerySelectorAll("th").Select(cell => cell.TextContent.Trim())), "The list should have the columns of the trade routes page");
        Assert.AreSequenceEqual(PageTestHost.Expect("Broken|F|1|0|1|0|Far → Isle A", "Calm|F|1|0|0|0|Isle A → Far"), DescribeTable(table), "Only the routes that stop at the island should be listed, problems first");
        Assert.AreSequenceEqual(PageTestHost.Expect($"/profiles/{_profile}/trade-routes#route-2", $"/profiles/{_profile}/trade-routes#route-1"), [.. table.QuerySelectorAll("tbody td:first-child a").Select(link => link.GetAttribute("href") ?? string.Empty)], "Each route name should link to the trade routes page");
        Assert.AreEqual("error", PageTestHost.Colour(table.QuerySelectorAll("tbody td")[4]), "A problem count above 0 should show in the error colour");
    }

    /// <summary>
    /// With routes that do not stop at the island, or none at all, the section says so and a good in deficit shows that no
    /// route delivers it.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="hasRoutes">Whether the latest set holds a route elsewhere</param>
    /// <param name="text">The text of the section</param>
    /// <param name="cell">The cell of the good in deficit</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(UiLanguage.English, false, "No trade route stops at this island.", "No route")]
    [DataRow(UiLanguage.German, true, "Keine Handelsroute hält auf dieser Insel.", "Keine Route")]
    public async Task IslandDetailWithoutStoppingRouteShowsText(UiLanguage language, bool hasRoutes, string text, string cell)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), hasRoutes ? [CreateRoute(3, "Elsewhere", 0, CreateStation(Session, 2, [1001], []))] : []);

        // Act
        var page = RenderIsland(host, language);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("h2#trade-routes").Count == 1, PageTestHost.WaitBound);

        Assert.AreEqual(text, page.Find("h2#trade-routes").NextElementSibling?.TextContent.Trim(), "The section should say that no route stops here");
        Assert.HasCount(1, page.FindAll("table"), "Only the goods table should be shown");
        Assert.AreEqual(cell, PageTestHost.Rows(page).Single()[^2], "The good in deficit should show that no route delivers it");
    }

    /// <summary>
    /// Without values for the island in the latest tick, the text stands for the goods table and the section still lists
    /// the routes.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task IslandDetailWithoutValuesShowsSection()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host);
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [], [])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("h2#trade-routes").Count == 1, PageTestHost.WaitBound);

        Assert.Contains(UiTexts.For(UiLanguage.English).NoIslandValues, PageTestHost.Text(page), "The page should say the island has no values");
        Assert.AreSequenceEqual(PageTestHost.Expect("Calm|F|1|0|0|0|Isle A"), DescribeTable(page.Find("table")), "The section should still list the route");
    }

    /// <summary>
    /// The goods table's column of deliveries, the one before the last, names deliveries of goods in deficit only: the cell of a good with a surplus, a delta
    /// that rounds to zero or no delta is empty, and no route shows in the text colour.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task IslandDetailGoodNotInDeficitHasEmptyCell()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host,
                                   PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f),
                                   PageTestHost.Entry(1002, 3f, 1f, 2f, 1, 100f),
                                   PageTestHost.Entry(1003, 1f, 1f, -0.001f, 1, 100f),
                                   PageTestHost.Entry(1004, 1f, 1f, null, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 2, [1002, 1003, 1004], []), CreateStation(Session, 1, [], [1002, 1003, 1004])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        var goods = page.FindAll("table")[0];

        Assert.AreEqual("Delivered by", goods.QuerySelectorAll("th")[^2].TextContent.Trim(), "The deliveries should be the column before the last");
        Assert.AreSequenceEqual(PageTestHost.Expect("No route", string.Empty, string.Empty, string.Empty), [.. goods.QuerySelectorAll("tbody tr").Select(row => row.QuerySelectorAll("td")[^2].TextContent.Trim())], "Only the good in deficit should have a text");
        Assert.AreEqual("none", PageTestHost.Colour(goods.QuerySelector("tbody tr td:nth-last-child(2)")!), "No route should show in the text colour");
    }

    /// <summary>
    /// With stored routes that carry no goods only the column of the deliveries is missing; the section lists the routes.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task IslandDetailRoutesWithoutGoodsHideOnlyColumn()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [], [])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        var goods = page.FindAll("table")[0];

        Assert.AreEqual("|Good|Production|Consumption|Delta|Trend|Buildings|Productivity", string.Join('|', goods.QuerySelectorAll("th").Select(cell => cell.TextContent.Trim())), "Without goods there should be no column of deliveries");
        Assert.HasCount(1, page.FindAll("table")[1].QuerySelectorAll("tbody tr"), "The section should list the route");
    }

    /// <summary>
    /// Without trade routes the page has neither the column of deliveries nor the section.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task IslandDetailWithoutTradeRoutesShowsNoColumnOrSection()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        var goods = page.Find("table");

        Assert.AreEqual("|Good|Production|Consumption|Delta|Trend|Buildings|Productivity", string.Join('|', goods.QuerySelectorAll("th").Select(cell => cell.TextContent.Trim())), "There should be no column of deliveries");
        Assert.IsEmpty(page.FindAll("h2#trade-routes"), "There should be no section of routes");
        Assert.HasCount(1, page.FindAll("table"), "Only the goods table should be shown");
    }

    /// <summary>
    /// A new set of trade routes updates the deliveries and the section without a reload and without reading trends or the
    /// chart.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task IslandDetailTradeRoutesMessageUpdatesWithoutTrendRead()
    {
        // Arrange
        var fake = CreateReadyFake();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "First", 0, CreateStation(Session, 2, [1001], []), CreateStation(Session, 1, [], [1001])));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);
        await page.WaitForAssertionAsync(() => Assert.AreEqual(2, fake.CallCount, "The chart and the trends should be read once"), PageTestHost.WaitBound);

        // Act
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(20), CreateRoute(2, "Second", 0, CreateStation(Session, 2, [1001], []), CreateStation(Session, 1, [], [1001])));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Second|F|1|0|0|0|Far north → Isle A|Good 1001"), DescribeTable(page.FindAll("table")[1]), "The section should show the new set"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.Contains("Second", page.FindAll("table")[0].TextContent, "The delivery should name the new route");
        Assert.AreEqual(2, fake.CallCount, "A trade-routes message should read no trends and no chart");
    }

    /// <summary>
    /// The island list's link to the routes section scrolls to the section once; a later set of routes does not scroll
    /// again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task IslandDetailRoutesLinkScrollsToSectionOnce()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "First", 0, CreateStation(Session, 1, [], [])));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo(PageAddress.IslandRoutesLink(_profile, new IslandKey(Session, 1, 0)));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.scrollToElement"], "The page should scroll once"), PageTestHost.WaitBound);

        // Act
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(20), CreateRoute(2, "Second", 0, CreateStation(Session, 1, [], [])));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("Second", page.FindAll("table")[1].TextContent, "The section should show the new set"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.scrollToElement"], "An update should not scroll");
        Assert.AreEqual("trade-routes", host.Context.JSInterop.Invocations["censio.scrollToElement"][0].Arguments[0], "The page should scroll to the routes section");
    }

    /// <summary>
    /// The island page opened without the section's fragment does not scroll.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task IslandDetailAddressWithoutFragmentDoesNotScroll()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "First", 0, CreateStation(Session, 1, [], [])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("h2#trade-routes").Count == 1, PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.IsEmpty(host.Context.JSInterop.Invocations["censio.scrollToElement"], "The page should not scroll");
    }

    /// <summary>
    /// The page shows the as-of line, the goods table with its note, the trade routes section and then the overview chart
    /// with its controls under its heading.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="routesHeading">The heading of the section</param>
    /// <param name="overviewHeading">The heading of the chart</param>
    /// <param name="rangeLine">The range line of the chart</param>
    /// <param name="isStopping">Whether the route of the latest set stops at the island</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, "Trade routes", "Overview", "Last 24 hours up to the latest tick", true)]
    [DataRow(UiLanguage.English, "Trade routes", "Overview", "Last 24 hours up to the latest tick", false)]
    [DataRow(UiLanguage.German, "Handelsrouten", "Übersicht", "Letzte 24 Stunden bis zum letzten Tick", true)]
    [DataRow(UiLanguage.German, "Handelsrouten", "Übersicht", "Letzte 24 Stunden bis zum letzten Tick", false)]
    public async Task IslandDetailOverviewStandsBelowTableAndTradeRoutes(UiLanguage language, string routesHeading, string overviewHeading, string rangeLine, bool isStopping)
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3),
                       GoodsFailure = new InvalidOperationException("The history is gone")
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, isStopping ? (byte)1 : (byte)2, [], [])));

        var texts = UiTexts.For(language);
        var section = isStopping ? "table" : texts.NoIslandTradeRoutes;
        var expected = PageTestHost.Expect("as-of", "table", texts.TrendsReadFailed, $"h2:{routesHeading}", section, $"h2:{overviewHeading}", "controls", rangeLine, "chart", "legend");

        // Act
        var page = RenderIsland(host, language);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(expected, Outline(page), "The chart should stand below the goods table and the trade routes section"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// The chart's heading has the spacing of the section's heading, and the spacing does not reach the section.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task IslandDetailOverviewHeadingHasSectionSpacing()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [], [])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("h2").Count == 2, PageTestHost.WaitBound);

        var section = page.Find("h2#trade-routes");
        var overview = page.FindAll("h2").Single(heading => heading.TextContent.Trim() == "Overview");
        var spaced = SpacedBy(overview);

        Assert.IsTrue(section.ClassList.Contains("mt-4"), "The section's heading should carry the 16-pixel spacing");
        Assert.IsNotNull(spaced, "The chart's heading should carry the spacing itself or stand in an element that does");
        Assert.IsEmpty(spaced.QuerySelectorAll("h2#trade-routes, table"), "The spacing of the chart should not wrap the section or the goods table");
    }

    /// <summary>
    /// The goods table stands 16 pixels below the as-of line.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task IslandDetailGoodsTableStandsBelowAsOfLine()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", PageTestHost.Entry(1001, 1f, 1f, 0f, 1, 100f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        Assert.IsTrue(page.FindAll(".mud-simple-table")[0].ClassList.Contains("mt-4"), "The goods table should stand 16 pixels below the as-of line");
    }

    /// <summary>
    /// Without trade routes the chart follows the goods table and the line with the count of the shown goods.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task IslandDetailOverviewFollowsTableWithoutTradeRoutes()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreIslandAsync(host, "Isle A", [.. Enumerable.Range(1, 501).Select(guid => PageTestHost.Entry(guid, 1f, 1f, 0f, 1, 100f))]);

        var expected = PageTestHost.Expect("as-of", "table", "Showing 500 of 501 goods.", "h2:Overview", "controls", "Last 24 hours up to the latest tick", "chart", "legend");

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(expected, Outline(page), "The chart should follow the goods table and its note"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Without values for the island the chart follows the no-values text and the trade routes section, where there is one.
    /// </summary>
    /// <param name="hasRoutes">Whether the profile has trade routes</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task IslandDetailOverviewFollowsNoValuesText(bool hasRoutes)
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       FiguresTrend = CreateFiguresTrend(3)
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreNeighboursAsync(host);

        if (hasRoutes)
        {
            await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [], [])));
        }

        List<string> section = hasRoutes ? ["h2:Trade routes", "table"] : [];
        List<string> expected = ["as-of", "No values for this island in the latest tick.", .. section, "h2:Overview", "controls", "Last 24 hours up to the latest tick", "chart", "legend"];

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(expected, Outline(page), "The chart should follow the text in the table's place and the section"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// While the page shows a status text instead of its figures there is no chart.
    /// </summary>
    /// <param name="state">The state of the page</param>
    /// <param name="text">The status text</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow("Loading", "Loading…")]
    [DataRow("NoData", "No data yet. The pages fill once the Companion sends data.")]
    [DataRow("NotFound", "Not found.")]
    [DataRow("Failed", "The data cannot be read right now. Reload the page to try again.")]
    public async Task IslandDetailStatusTextShowsNoOverview(string state, string text)
    {
        // Arrange
        using var source = new FakeProfileStateSource(state == "Loading");

        source.Store(_profile,
                     new ProfileStateRead
                     {
                         State = null,
                         Failure = state == "Failed" ? new InvalidOperationException("The state is gone") : null
                     });

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, state is "Loading" or "Failed" ? source : null);

        await host.StoreProfileAsync(_profile, "Hello only");

        // Act
        var page = RenderIsland(host, state == "NotFound" ? "9999x" : "3245", "1", "0");

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(text, PageTestHost.Text(page), "The page should show the status text"), PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("h2, .censio-chart-controls, .censio-chart, .censio-chart-loading, .censio-chart-legend"), "A page with a status text should show no chart");
    }

    /// <summary>
    /// The address of the trade routes section scrolls to it once, and in every state of the chart no part of the chart
    /// stands above the section.
    /// </summary>
    /// <param name="chartState">The state of the chart</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow("Loading")]
    [DataRow("Drawn")]
    [DataRow("NoValues")]
    [DataRow("Failed")]
    public async Task IslandDetailRoutesLinkScrollsToSectionAboveOverview(string chartState)
    {
        // Arrange
        var fake = new FakeHistoryTrends();
        var texts = UiTexts.For(UiLanguage.English);
        var content = ArrangeChartState(fake, texts, chartState);

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "First", 0, CreateStation(Session, 1, [], [])));
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo(PageAddress.IslandRoutesLink(_profile, new IslandKey(Session, 1, 0)));

        List<string> expected = ["as-of", "table", "h2:Trade routes", "table", "h2:Overview", "controls", "Last 24 hours up to the latest tick", .. content];

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(expected, Outline(page), "No part of the chart should stand above the section"), PageTestHost.WaitBound);
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.scrollToElement"], "The page should scroll once"), PageTestHost.WaitBound);
        Assert.AreEqual("trade-routes", host.Context.JSInterop.Invocations["censio.scrollToElement"][0].Arguments[0], "The page should scroll to the routes section");
    }

    /// <summary>
    /// A source island of a good in deficit is a link to its page in the column of the deliveries.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task IslandDetailDeliverySourceLinksToIsland()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 2, [1001], []), CreateStation(Session, 1, [], [1001])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect($"Far north|{PageTestHost.IslandAddress(_profile, Session, 2)}"), PageTestHost.Links(page.FindAll("table")[0].QuerySelectorAll("tbody td:nth-last-child(2) a[href*='/islands/']")), "The source should link to its island's page");
    }

    /// <summary>
    /// With trade routes that carry goods, and with a set without a route, the goods table ends with the column of the
    /// deliveries and then the one of the destinations.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="hasRoutes">Whether the latest set holds a route with goods</param>
    /// <param name="headers">The last two headers</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, true, "Delivered by|Delivered to")]
    [DataRow(UiLanguage.German, true, "Geliefert von|Geliefert an")]
    [DataRow(UiLanguage.English, false, "Delivered by|Delivered to")]
    [DataRow(UiLanguage.German, false, "Geliefert von|Geliefert an")]
    public async Task IslandDetailDeliveredToIsLastColumn(UiLanguage language, bool hasRoutes, string headers)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), hasRoutes ? [CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [1001], []), CreateStation(Session, 2, [], [1001]))] : []);

        // Act
        var page = RenderIsland(host, language);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("h2#trade-routes").Count == 1, PageTestHost.WaitBound);

        Assert.AreEqual(headers, string.Join('|', page.FindAll("table")[0].QuerySelectorAll("th").TakeLast(2).Select(cell => cell.TextContent.Trim())), "The destinations should follow the deliveries as the last column");
    }

    /// <summary>
    /// A good a route loads here names the route in the column of the destinations whatever its balance; the column of the
    /// deliveries keeps its content.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task IslandDetailDeliveredToFilledForEveryBalance()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host,
                                   PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f),
                                   PageTestHost.Entry(1002, 3f, 1f, 2f, 1, 100f),
                                   PageTestHost.Entry(1003, 1f, 1f, -0.001f, 1, 100f),
                                   PageTestHost.Entry(1004, 1f, 1f, null, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [1001, 1002, 1003, 1004], []), CreateStation(Session, 2, [], [1001, 1002, 1003, 1004])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect("Calm to Far north", "Calm to Far north", "Calm to Far north", "Calm to Far north"), GoodsColumn(page, 1), "Every good loaded here should name the route");
        Assert.AreSequenceEqual(PageTestHost.Expect("No route", string.Empty, string.Empty, string.Empty), GoodsColumn(page, 2), "The column of the deliveries should keep its content");
    }

    /// <summary>
    /// A good listed twice shows the routes that take it away and the routes that deliver it in its first row only.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task IslandDetailDeliveredToOnlyInFirstRowOfGood()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f), PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile,
                                    _latestTick.AddSeconds(10),
                                    CreateRoute(1, "Brings", 0, CreateStation(Session, 2, [1001], []), CreateStation(Session, 1, [], [1001])),
                                    CreateRoute(2, "Takes", 0, CreateStation(Session, 1, [1001], []), CreateStation(OtherSession, 1, [], [1001])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect("Takes to Far", string.Empty), GoodsColumn(page, 1), "Only the first row of the good should name the taking route");
        Assert.AreSequenceEqual(PageTestHost.Expect("Brings from Far north", string.Empty), GoodsColumn(page, 2), "Only the first row of the good should name the delivering route");
    }

    /// <summary>
    /// A good listed in several rows in deficit names the routes that deliver it in the first of them only.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task IslandDetailDeliveredByOnlyInFirstDeficitRowOfGood()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host,
                                   PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f),
                                   PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f),
                                   PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Brings", 0, CreateStation(Session, 2, [1001], []), CreateStation(Session, 1, [], [1001])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect("Brings from Far north", string.Empty, string.Empty), GoodsColumn(page, 2), "Only the first row in deficit should name the delivering route");
    }

    /// <summary>
    /// A good whose first row is not in deficit names the delivering routes in its first row in deficit, and every other
    /// row of the good leaves the cell empty.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task IslandDetailDeliveredBySkipsRowsWithoutDeficit()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host,
                                   PageTestHost.Entry(1001, 3f, 0f, 3f, 1, 100f),
                                   PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f),
                                   PageTestHost.Entry(1001, 2f, 0f, 2f, 1, 100f),
                                   PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Brings", 0, CreateStation(Session, 2, [1001], []), CreateStation(Session, 1, [], [1001])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect(string.Empty, "Brings from Far north", string.Empty, string.Empty), GoodsColumn(page, 2), "The first row in deficit should name the delivering route");
    }

    /// <summary>
    /// A repeated good in deficit that no route delivers says so in its first row in deficit only.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="cell">The text of the first cell</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, "No route")]
    [DataRow(UiLanguage.German, "Keine Route")]
    public async Task IslandDetailRepeatedGoodWithoutRouteShowsTextOnce(UiLanguage language, string cell)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f), PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10));

        // Act
        var page = RenderIsland(host, language);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("h2#trade-routes").Count == 1, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect(cell, string.Empty), GoodsColumn(page, 2), "Only the first row in deficit should say that no route delivers the good");
    }

    /// <summary>
    /// Several repeated goods each name their routes once in each of the two columns, so the links of both columns stay
    /// within the goods the set loads and unloads.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task IslandDetailRepeatedGoodsStayWithinGoodsOfSet()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host,
                                   PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f),
                                   PageTestHost.Entry(1002, 1f, 2f, -1f, 1, 100f),
                                   PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f),
                                   PageTestHost.Entry(1002, 1f, 2f, -1f, 1, 100f),
                                   PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f),
                                   PageTestHost.Entry(1002, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile,
                                    _latestTick.AddSeconds(10),
                                    CreateRoute(1, "Brings", 0, CreateStation(Session, 2, [1001, 1002], []), CreateStation(Session, 1, [], [1001, 1002])),
                                    CreateRoute(2, "Takes", 0, CreateStation(Session, 1, [1001, 1002], []), CreateStation(OtherSession, 1, [], [1001, 1002])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect("Brings from Far north", string.Empty, string.Empty, "Brings from Far north", string.Empty, string.Empty), GoodsColumn(page, 2), "Each good should name its delivering route once");
        Assert.AreSequenceEqual(PageTestHost.Expect("Takes to Far", string.Empty, string.Empty, "Takes to Far", string.Empty, string.Empty), GoodsColumn(page, 1), "Each good should name its taking route once");
        Assert.HasCount(8, page.FindAll("table")[0].QuerySelectorAll("tbody td:nth-last-child(-n+2) a"), "Both columns together should link at most the goods the set loads and unloads");
    }

    /// <summary>
    /// The column of the destinations follows a new set of trade routes and a language switch without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task IslandDetailDeliveredToFollowsMessageAndLanguage()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, 1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "First", 0, CreateStation(Session, 1, [1001], []), CreateStation(Session, 2, [], [1001])));

        var layout = RenderIslandInFrame(host);

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("First to Far north"), GoodsColumn(layout, 1), "The first set should be shown"), PageTestHost.WaitBound);

        // Act
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(20), CreateRoute(2, "Second", 0, CreateStation(Session, 1, [1001], []), CreateStation(Session, 2, [], [1001])));
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Second to Far north"), GoodsColumn(layout, 1), "The new set should be shown"), PageTestHost.WaitBound);
        await layout.Find("button[aria-label='Language']").ClickAsync(new MouseEventArgs());
        await layout.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == "Deutsch").ClickAsync(new MouseEventArgs());

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Second nach Far north"), GoodsColumn(layout, 1), "The column should follow the language"), PageTestHost.WaitBound);

        Assert.AreEqual("Geliefert an", layout.FindAll("table")[0].QuerySelectorAll("th")[^1].TextContent.Trim(), "The heading should follow the language");
    }

    /// <summary>
    /// An unloading island the server learns with a later tick becomes a link without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task IslandDetailDeliveredToIslandBecomesLinkWithTick()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, 1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [1001], []), CreateStation(Session, 2, [], [1001]), CreateStation(Session, 9, [], [1001])));

        var known = $"Far north|{PageTestHost.IslandAddress(_profile, Session, 2)}";
        var learned = $"South cape|{PageTestHost.IslandAddress(_profile, Session, 9)}";
        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(known), OutgoingIslandLinks(page), "Only the known island should be a link"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     20,
                                                     PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 1f, 2f, 1f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, "Far north", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f)),
                                                     PageTestHost.Island(Session, 9, "South cape", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(known, learned), OutgoingIslandLinks(page), "The island should become a link with the tick"), PageTestHost.WaitBound);
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// In the section of the routes the stations of other islands are links and each station of the shown island is plain
    /// text.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task IslandDetailSectionLinksOtherStationsOnly()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile,
                                    _latestTick.AddSeconds(10),
                                    CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [], []), CreateStation(Session, 2, [], []), CreateStation(Session, 1, [], []), CreateStation(OtherSession, 1, [], [])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        var table = page.FindAll("table")[1];

        Assert.AreSequenceEqual(PageTestHost.Expect("Calm|F|1|0|0|0|Isle A → Far north → Isle A → Far"), DescribeTable(table), "The stations should read as before");
        Assert.AreSequenceEqual(PageTestHost.Expect($"Far north|{PageTestHost.IslandAddress(_profile, Session, 2)}", $"Far|{PageTestHost.IslandAddress(_profile, OtherSession, 1)}"), PageTestHost.Links(table.QuerySelectorAll("tbody td:last-child a")), "Only the stations of other islands should be links");
    }

    /// <summary>
    /// After a change of the address to another island the station of the island shown before is a link and the one of the
    /// island now shown is plain text.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task IslandDetailAddressOfOtherIslandMovesPlainStation()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [], []), CreateStation(Session, 2, [], [])));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect($"Far north|{PageTestHost.IslandAddress(_profile, Session, 2)}"), SectionStationLinks(page), "Only the other island should be a link"), PageTestHost.WaitBound);

        // Act
        page.Render(parameters => parameters.Add(component => component.Island, "2"));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect($"Isle A|{PageTestHost.IslandAddress(_profile, Session, 1)}"), SectionStationLinks(page), "The island shown before should be a link, the one now shown plain"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A station and a source island the server does not know are plain text with their fallback name.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task IslandDetailUnknownStationIsPlainText()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 2, [1001], []), CreateStation(Session, 9, [1001], []), CreateStation(Session, 1, [], [1001])));

        var address = $"Far north|{PageTestHost.IslandAddress(_profile, Session, 2)}";

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        var tables = page.FindAll("table");

        Assert.AreSequenceEqual(PageTestHost.Expect("Calm|F|1|0|0|0|Far north → Island 3245/9/0 → Isle A|Good 1001"), DescribeTable(tables[1]), "The unknown station should show its fallback name");
        Assert.Contains("Island 3245/9/0", tables[0].QuerySelector("tbody td:nth-last-child(2)")!.TextContent, "The unknown source should show its fallback name");
        Assert.AreSequenceEqual(PageTestHost.Expect(address), PageTestHost.Links(tables[1].QuerySelectorAll("tbody td:nth-child(7) a")), "Only the known station should be a link");
        Assert.AreSequenceEqual(PageTestHost.Expect(address), PageTestHost.Links(tables[0].QuerySelectorAll("tbody td:nth-last-child(2) a[href*='/islands/']")), "Only the known source should be a link");
    }

    /// <summary>
    /// A station and a source island the server learns with a later tick become links without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task IslandDetailUnknownStationBecomesLinkWithTick()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 2, [1001], []), CreateStation(Session, 9, [1001], []), CreateStation(Session, 1, [], [1001])));

        var known = $"Far north|{PageTestHost.IslandAddress(_profile, Session, 2)}";
        var learned = $"South cape|{PageTestHost.IslandAddress(_profile, Session, 9)}";
        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() =>
                                         {
                                             Assert.AreSequenceEqual(PageTestHost.Expect(known), SectionStationLinks(page), "Only the known station should be a link");
                                             Assert.AreSequenceEqual(PageTestHost.Expect(known), DeliveryIslandLinks(page), "Only the known source should be a link");
                                         },
                                         PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     20,
                                                     PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, "Far north", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f)),
                                                     PageTestHost.Island(Session, 9, "South cape", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))));

        // Assert
        await page.WaitForAssertionAsync(() =>
                                         {
                                             Assert.AreSequenceEqual(PageTestHost.Expect(known, learned), SectionStationLinks(page), "The station should become a link with the tick");
                                             Assert.AreSequenceEqual(PageTestHost.Expect(known, learned), DeliveryIslandLinks(page), "The source should become a link with the tick");
                                             Assert.AreSequenceEqual(PageTestHost.Expect("Calm|F|1|0|0|0|Far north → South cape → Isle A|Good 1001"), DescribeTable(page.FindAll("table")[1]), "The shown island should stay in the route as plain text");
                                         },
                                         PageTestHost.WaitBound);
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// The section lists all goods of a route, also those handled only at other islands.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task IslandDetailSectionListsAllGoodsOfRoute()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1001, "Wood", "Holz", null), PageTestHost.GoodEntry(1002, "Clay", "Lehm", null));
        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [], [1001]), CreateStation(Session, 2, [1001, 1002], [])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        var table = page.FindAll("table")[1];

        Assert.AreEqual("Goods", table.QuerySelectorAll("th")[^1].TextContent.Trim(), "The goods should be the last column");
        Assert.AreSequenceEqual(PageTestHost.Expect("Calm|F|1|0|0|0|Isle A → Far north|Clay, Wood"), DescribeTable(table), "The cell should hold all goods of the route");
    }

    /// <summary>
    /// Each good of the section is a link to its result in the goods search.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task IslandDetailSectionGoodsLinkToGoodsResult()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [1001], []), CreateStation(Session, 2, [], [1002])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect($"Good 1001|{PageTestHost.GoodAddress(_profile, 1001)}", $"Good 1002|{PageTestHost.GoodAddress(_profile, 1002)}"), SectionGoodLinks(page), "Each good should link to its result of the profile");
    }

    /// <summary>
    /// An open island page shows the goods of a new trade-routes message and the names of a new catalog without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task IslandDetailMessageAndCatalogUpdateGoods()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1001, "Wood", "Holz", null));
        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [1001], [])));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("Wood", SectionGoodsCell(page), "The page should first show the good"), PageTestHost.WaitBound);

        // Act
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(20), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [1001, 1002], [])));
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Good 1002, Wood", SectionGoodsCell(page), "The page should show the goods of the new message"), PageTestHost.WaitBound);
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1001, "Timber", "Holz", null), PageTestHost.GoodEntry(1002, "Clay", "Lehm", null));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Clay, Timber", SectionGoodsCell(page), "The page should show the names of the new catalog"), PageTestHost.WaitBound);
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// The section's goods column is decided by the whole set: none when the set only holds GUID 0, shown with a dash when
    /// only a route elsewhere has a good.
    /// </summary>
    /// <param name="elsewhereGood">The good of the route that does not stop at the island</param>
    /// <param name="expected">The headers count and the row of the stopping route</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(0, "7|Calm|F|1|0|0|0|Isle A")]
    [DataRow(1001, "8|Calm|F|1|0|0|0|Isle A|–")]
    public async Task IslandDetailGoodsColumnFollowsWholeSet(int elsewhereGood, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNeighboursAsync(host, PageTestHost.Entry(1001, 1f, 2f, -1f, 1, 100f));
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, "Calm", 0, CreateStation(Session, 1, [0], [])), CreateRoute(2, "Elsewhere", 0, CreateStation(Session, 2, [elsewhereGood], [])));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        var table = page.FindAll("table")[1];

        Assert.AreEqual(expected, $"{table.QuerySelectorAll("th").Length}|{DescribeTable(table).Single()}", "The whole set should decide the column");
    }

    /// <summary>
    /// A deficit the routes cover shows its delta in the text colour with the marker below it, and the deliveries read as
    /// before.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task IslandDetailCoveredDeficitShowsMarkerAndKeepsDeliveredBy()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(CoverageScenario.Tick(_profile, 0, 2f));
        await CoverageScenario.StoreRouteAsync(host, _profile);

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        Assert.AreEqual("Supply from Isle B", NormalizeSpace(page.FindAll("table")[0].QuerySelector("tbody tr td:nth-last-child(2)")!.TextContent), "The deliveries should be unchanged");

        await page.WaitForAssertionAsync(() => Assert.AreEqual($"-1.00|none|{CoverageScenario.Marker}", DescribeDeltaCell(page, 0), "The covered deficit should be marked"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A deficit the supplier's surplus does not meet looks as without the route, and the deliveries still name it.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task IslandDetailInsufficientSupplyStaysDeficit()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(CoverageScenario.Tick(_profile, 0, 0.5f));
        await CoverageScenario.StoreRouteAsync(host, _profile);

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("table").Count == 2, PageTestHost.WaitBound);

        Assert.AreEqual("Supply from Isle B", NormalizeSpace(page.FindAll("table")[0].QuerySelector("tbody tr td:nth-last-child(2)")!.TextContent), "The deliveries should be unchanged");

        await page.WaitForAssertionAsync(() => Assert.AreEqual("-1.00|error|", DescribeDeltaCell(page, 0), "The insufficient supply should leave the deficit"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A good listed several times in deficit marks each of its rows in deficit.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task IslandDetailRepeatedGoodMarksEachDeficitRow()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(CoverageScenario.Session, 1, "Isle A", PageTestHost.Entry(CoverageScenario.Good, 1f, 2f, -1f, 1, 100f), PageTestHost.Entry(CoverageScenario.Good, 1f, 2f, -1f, 1, 100f)),
                                                     PageTestHost.Island(CoverageScenario.Session, 2, "Isle B", PageTestHost.Entry(CoverageScenario.Good, 5f, 1f, 2f, 1, 100f))));
        await CoverageScenario.StoreRouteAsync(host, _profile);

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        var expected = $"-1.00|none|{CoverageScenario.Marker}";

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(expected, expected), [DescribeDeltaCell(page, 0), DescribeDeltaCell(page, 1)], "Each row in deficit should carry the marker"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An open island page follows a new set of trade routes and a new tick that change what is covered.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    public async Task IslandDetailCoverageFollowsTradeRoutesAndTick()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(CoverageScenario.Tick(_profile, 0, 2f));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("-1.00|error|", DescribeDeltaCell(page, 0), "Without routes the deficit should show"), PageTestHost.WaitBound);

        // Act
        await CoverageScenario.StoreRouteAsync(host, _profile);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"-1.00|none|{CoverageScenario.Marker}", DescribeDeltaCell(page, 0), "The new routes should cover the deficit"), PageTestHost.WaitBound);

        await host.StoreTicksAsync(CoverageScenario.Tick(_profile, 10, 0.5f));

        await page.WaitForAssertionAsync(() => Assert.AreEqual("-1.00|error|", DescribeDeltaCell(page, 0), "The new tick should end the coverage"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A deficit no route covers, whose production at full output meets both consumptions, shows its delta in the text
    /// colour with the marker below it, with and without trade routes in the profile.
    /// </summary>
    /// <param name="hasRoutes">Whether the profile holds a set of trade routes</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task IslandDetailSufficientDeficitShowsMarker(bool hasRoutes)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", PageTestHost.FullOutputEntry(CoverageScenario.Good, 1.27f, 5f, 19.33f, 6f));
        await StoreElsewhereRouteAsync(host, hasRoutes);

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"-3.73|none|{CoverageScenario.SufficientMarker}", DescribeDeltaCell(page, 0), "The sufficient deficit should be marked"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A deficit whose production at full output misses the consumption of the moment, misses the consumption at full
    /// output only, or is zero without buildings, shows the red delta and no marker.
    /// </summary>
    /// <param name="perfectGeneration">The production at full output</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(4f)]
    [DataRow(5.5f)]
    [DataRow(0f)]
    public async Task IslandDetailInsufficientProductionStaysDeficit(float perfectGeneration)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host, "Isle A", PageTestHost.FullOutputEntry(CoverageScenario.Good, 1.27f, 5f, perfectGeneration, 6f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("-3.73|error|", DescribeDeltaCell(page, 0), "The insufficient production should leave the deficit"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A marked deficit keeps its deliveries: a route that delivers too little, or that no route delivers it.
    /// </summary>
    /// <param name="routeDelivers">Whether a route delivers the good to the island</param>
    /// <param name="delivered">The text of the deliveries</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(false, "No route")]
    [DataRow(true, "Supply from Isle B")]
    public async Task IslandDetailSufficientDeficitKeepsDeliveredBy(bool routeDelivers, string delivered)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(CoverageScenario.FullOutputTick(_profile, 0, 0.5f, 3f));
        await StoreDeliveryRouteAsync(host, routeDelivers);

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"{delivered}#-1.00|none|{CoverageScenario.SufficientMarker}", $"{DescribeDelivered(page)}#{DescribeDeltaCell(page, 0)}", "The marked deficit should keep its deliveries"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Each row of a good listed twice is judged by its own figures.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task IslandDetailRepeatedGoodJudgesEachRow()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreIslandAsync(host,
                               "Isle A",
                               PageTestHost.FullOutputEntry(CoverageScenario.Good, 1f, 2f, 3f, 2f),
                               PageTestHost.FullOutputEntry(CoverageScenario.Good, 0.5f, 2f, 1.5f, 2f));

        // Act
        var page = RenderIsland(host, UiLanguage.English);

        // Assert
        var expected = PageTestHost.Expect($"-1.00|none|{CoverageScenario.SufficientMarker}", "-1.50|error|");

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(expected, [.. new[] { DescribeDeltaCell(page, 0), DescribeDeltaCell(page, 1) }.Order(StringComparer.Ordinal)], "Only the row with enough production at full output should be marked"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An open island page follows a new set of trade routes and a new tick that change the marker.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task IslandDetailMarkerFollowsTradeRoutesAndTick()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(CoverageScenario.FullOutputTick(_profile, 0, 2f, 3f));

        var page = RenderIsland(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual($"-1.00|none|{CoverageScenario.SufficientMarker}", DescribeDeltaCell(page, 0), "Without routes the deficit should be marked as sufficient"), PageTestHost.WaitBound);

        // Act
        await CoverageScenario.StoreRouteAsync(host, _profile);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"-1.00|none|{CoverageScenario.Marker}", DescribeDeltaCell(page, 0), "The new routes should cover the deficit"), PageTestHost.WaitBound);

        await host.StoreTicksAsync(CoverageScenario.FullOutputTick(_profile, 10, 0.5f, 1.5f));

        await page.WaitForAssertionAsync(() => Assert.AreEqual("-1.00|error|", DescribeDeltaCell(page, 0), "The new tick should end both markers"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Finds the element that gives an element the 16-pixel spacing above it: itself or its nearest ancestor with the
    /// class <c>mt-4</c>.
    /// </summary>
    /// <param name="element">The element</param>
    /// <returns>The element with the class, or <see langword="null" /> when there is none</returns>
    internal static IElement? SpacedBy(IElement element)
    {
        var current = element;

        while (current is not null && current.ClassList.Contains("mt-4") == false)
        {
            current = current.ParentElement;
        }

        return current;
    }

    /// <summary>
    /// Describes the delta cell of a row of the goods table as the delta, its colour and the marker, empty for none.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="row">The index of the row</param>
    /// <returns>The description, empty while the page shows no such row</returns>
    private static string DescribeDeltaCell(IRenderedComponent<IslandDetail> page, int row)
    {
        var tables = page.FindAll("table");
        var cells = tables.Count > 0 ? tables[0].QuerySelectorAll("tbody tr").ElementAtOrDefault(row)?.QuerySelectorAll("td") : null;

        if (cells is null)
        {
            return string.Empty;
        }

        var cell = cells[DeltaCell];

        return $"{cell.QuerySelector("span")?.TextContent.Trim()}|{PageTestHost.Colour(cell)}|{cell.QuerySelector("span + div.censio-covered")?.TextContent.Trim()}";
    }

    /// <summary>
    /// Gives the text of the deliveries in the first row of the goods table.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The text, empty while the page shows no such row</returns>
    private static string DescribeDelivered(IRenderedComponent<IslandDetail> page)
    {
        var tables = page.FindAll("table");
        var cells = tables.Count > 0 ? tables[0].QuerySelector("tbody tr")?.QuerySelectorAll("td") : null;

        return cells is null ? string.Empty : NormalizeSpace(cells[^2].TextContent);
    }

    /// <summary>
    /// Stores a set of one trade route that stops on another island only, when wanted.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="isStored">Whether to store the set</param>
    /// <returns>A task that completes when the set is stored</returns>
    private static async Task StoreElsewhereRouteAsync(PageTestHost host, bool isStored)
    {
        if (isStored)
        {
            await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(3, "Elsewhere", 0, CreateStation(Session, 2, [CoverageScenario.Good], [])));
        }
    }

    /// <summary>
    /// Stores the route of the scenario, or a set without routes.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="routeDelivers">Whether to store the route of the scenario</param>
    /// <returns>A task that completes when the set is stored</returns>
    private static Task StoreDeliveryRouteAsync(PageTestHost host, bool routeDelivers)
    {
        return routeDelivers
                   ? CoverageScenario.StoreRouteAsync(host, _profile)
                   : host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10));
    }

    /// <summary>
    /// Makes every run of white space of a text one space and trims it.
    /// </summary>
    /// <param name="text">The text</param>
    /// <returns>The normalized text</returns>
    private static string NormalizeSpace(string text)
    {
        return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// Stores a tick with the shown island (session 3245, island 1, area 0).
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="name">The island name</param>
    /// <param name="entries">The entries</param>
    /// <returns>A task that completes when the tick is stored</returns>
    private static Task StoreIslandAsync(PageTestHost host, string name, params ContractTickEntry[] entries)
    {
        return host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, name, entries)));
    }

    /// <summary>
    /// Creates trends that read at once: an overview of three points and one good with three deltas.
    /// </summary>
    /// <returns>The fake</returns>
    private static FakeHistoryTrends CreateReadyFake()
    {
        return new FakeHistoryTrends
               {
                   FiguresTrend = CreateFiguresTrend(3),
                   GoodsTrend = CreateGoodsTrend(new Dictionary<int, double[]>
                                                 {
                                                     [1] = [1, 2, 3]
                                                 })
               };
    }

    /// <summary>
    /// Creates a tick with the shown island and its good.
    /// </summary>
    /// <param name="receiveSeconds">The receive time in seconds</param>
    /// <returns>The tick</returns>
    private static ContractTick CreateTick(long receiveSeconds)
    {
        return PageTestHost.Tick(_profile, receiveSeconds, PageTestHost.Island(Session, 1, "Isle A", PageTestHost.Entry(1, 1f, 1f, 3f, 1, 100f)));
    }

    /// <summary>
    /// Creates the state of the profile of the tests with its latest tick and the shown island.
    /// </summary>
    /// <param name="tick">The latest tick</param>
    /// <returns>The state</returns>
    private static StoredProfileState CreateState(ContractTick tick)
    {
        return new StoredProfileState
               {
                   LatestTradeRoutes = null,
                   Profile = new StoredProfile
                             {
                                 Id = _profile,
                                 Name = "Test profile"
                             },
                   LatestTick = tick,
                   Islands = [
                                 new StoredIsland
                                 {
                                     SessionGuid = Session,
                                     IslandId = 1,
                                     AreaIndex = 0,
                                     Name = "Isle A"
                                 }
                             ]
               };
    }

    /// <summary>
    /// Wraps a state as the result of a read.
    /// </summary>
    /// <param name="state">The state</param>
    /// <returns>The result</returns>
    private static ProfileStateRead StoredRead(StoredProfileState state)
    {
        return new ProfileStateRead
               {
                   State = state,
                   Failure = null
               };
    }

    /// <summary>
    /// Gives the read number and the component of the shown overview chart.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The read number and the chart component</returns>
    private static (int ReadNumber, MudBlazor.MudChart<double> Chart) ChartOf(IRenderedComponent<IslandDetail> page)
    {
        return (page.FindComponent<TrendChart>().Instance.ReadNumber, page.FindComponent<MudBlazor.MudChart<double>>().Instance);
    }

    /// <summary>
    /// Creates a figures trend of points two minutes apart.
    /// </summary>
    /// <param name="count">The number of points</param>
    /// <returns>The trend</returns>
    private static HistoryTrend<HistoryFiguresPoint> CreateFiguresTrend(int count)
    {
        var end = new DateTimeOffset(2026, 11, 13, 12, 0, 0, TimeSpan.Zero);

        return new HistoryTrend<HistoryFiguresPoint>
               {
                   Points = [
                                .. Enumerable.Range(0, count).Select(index => new HistoryFiguresPoint
                                                                              {
                                                                                  Time = end.AddMinutes(2 * (index - count + 1)),
                                                                                  IsHourly = false,
                                                                                  Buildings = 10 + index,
                                                                                  ProducedGoods = 5 + index,
                                                                                  GoodsInDeficit = index,
                                                                                  GameTime = 1_750_000_000 + (index * 120_000)
                                                                              })
                            ],
                   TotalCount = count
               };
    }

    /// <summary>
    /// Creates a goods trend of points two minutes apart that end at the latest tick, each with the delta of every good at
    /// its index.
    /// </summary>
    /// <param name="deltas">The deltas of each good, one per point</param>
    /// <returns>The trend</returns>
    private static HistoryTrend<HistoryGoodsPoint> CreateGoodsTrend(Dictionary<int, double[]> deltas)
    {
        var count = deltas.Values.Max(values => values.Length);

        return new HistoryTrend<HistoryGoodsPoint>
               {
                   Points = [
                                .. Enumerable.Range(0, count).Select(index => new HistoryGoodsPoint
                                                                              {
                                                                                  Time = PointTime(index, count),
                                                                                  IsHourly = false,
                                                                                  Deltas = deltas.ToDictionary(pair => pair.Key, pair => pair.Value[index])
                                                                              })
                            ],
                   TotalCount = count
               };
    }

    /// <summary>
    /// Gives a list of expected product GUIDs, so that a test passes no constant array.
    /// </summary>
    /// <param name="productGuids">The product GUIDs</param>
    /// <returns>The list</returns>
    private static List<int> Goods(params int[] productGuids)
    {
        return [.. productGuids];
    }

    /// <summary>
    /// Gives the time of a point of a trend whose points lie two minutes apart and end at the latest tick.
    /// </summary>
    /// <param name="index">The index of the point</param>
    /// <param name="count">The number of points</param>
    /// <returns>The time</returns>
    private static DateTimeOffset PointTime(int index, int count)
    {
        return _latestTick.AddMinutes(2 * (index - count + 1));
    }

    /// <summary>
    /// Gives the path of the sparkline of deltas at the points of <see cref="CreateGoodsTrend" /> over the window of the
    /// latest tick.
    /// </summary>
    /// <param name="deltas">The deltas, one per point</param>
    /// <returns>The path, or an empty text when the deltas give none</returns>
    private static string ExpectedPath(params double[] deltas)
    {
        var samples = deltas.Select((delta, index) => new SparklineSample(PointTime(index, deltas.Length), false, delta)).ToList();

        return SparklineBuilder.Build(samples, TrendRange.ForSparklines(_latestTick), DeltaDecimals)?.Path ?? string.Empty;
    }

    /// <summary>
    /// Gives the trend cell of each body row.
    /// </summary>
    /// <typeparam name="TComponent">The type of the rendered component</typeparam>
    /// <param name="component">The rendered component</param>
    /// <returns>The cells</returns>
    private static List<IElement> TrendCells<TComponent>(IRenderedComponent<TComponent> component)
        where TComponent : IComponent
    {
        return [.. component.FindAll("tbody tr").Select(row => row.QuerySelectorAll("td")[TrendCell])];
    }

    /// <summary>
    /// Gives the trimmed text of each trend cell.
    /// </summary>
    /// <typeparam name="TComponent">The type of the rendered component</typeparam>
    /// <param name="component">The rendered component</param>
    /// <returns>The texts</returns>
    private static List<string> TrendTexts<TComponent>(IRenderedComponent<TComponent> component)
        where TComponent : IComponent
    {
        return [.. TrendCells(component).Select(cell => cell.TextContent.Trim())];
    }

    /// <summary>
    /// Gives the path of the sparkline of each trend cell, an empty text for a cell without one.
    /// </summary>
    /// <typeparam name="TComponent">The type of the rendered component</typeparam>
    /// <param name="component">The rendered component</param>
    /// <returns>The paths</returns>
    private static List<string> Paths<TComponent>(IRenderedComponent<TComponent> component)
        where TComponent : IComponent
    {
        return [.. TrendCells(component).Select(cell => cell.QuerySelector("svg path")?.GetAttribute("d") ?? string.Empty)];
    }

    /// <summary>
    /// Gives the accessible name of the arrow of each trend cell, an empty text for a cell without one.
    /// </summary>
    /// <typeparam name="TComponent">The type of the rendered component</typeparam>
    /// <param name="component">The rendered component</param>
    /// <returns>The names</returns>
    private static List<string> ArrowNames<TComponent>(IRenderedComponent<TComponent> component)
        where TComponent : IComponent
    {
        return [.. TrendCells(component).Select(cell => cell.QuerySelector("span[role='img']")?.GetAttribute("aria-label") ?? string.Empty)];
    }

    /// <summary>
    /// Renders the detail of the shown island.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<IslandDetail> RenderIsland(PageTestHost host, UiLanguage language)
    {
        return host.Render<IslandDetail>(language,
                                         parameters => parameters.Add(page => page.Profile, _profile.ToString())
                                                                 .Add(page => page.Session, "3245")
                                                                 .Add(page => page.Island, "1")
                                                                 .Add(page => page.Area, "0"));
    }

    /// <summary>
    /// Renders the detail of an address of the profile in English.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="session">The session segment of the address</param>
    /// <param name="island">The island segment of the address</param>
    /// <param name="area">The area segment of the address</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<IslandDetail> RenderIsland(PageTestHost host, string session, string island, string area)
    {
        return host.Render<IslandDetail>(UiLanguage.English,
                                         parameters => parameters.Add(page => page.Profile, _profile.ToString())
                                                                 .Add(page => page.Session, session)
                                                                 .Add(page => page.Island, island)
                                                                 .Add(page => page.Area, area));
    }

    /// <summary>
    /// Renders the detail of the shown island as the body of the frame, which starts in the light theme and English.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>The rendered frame</returns>
    private static IRenderedComponent<MainLayout> RenderIslandInFrame(PageTestHost host)
    {
        return host.Context.Render<MainLayout>(parameters => parameters.AddCascadingValue(UiTheme.Light)
                                                                       .AddCascadingValue(UiLanguage.English)
                                                                       .Add(frame => frame.Body, RenderIslandBody));
    }

    /// <summary>
    /// Renders the detail of the shown island as the body of the frame.
    /// </summary>
    /// <param name="builder">The render tree builder</param>
    private static void RenderIslandBody(RenderTreeBuilder builder)
    {
        builder.OpenComponent<IslandDetail>(0);
        builder.AddComponentParameter(1, nameof(IslandDetail.Profile), _profile.ToString());
        builder.AddComponentParameter(2, nameof(IslandDetail.Session), "3245");
        builder.AddComponentParameter(3, nameof(IslandDetail.Island), "1");
        builder.AddComponentParameter(4, nameof(IslandDetail.Area), "0");
        builder.CloseComponent();
    }

    /// <summary>
    /// Gives the shown good names of the goods table inside the frame.
    /// </summary>
    /// <param name="layout">The rendered frame</param>
    /// <returns>The names</returns>
    private static List<string> GoodNames(IRenderedComponent<MainLayout> layout)
    {
        return [.. PageTestHost.Rows(layout).Select(cells => cells[1])];
    }

    /// <summary>
    /// Gives an icon reference: 64 lowercase hex characters derived from a number.
    /// </summary>
    /// <param name="number">The number</param>
    /// <returns>The reference</returns>
    private static string IconReference(int number)
    {
        return Convert.ToHexStringLower(SHA256.HashData(BitConverter.GetBytes(number)));
    }

    /// <summary>
    /// Sets the reads of a fake so that the overview chart reaches a state.
    /// </summary>
    /// <param name="fake">The fake chart reads</param>
    /// <param name="texts">The texts of the language shown</param>
    /// <param name="chartState">The state</param>
    /// <returns>What the outline of the page shows of the chart below its range line</returns>
    private static List<string> ArrangeChartState(FakeHistoryTrends fake, UiTexts texts, string chartState)
    {
        switch (chartState)
        {
            case "Loading":
                {
                    fake.Hold();

                    return [texts.Loading, "legend"];
                }

            case "Drawn":
                {
                    fake.FiguresTrend = CreateFiguresTrend(3);

                    return ["chart", "legend"];
                }

            case "Failed":
                {
                    fake.FiguresFailure = new InvalidOperationException("The history is gone");

                    return [texts.ReadFailed];
                }

            default:
                {
                    return [texts.ChartNoValues];
                }
        }
    }

    /// <summary>
    /// Gives the blocks of a page in document order from the as-of line on: <c>as-of</c>, <c>table</c>,
    /// <c>h2:</c> and its text, <c>controls</c>, <c>chart</c>, <c>legend</c> and the text of every other paragraph.
    /// </summary>
    /// <typeparam name="TComponent">The type of the rendered component</typeparam>
    /// <param name="component">The rendered component</param>
    /// <returns>The blocks</returns>
    private static List<string> Outline<TComponent>(IRenderedComponent<TComponent> component)
        where TComponent : IComponent
    {
        var blocks = component.FindAll("p, h2, table, .censio-chart-controls, .censio-chart, .censio-chart-legend")
                              .Where(element => element.ParentElement?.Closest("table, .censio-chart, .censio-chart-controls, .censio-chart-legend") is null)
                              .Select(DescribeBlock);

        return [.. blocks.SkipWhile(block => block != "as-of")];
    }

    /// <summary>
    /// Names a block of a page for <see cref="Outline{TComponent}" />.
    /// </summary>
    /// <param name="element">The element of the block</param>
    /// <returns>The name</returns>
    private static string DescribeBlock(IElement element)
    {
        var text = string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        return element switch
               {
                   { LocalName: "table" } => "table",
                   { LocalName: "h2" } => $"h2:{text}",
                   _ when element.ClassList.Contains("censio-chart-controls") => "controls",
                   _ when element.ClassList.Contains("censio-chart") => "chart",
                   _ when element.ClassList.Contains("censio-chart-legend") => "legend",
                   _ when text.StartsWith("As of ", StringComparison.Ordinal) || text.StartsWith("Stand: ", StringComparison.Ordinal) => "as-of",
                   _ => text
               };
    }

    /// <summary>
    /// Stores a tick with the shown island <c>Isle A</c>, its neighbour <c>Far north</c> and the island <c>Far</c> of
    /// another region.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="entries">The entries of the shown island</param>
    /// <returns>A task that completes when the tick is stored</returns>
    private static Task StoreNeighboursAsync(PageTestHost host, params ContractTickEntry[] entries)
    {
        return host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                      0,
                                                      PageTestHost.Island(Session, 1, "Isle A", entries),
                                                      PageTestHost.Island(Session, 2, "Far north", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f)),
                                                      PageTestHost.Island(OtherSession, 1, "Far", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))));
    }

    /// <summary>
    /// Creates a route of one ship in folder <c>F</c>.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="name">The name</param>
    /// <param name="majorProblems">The major problems</param>
    /// <param name="stations">The stations</param>
    /// <returns>The route</returns>
    private static ContractTradeRoute CreateRoute(int id, string name, int majorProblems, params ContractTradeRouteStation[] stations)
    {
        return new ContractTradeRoute
               {
                   Id = id,
                   Name = name,
                   Folder = "F",
                   MajorProblems = majorProblems,
                   MinorProblems = 0,
                   Ships = 1,
                   LostShips = 0,
                   Stations = stations
               };
    }

    /// <summary>
    /// Creates a station in area 0 with its goods.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="islandId">The island ID</param>
    /// <param name="loads">The products loaded</param>
    /// <param name="unloads">The products unloaded</param>
    /// <returns>The station</returns>
    private static ContractTradeRouteStation CreateStation(int sessionGuid, byte islandId, IReadOnlyList<int> loads, IReadOnlyList<int> unloads)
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
    /// Describes the links of the stations cells of the routes section.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The links</returns>
    private static List<string> SectionStationLinks(IRenderedComponent<IslandDetail> page)
    {
        return PageTestHost.Links(page.FindAll("table")[1].QuerySelectorAll("tbody td:nth-child(7) a"));
    }

    /// <summary>
    /// Gives the text of the goods cell of the first route of the routes section, or nothing without a row or a column.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The text</returns>
    private static string SectionGoodsCell(IRenderedComponent<IslandDetail> page)
    {
        return page.FindAll("table")[1].QuerySelector("tbody td:nth-child(8)")?.TextContent.Trim() ?? string.Empty;
    }

    /// <summary>
    /// Describes the links of the goods cells of the routes section.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The links</returns>
    private static List<string> SectionGoodLinks(IRenderedComponent<IslandDetail> page)
    {
        return PageTestHost.Links(page.FindAll("table")[1].QuerySelectorAll("tbody td:nth-child(8) a"));
    }

    /// <summary>
    /// Describes the island links of the delivery cells of the goods table.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The links</returns>
    private static List<string> DeliveryIslandLinks(IRenderedComponent<IslandDetail> page)
    {
        return PageTestHost.Links(page.FindAll("table")[0].QuerySelectorAll("tbody td:nth-last-child(2) a[href*='/islands/']"));
    }

    /// <summary>
    /// Describes the island links of the cells of the routes that take a good away, the last column of the goods table.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The links</returns>
    private static List<string> OutgoingIslandLinks(IRenderedComponent<IslandDetail> page)
    {
        return PageTestHost.Links(page.FindAll("table")[0].QuerySelectorAll("tbody td:last-child a[href*='/islands/']"));
    }

    /// <summary>
    /// Gives the texts of a column of the goods table, counted from the end, white space collapsed.
    /// </summary>
    /// <typeparam name="TComponent">The type of the rendered component</typeparam>
    /// <param name="component">The rendered component</param>
    /// <param name="fromEnd">The position of the column from the end, 1 for the last</param>
    /// <returns>The texts</returns>
    private static List<string> GoodsColumn<TComponent>(IRenderedComponent<TComponent> component, int fromEnd)
        where TComponent : IComponent
    {
        return [.. component.FindAll("table")[0].QuerySelectorAll($"tbody td:nth-last-child({fromEnd})").Select(cell => string.Join(' ', cell.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))];
    }

    /// <summary>
    /// Describes the body rows of a table as their cell texts joined by <c>|</c>, white space collapsed.
    /// </summary>
    /// <param name="table">The table</param>
    /// <returns>The rows</returns>
    private static List<string> DescribeTable(IElement table)
    {
        return [.. table.QuerySelectorAll("tbody tr").Select(row => string.Join('|', row.QuerySelectorAll("td").Select(cell => string.Join(' ', cell.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))))];
    }

    #endregion // Methods
}