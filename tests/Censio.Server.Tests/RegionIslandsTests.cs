using System.Globalization;

using AngleSharp.Dom;

using Bunit;

using Censio.Contracts;
using Censio.Server.Components.Layout;
using Censio.Server.Components.Pages;
using Censio.Server.Data;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the island list of a region, <see cref="RegionIslands" />.
/// </summary>
[TestClass]
public sealed class RegionIslandsTests
{
    #region Constants

    /// <summary>
    /// The text of a figure without a value.
    /// </summary>
    private const string Dash = "–";

    /// <summary>
    /// The session GUID of the shown region.
    /// </summary>
    private const int Session = 3245;

    /// <summary>
    /// The session GUID of another region.
    /// </summary>
    private const int OtherSession = 6627;

    /// <summary>
    /// The index of the trend cell in a row.
    /// </summary>
    private const int TrendCell = 2;

    /// <summary>
    /// The decimals a buildings trend compares at.
    /// </summary>
    private const int BuildingsDecimals = 0;

    /// <summary>
    /// The selector of the drawn sparklines.
    /// </summary>
    private const string SparklineSelector = "tbody svg.censio-sparkline";

    /// <summary>
    /// How long the test waits to see that nothing changes, in milliseconds.
    /// </summary>
    private const int NegativeWaitMilliseconds = 400;

    /// <summary>
    /// The line under the table after a failed trend read.
    /// </summary>
    private const string TrendsReadFailedText = "The trends cannot be read right now. Reload the page to try again.";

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
    /// The receive time of the tick at second 0, the latest tick of most tests.
    /// </summary>
    private static readonly DateTimeOffset _latestTick = new(2026, 11, 13, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// The history key of the island <c>Alpha</c> of the shown region.
    /// </summary>
    private static readonly HistoryIslandKey _alpha = new(Session, 1, 0);

    /// <summary>
    /// The history key of the island <c>beta</c> of the shown region.
    /// </summary>
    private static readonly HistoryIslandKey _beta = new(Session, 2, 0);

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RegionIslandsTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public RegionIslandsTests(TestContext testContext)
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
    /// The island list shows the region's islands ordered by name with their three figures, each island a link to its
    /// detail, and only the islands of that region.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task RegionIslandsShowsIslandsWithFiguresAndLinks()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 2, "beta", PageTestHost.Entry(1, 1f, 2f, -1f, 3, 50f), PageTestHost.Entry(2, 2f, 0f, 2f, 0, 50f)),
                                                     PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f)),
                                                     PageTestHost.Island(OtherSession, 1, "Other", PageTestHost.Entry(1, 1f, 1f, 0.5f, 7, 100f))));

        // Act
        var page = RenderSession(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect($"Alpha|1|{Dash}|1|0", $"beta|3|{Dash}|1|1"), PageTestHost.Describe(page), "The region's islands should be listed by name with their figures"), PageTestHost.WaitBound);

        Assert.AreEqual("Region 3245", page.Find("h1").TextContent.Trim(), "The heading should name the region");
        Assert.AreSequenceEqual(PageTestHost.Expect("Island", "Buildings", "Trend", "Produced goods", "Goods in deficit"), PageTestHost.Headers(page), "The table should have the island list's columns in order");
        Assert.AreSequenceEqual(PageTestHost.Expect($"/profiles/{_profile}/islands/3245/1/0", $"/profiles/{_profile}/islands/3245/2/0"), PageTestHost.RowLinks(page), "Each island should link to its detail");
        Assert.IsTrue(page.Find(".mud-simple-table").ClassList.Contains("mt-4"), "The table should stand 16 pixels below the as-of line");
    }

    /// <summary>
    /// The island list links <c>Goods balance</c> next to <c>All regions</c>, then <c>Efficiency</c>, <c>Economics</c> and
    /// then <c>Workforce</c>, to the goods balance, the efficiency, the economics and the workforce of its region under the
    /// region's smallest session GUID: the island list of session 6627 of a region with sessions 3245 and 6627 links to the
    /// balance, efficiency, economics and workforce addresses of 3245.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The text of the paragraph with the five links</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC6")]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English, "All regions · Goods balance · Efficiency · Economics · Workforce")]
    [DataRow(UiLanguage.German, "Alle Regionen · Warenbilanz · Effizienz · Wirtschaft · Arbeitskräfte")]
    public async Task RegionIslandsRenderShowsGoodsBalanceLink(UiLanguage language, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.RegionEntry(Session, 900001, "Latium", "Latium"), PageTestHost.RegionEntry(OtherSession, 900001, "Latium 2", "Latium 2"));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f)),
                                                     PageTestHost.Island(OtherSession, 1, "Other", PageTestHost.Entry(1, 1f, 1f, 0.5f, 7, 100f))));

        // Act
        var page = host.Render<RegionIslands>(language,
                                              parameters => parameters.Add(component => component.Profile, _profile.ToString())
                                                                      .Add(component => component.Session, OtherSession.ToString(CultureInfo.InvariantCulture)));

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 2, PageTestHost.WaitBound);

        var line = page.FindAll("p").Single(paragraph => paragraph.QuerySelectorAll("a").Length == 5);
        var links = line.QuerySelectorAll("a").Select(link => link.GetAttribute("href") ?? string.Empty).ToList();

        Assert.AreEqual(expected, string.Join(' ', line.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)), "The goods balance link should follow All regions, the efficiency link the goods balance, the economics link the efficiency and the workforce link the economics, in the language shown");
        Assert.AreSequenceEqual(PageTestHost.Expect($"/profiles/{_profile}/regions", $"/profiles/{_profile}/sessions/3245/balance", $"/profiles/{_profile}/sessions/3245/efficiency", $"/profiles/{_profile}/sessions/3245/economics", $"/profiles/{_profile}/sessions/3245/workforce"), links, "The goods balance, the efficiency, the economics and the workforce should link to the region's smallest session GUID");
    }

    /// <summary>
    /// An island the latest tick lacks stays listed with a dash for each figure.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task RegionIslandsIslandWithoutValuesShowsDash()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, "beta", PageTestHost.Entry(1, 1f, 2f, -1f, 3, 50f))),
                                   PageTestHost.Tick(_profile, 10, PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 2, 100f))));

        // Act
        var page = RenderSession(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|2|↑|1|0", $"beta|{Dash}|{Dash}|{Dash}|{Dash}"), PageTestHost.Describe(page), "An island without values should stay listed with dashes"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An island with an empty name is listed under the unnamed text of the shown language.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The text of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, "Unnamed island")]
    [DataRow(UiLanguage.German, "Unbenannte Insel")]
    public async Task RegionIslandsEmptyIslandNameShowsUnnamed(UiLanguage language, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, string.Empty, PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))));

        // Act
        var page = RenderSession(host, language);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        Assert.AreEqual(expected, PageTestHost.Rows(page)[0][0], "An island without a name should show the unnamed text");
    }

    /// <summary>
    /// A region name with markup shows its characters in the heading and the page title, not markup.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task RegionIslandsRegionNameWithMarkupShowsCharacters()
    {
        // Arrange
        const string name = "<b>Latium</b> & <i>co</i>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.RegionEntry(Session, 900001, name, name));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))));

        var head = host.Context.Render<HeadOutlet>();

        // Act
        var page = RenderSession(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        Assert.AreEqual(name, page.Find("h1").TextContent.Trim(), "The heading should show the region name's characters");
        Assert.IsEmpty(page.FindAll("h1 b, h1 i"), "The heading should not render the region name as markup");
        Assert.AreEqual($"Censio – {name}", head.Find("title").TextContent, "The page title should show the region name's characters");
        Assert.IsEmpty(head.FindAll("title b, title i"), "The page title should not render the region name as markup");
    }

    /// <summary>
    /// A session the profile's view has no region for, or a malformed session, shows the not-found text under the
    /// regions heading, without a table, without the as-of line and without echoing the address.
    /// </summary>
    /// <param name="session">The session segment of the address</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow("9999")]
    [DataRow("x7q")]
    public async Task RegionIslandsUnknownOrMalformedSessionShowsNotFound(string session)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))));

        var head = host.Context.Render<HeadOutlet>();

        // Act
        var page = host.Render<RegionIslands>(UiLanguage.English,
                                              parameters => parameters.Add(islands => islands.Profile, _profile.ToString())
                                                                      .Add(islands => islands.Session, session));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("Not found.", PageTestHost.Text(page), "An unknown or malformed session should show the not-found text"), PageTestHost.WaitBound);

        Assert.AreEqual("Regions", page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.AreEqual("Censio – Regions", head.Find("title").TextContent, "The page title should be the regions title");
        Assert.IsEmpty(page.FindAll("table"), "An unknown or malformed session should show no table");
        Assert.DoesNotContain("As of", PageTestHost.Text(page), "A page that is not found should show no as-of line");
        Assert.DoesNotContain(session, PageTestHost.Text(page), "The page should not echo the address");
    }

    /// <summary>
    /// A tick of another profile does not make the island list read again; a later catalog notice does.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionIslandsTickOfOtherProfileReadsNothing()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_profile,
                     new ProfileStateRead
                     {
                         State = CreateState(),
                         Failure = null
                     });

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = RenderSession(host, UiLanguage.English);

        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_otherProfile, 10, PageTestHost.Island(OtherSession, 1, "Other", PageTestHost.Entry(1, 1f, 1f, 0.5f, 7, 100f))));
        await host.StoreCatalogAsync(PageTestHost.RegionEntry(Session, 900001, "Latium", "Latium"));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, source.Reads, "The catalog notice should cause one more read"), PageTestHost.WaitBound);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect($"Alpha|1|{Dash}|1|0"), PageTestHost.Describe(page), "The shown data should stay unchanged"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual([_profile, _profile], source.Reads.ToList(), "Only the first read and the catalog's should read, never the other profile's tick");
    }

    /// <summary>
    /// Each island of the region gets the sparkline of its buildings at each point of the window of the latest tick and the
    /// arrow of its direction; the one read asks for the region's islands over the fixed four hours, at most 240 points.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task RegionIslandsTrendColumnDrawsEachIsland()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       IslandsTrend = CreateIslandsTrend(new Dictionary<HistoryIslandKey, long[]>
                                                         {
                                                             [_alpha] = [1, 2, 3],
                                                             [_beta] = [5, 5, 4]
                                                         })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 2, "beta", PageTestHost.Entry(1, 1f, 2f, -1f, 4, 50f)),
                                                     PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 3, 100f)),
                                                     PageTestHost.Island(OtherSession, 1, "Other", PageTestHost.Entry(1, 1f, 1f, 0.5f, 7, 100f))));

        // Act
        var page = RenderSession(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, page.FindAll(SparklineSelector), "Each island of the region should get a sparkline"), PageTestHost.WaitBound);

        var query = fake.IslandsQueries[0];

        Assert.AreSequenceEqual(PageTestHost.Expect(ExpectedPath(1, 2, 3), ExpectedPath(5, 5, 4)), Paths(page), "Each island's sparkline should be its buildings at each point of the window");
        Assert.AreSequenceEqual(PageTestHost.Expect("Rising", "Falling"), ArrowNames(page), "Each island's arrow should follow its buildings");
        Assert.AreEqual("Last 4 hours up to the latest tick", page.FindAll("thead th")[TrendCell].GetAttribute("title"), "The trend heading should name the window as its tooltip");
        Assert.HasCount(1, fake.IslandsQueries, "The trends of the island list should be one read");
        Assert.AreEqual(_profile, query.ProfileId, "The read should be of the page's profile");
        Assert.AreSequenceEqual(PageTestHost.Expect("3245/1/0", "3245/2/0"), Describe(query.Islands), "The read should ask for the region's islands only");
        Assert.AreEqual("2026-11-13T08:00:00.0000000Z", query.RangeStart.UtcDateTime.ToString("O", CultureInfo.InvariantCulture), "The window should start at the hour four hours before the latest tick");
        Assert.AreEqual(_latestTick.AddTicks(1), query.RangeEnd, "The window should end just after the latest tick");
        Assert.AreEqual(TrendRange.SparklineMaxPoints, query.MaxPoints, "The read should ask for the newest 240 points at most");
    }

    /// <summary>
    /// An island the latest tick lacks keeps its dashes for the figures and still gets its sparkline from the history.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task RegionIslandsTrendShownForIslandLatestTickLacks()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       IslandsTrend = CreateIslandsTrend(new Dictionary<HistoryIslandKey, long[]>
                                                         {
                                                             [_beta] = [3, 2, 1]
                                                         })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     -10,
                                                     PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, "beta", PageTestHost.Entry(1, 1f, 2f, -1f, 3, 50f))),
                                   PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 2, 100f))));

        // Act
        var page = RenderSession(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(SparklineSelector), "The island the latest tick lacks should get a sparkline"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect($"Alpha|2|{Dash}|1|0", $"beta|{Dash}|↓|{Dash}|{Dash}"), PageTestHost.Describe(page), "The island the latest tick lacks should keep its dashes and get its trend");
        Assert.AreSequenceEqual(PageTestHost.Expect(string.Empty, ExpectedPath(3, 2, 1)), Paths(page), "The sparkline should be the island's buildings from the history");
        Assert.AreSequenceEqual(PageTestHost.Expect("3245/1/0", "3245/2/0"), Describe(fake.IslandsQueries[0].Islands), "The read should ask for the island the latest tick lacks too");
    }

    /// <summary>
    /// A failed trend read shows a dash in every trend cell and the line of the failure under the table.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionIslandsFailedTrendReadShowsDashAndLine()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       IslandsFailure = new InvalidOperationException("The history is gone")
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, "beta", PageTestHost.Entry(1, 1f, 2f, -1f, 3, 50f))));

        // Act
        var page = RenderSession(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(Dash, Dash), TrendTexts(page), "Every trend cell should show a dash after a failed read"), PageTestHost.WaitBound);

        Assert.Contains(TrendsReadFailedText, page.FindAll("p").Select(paragraph => paragraph.TextContent.Trim()).ToList(), "The line of the failure should show under the table");
        Assert.AreSequenceEqual(PageTestHost.Expect($"Alpha|1|{Dash}|1|0", $"beta|3|{Dash}|1|1"), PageTestHost.Describe(page), "The figures should still show");
    }

    /// <summary>
    /// A tick of another profile reads no trends and leaves the shown sparkline.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionIslandsTickOfOtherProfileReadsNoTrends()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       IslandsTrend = CreateIslandsTrend(new Dictionary<HistoryIslandKey, long[]>
                                                         {
                                                             [_alpha] = [1, 2, 3]
                                                         })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 3, 100f))));

        var page = RenderSession(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(SparklineSelector), "The sparkline should be drawn"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_otherProfile, 120, PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 7, 100f))));

        // Assert
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual(1, fake.RowTrendCallCount, "A tick of another profile should read no trends");
        Assert.AreSequenceEqual(PageTestHost.Expect(ExpectedPath(1, 2, 3)), Paths(page), "The shown sparkline should stay");
    }

    /// <summary>
    /// A theme switch in the frame redraws the sparklines in the new theme's colour without a read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionIslandsThemeSwitchRedrawsTrendsWithoutRead()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       IslandsTrend = CreateIslandsTrend(new Dictionary<HistoryIslandKey, long[]>
                                                         {
                                                             [_alpha] = [1, 2, 3]
                                                         })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 3, 100f))));

        var layout = host.Context.Render<MainLayout>(parameters => parameters.AddCascadingValue(UiTheme.Light)
                                                                             .AddCascadingValue(UiLanguage.English)
                                                                             .Add(frame => frame.Body, RenderSessionBody));

        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(TrendPalette.Sparkline(UiTheme.Light)), Strokes(layout), "The sparkline should take the light theme's colour first"), PageTestHost.WaitBound);

        // Act
        await layout.Find("button[aria-label='Switch to the dark theme']").ClickAsync(new MouseEventArgs());

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(TrendPalette.Sparkline(UiTheme.Dark)), Strokes(layout), "The sparkline should take the dark theme's colour after the switch"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreSequenceEqual(PageTestHost.Expect(ExpectedPath(1, 2, 3)), Paths(layout), "The sparkline should stay drawn");
        Assert.AreEqual(1, fake.RowTrendCallCount, "A theme switch should read no trends");
    }

    /// <summary>
    /// A stored tick updates the figures of the island list while the trend read is held.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionIslandsStoredTickUpdatesFiguresWhileTrendReadHeld()
    {
        // Arrange
        var fake = new FakeHistoryTrends();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))));

        fake.HoldRowTrends();

        var page = RenderSession(host, UiLanguage.English);

        await fake.WaitForRowTrendCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|1||1|0"), PageTestHost.Describe(page), "The figures should show while the trend read is held"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 120, PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 2, 100f))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|2||1|0"), PageTestHost.Describe(page), "The figures of the new tick should show while the trend read is held"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A change of the region or the profile in the address cancels the held trend read of the earlier address and reads the
    /// trends of the new one, whose sparkline is drawn.
    /// </summary>
    /// <param name="profile">The profile of the new address</param>
    /// <param name="session">The session of the new address</param>
    /// <param name="expectedIsland">The island the new read asks for</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow("11111111-1111-4111-8111-111111111111", "6627", "6627/1/0", DisplayName = "Other region")]
    [DataRow("22222222-2222-4222-8222-222222222222", "3245", "3245/3/0", DisplayName = "Other profile")]
    public async Task RegionIslandsAddressChangeCancelsTrendReadAndReadsNewAddress(string profile, string session, string expectedIsland)
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       IslandsTrend = CreateIslandsTrend(new Dictionary<HistoryIslandKey, long[]>
                                                         {
                                                             [_alpha] = [3, 2, 1],
                                                             [new HistoryIslandKey(OtherSession, 1, 0)] = [1, 2, 3],
                                                             [new HistoryIslandKey(Session, 3, 0)] = [1, 2, 3]
                                                         })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f)),
                                                     PageTestHost.Island(OtherSession, 1, "Other", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))),
                                   PageTestHost.Tick(_otherProfile, 0, PageTestHost.Island(Session, 3, "Gamma", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))));

        fake.HoldRowTrends();

        var page = RenderSession(host, UiLanguage.English);

        await fake.WaitForRowTrendCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        page.Render(parameters => parameters.Add(component => component.Profile, profile)
                                            .Add(component => component.Session, session));

        // Assert
        await fake.WaitForCancelledAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);
        await fake.WaitForRowTrendCallsAsync(2, PageTestHost.WaitBound, TestContext.CancellationToken);

        fake.ReleaseRowTrends();

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(ExpectedPath(1, 2, 3)), Paths(page), "The sparkline of the new address should be drawn"), PageTestHost.WaitBound);

        var query = fake.IslandsQueries[1];

        Assert.AreEqual(Guid.Parse(profile), query.ProfileId, "The new read should be of the new address's profile");
        Assert.AreSequenceEqual(PageTestHost.Expect(expectedIsland), Describe(query.Islands), "The new read should ask for the islands of the new address");
        Assert.HasCount(2, fake.IslandsQueries, "The address change should read the trends once more");
        Assert.AreEqual(1, fake.CancelledCount, "Only the trend read of the earlier address should be cancelled");
    }

    /// <summary>
    /// A change of the address to a region the profile lacks cancels the held trend read of the earlier address at once and
    /// reads no trends.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionIslandsAddressOfUnknownRegionCancelsTrendRead()
    {
        // Arrange
        var fake = new FakeHistoryTrends();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))));

        fake.HoldRowTrends();

        var page = RenderSession(host, UiLanguage.English);

        await fake.WaitForRowTrendCallsAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        page.Render(parameters => parameters.Add(component => component.Session, "9999"));

        // Assert
        await fake.WaitForCancelledAsync(1, PageTestHost.WaitBound, TestContext.CancellationToken);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual(1, fake.CancelledCount, "The trend read of the earlier address should be cancelled once");
        Assert.AreEqual(1, fake.RowTrendCallCount, "An address of a region the profile lacks should read no trends");
        Assert.IsEmpty(page.FindAll(SparklineSelector), "An address of a region the profile lacks should draw no sparkline");
    }

    /// <summary>
    /// The island list's last column counts the routes that stop at each island, a route once; a number above 0 links to
    /// the island's list of routes and 0 is plain text.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="header">The heading of the column</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, "Trade routes")]
    [DataRow(UiLanguage.German, "Handelsrouten")]
    public async Task RegionIslandsTradeRoutesColumnShowsLinkedCount(UiLanguage language, string header)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreTwoIslandsAsync(host);
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, CreateStation(Session, 1), CreateStation(OtherSession, 1), CreateStation(Session, 1)), CreateRoute(2, CreateStation(Session, 1)));

        // Act
        var page = RenderSession(host, language);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("2", "0"), LastCells(page), "Each island should show its number of routes"), PageTestHost.WaitBound);

        Assert.AreEqual(header, PageTestHost.Headers(page)[^1], "The routes column should be the last");
        Assert.AreEqual($"/profiles/{_profile}/islands/3245/1/0#trade-routes", page.FindAll("tbody tr")[0].QuerySelectorAll("td")[^1].QuerySelector("a")?.GetAttribute("href"), "A number above 0 should link to the island's routes");
        Assert.IsNull(page.FindAll("tbody tr")[1].QuerySelectorAll("td")[^1].QuerySelector("a"), "0 should be plain text");
    }

    /// <summary>
    /// Without trade routes the island list has no column of routes.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionIslandsWithoutTradeRoutesShowsNoColumn()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreTwoIslandsAsync(host);

        // Act
        var page = RenderSession(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 2, PageTestHost.WaitBound);

        Assert.DoesNotContain("Trade routes", PageTestHost.Headers(page), "There should be no column of routes");
        Assert.AreEqual("Goods in deficit", PageTestHost.Headers(page)[^1], "The goods in deficit should be the last column");
    }

    /// <summary>
    /// A new set of trade routes updates the number without a reload and without reading trends.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionIslandsTradeRoutesMessageUpdatesCountWithoutTrendRead()
    {
        // Arrange
        var fake = new FakeHistoryTrends
                   {
                       IslandsTrend = CreateIslandsTrend(new Dictionary<HistoryIslandKey, long[]>
                                                         {
                                                             [_alpha] = [1, 2, 3]
                                                         })
                   };

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: fake);

        await StoreTwoIslandsAsync(host);
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(10), CreateRoute(1, CreateStation(Session, 1)));

        var page = RenderSession(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("1", "0"), LastCells(page), "The first set should be counted"), PageTestHost.WaitBound);
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(SparklineSelector), "The sparkline should be drawn"), PageTestHost.WaitBound);

        // Act
        await host.StoreRoutesAsync(_profile, _latestTick.AddSeconds(20), CreateRoute(1, CreateStation(Session, 2)), CreateRoute(2, CreateStation(Session, 2)));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("0", "2"), LastCells(page), "The new set should be counted"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreEqual(1, fake.CallCount, "A trade-routes message should read no trends");
    }

    /// <summary>
    /// The goods in deficit of an island leave out a deficit the trade routes cover.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task RegionIslandsCountsOnlyUncoveredDeficits()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(CoverageScenario.Tick(_profile, 0, 2f));
        await CoverageScenario.StoreRouteAsync(host, _profile);

        // Act
        var page = RenderSession(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Isle A|0", FirstIslandDeficits(page), "The covered deficit should not count"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An open island list follows a new set of trade routes and a new tick that change what is covered.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    public async Task RegionIslandsCoverageFollowsTradeRoutesAndTick()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(CoverageScenario.Tick(_profile, 0, 2f));

        var page = RenderSession(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("Isle A|1", FirstIslandDeficits(page), "Without routes the deficit should count"), PageTestHost.WaitBound);

        // Act
        await CoverageScenario.StoreRouteAsync(host, _profile);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Isle A|0", FirstIslandDeficits(page), "The new routes should cover the deficit"), PageTestHost.WaitBound);

        await host.StoreTicksAsync(CoverageScenario.Tick(_profile, 10, 0.5f));

        await page.WaitForAssertionAsync(() => Assert.AreEqual("Isle A|1", FirstIslandDeficits(page), "The new tick should end the coverage"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Creates an islands trend of points two minutes apart that end at the latest tick, each with the buildings of every
    /// island at its index.
    /// </summary>
    /// <param name="buildings">The buildings of each island, one per point</param>
    /// <returns>The trend</returns>
    private static HistoryTrend<HistoryIslandsPoint> CreateIslandsTrend(Dictionary<HistoryIslandKey, long[]> buildings)
    {
        var count = buildings.Values.Max(values => values.Length);

        return new HistoryTrend<HistoryIslandsPoint>
               {
                   Points = [
                                .. Enumerable.Range(0, count).Select(index => new HistoryIslandsPoint
                                                                              {
                                                                                  Time = PointTime(index, count),
                                                                                  IsHourly = false,
                                                                                  Buildings = buildings.ToDictionary(pair => pair.Key, pair => pair.Value[index])
                                                                              })
                            ],
                   TotalCount = count
               };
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
    /// Gives the path of the sparkline of buildings at the points of <see cref="CreateIslandsTrend" /> over the window of
    /// the latest tick.
    /// </summary>
    /// <param name="buildings">The buildings, one per point</param>
    /// <returns>The path, or an empty text when the buildings give none</returns>
    private static string ExpectedPath(params long[] buildings)
    {
        var samples = buildings.Select((count, index) => new SparklineSample(PointTime(index, buildings.Length), false, count)).ToList();

        return SparklineBuilder.Build(samples, TrendRange.ForSparklines(_latestTick), BuildingsDecimals)?.Path ?? string.Empty;
    }

    /// <summary>
    /// Describes island keys as <c>session/island/area</c>, ordered.
    /// </summary>
    /// <param name="islands">The island keys</param>
    /// <returns>The descriptions</returns>
    private static List<string> Describe(IEnumerable<HistoryIslandKey> islands)
    {
        return [.. islands.Select(island => string.Create(CultureInfo.InvariantCulture, $"{island.SessionGuid}/{island.IslandId}/{island.AreaIndex}")).Order(StringComparer.Ordinal)];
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
    /// Gives the stroke colour of the sparkline of each trend cell, an empty text for a cell without one.
    /// </summary>
    /// <typeparam name="TComponent">The type of the rendered component</typeparam>
    /// <param name="component">The rendered component</param>
    /// <returns>The colours</returns>
    private static List<string> Strokes<TComponent>(IRenderedComponent<TComponent> component)
        where TComponent : IComponent
    {
        return [.. TrendCells(component).Select(cell => cell.QuerySelector("svg path")?.GetAttribute("stroke") ?? string.Empty)];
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
    /// Renders the island list of the shown region as the body of the frame.
    /// </summary>
    /// <param name="builder">The render tree builder</param>
    private static void RenderSessionBody(RenderTreeBuilder builder)
    {
        builder.OpenComponent<RegionIslands>(0);
        builder.AddComponentParameter(1, nameof(RegionIslands.Profile), _profile.ToString());
        builder.AddComponentParameter(2, nameof(RegionIslands.Session), "3245");
        builder.CloseComponent();
    }

    /// <summary>
    /// Renders the island list of the shown region.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<RegionIslands> RenderSession(PageTestHost host, UiLanguage language)
    {
        return host.Render<RegionIslands>(language,
                                          parameters => parameters.Add(page => page.Profile, _profile.ToString())
                                                                  .Add(page => page.Session, "3245"));
    }

    /// <summary>
    /// Gives the name and the goods in deficit of the first island row.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The text, empty while there is no row</returns>
    private static string FirstIslandDeficits(IRenderedComponent<RegionIslands> page)
    {
        var rows = page.FindAll("tbody tr");
        var cells = rows.Count > 0 ? rows[0].QuerySelectorAll("td") : null;

        return cells is null ? string.Empty : $"{cells[0].TextContent.Trim()}|{cells[4].TextContent.Trim()}";
    }

    /// <summary>
    /// Creates a state of the profile with one island <c>Alpha</c> in the shown region.
    /// </summary>
    /// <returns>The state</returns>
    private static StoredProfileState CreateState()
    {
        return new StoredProfileState
               {
                   LatestTradeRoutes = null,
                   Profile = new StoredProfile
                             {
                                 Id = _profile,
                                 Name = "First"
                             },
                   LatestTick = PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))),
                   Islands = [
                                 new StoredIsland
                                 {
                                     SessionGuid = Session,
                                     IslandId = 1,
                                     AreaIndex = 0,
                                     Name = "Alpha"
                                 }
                             ]
               };
    }

    /// <summary>
    /// Gives the texts of the last cell of each body row.
    /// </summary>
    /// <param name="page">The page</param>
    /// <returns>The texts</returns>
    private static List<string> LastCells(IRenderedComponent<RegionIslands> page)
    {
        return [.. PageTestHost.Rows(page).Select(cells => cells[^1])];
    }

    /// <summary>
    /// Creates a route with stations and no problem.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="stations">The stations</param>
    /// <returns>The route</returns>
    private static ContractTradeRoute CreateRoute(int id, params ContractTradeRouteStation[] stations)
    {
        return new ContractTradeRoute
               {
                   Id = id,
                   Name = "Route",
                   Folder = "F",
                   MajorProblems = 0,
                   MinorProblems = 0,
                   Ships = 1,
                   LostShips = 0,
                   Stations = stations
               };
    }

    /// <summary>
    /// Creates a station in area 0 without goods.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="islandId">The island ID</param>
    /// <returns>The station</returns>
    private static ContractTradeRouteStation CreateStation(int sessionGuid, byte islandId)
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
    /// Stores a tick with the islands <c>Alpha</c> and <c>beta</c> of the shown region.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>A task that completes when the tick is stored</returns>
    private static Task StoreTwoIslandsAsync(PageTestHost host)
    {
        return host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                      0,
                                                      PageTestHost.Island(Session, 1, "Alpha", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f)),
                                                      PageTestHost.Island(Session, 2, "beta", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f))));
    }

    #endregion // Methods
}