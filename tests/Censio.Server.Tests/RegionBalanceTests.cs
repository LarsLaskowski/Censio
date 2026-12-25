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

using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the goods balance of a region, <see cref="RegionBalance" />.
/// </summary>
[TestClass]
public sealed class RegionBalanceTests
{
    #region Constants

    /// <summary>
    /// The text of a cell without a value or without an island.
    /// </summary>
    private const string Dash = "–";

    /// <summary>
    /// The profile of the tests in the form the addresses carry.
    /// </summary>
    private const string ProfileText = "11111111-1111-4111-8111-111111111111";

    /// <summary>
    /// The smallest session GUID of the region <c>Latium</c>.
    /// </summary>
    private const int Session = 3245;

    /// <summary>
    /// The second session GUID of the region <c>Latium</c> when the catalog merges both.
    /// </summary>
    private const int SecondSession = 3246;

    /// <summary>
    /// The session GUID of another region.
    /// </summary>
    private const int OtherSession = 6627;

    /// <summary>
    /// The region GUID the catalog gives both sessions of <c>Latium</c>.
    /// </summary>
    private const int LatiumGuid = 900001;

    /// <summary>
    /// The name of the profile of the tests.
    /// </summary>
    private const string ProfileName = "Rome";

    /// <summary>
    /// The name of the first island of most tests.
    /// </summary>
    private const string Alpha = "Alpha";

    /// <summary>
    /// The name of the second island of most tests.
    /// </summary>
    private const string Beta = "Beta";

    /// <summary>
    /// The selector of the body rows.
    /// </summary>
    private const string RowSelector = "tbody tr";

    /// <summary>
    /// The index of the good's cell in a row.
    /// </summary>
    private const int GoodCell = 1;

    /// <summary>
    /// The index of the region delta's cell in a row.
    /// </summary>
    private const int DeltaCell = 4;

    /// <summary>
    /// The index of the status cell in a row.
    /// </summary>
    private const int StatusCell = 5;

    /// <summary>
    /// The index of the cell of the islands in deficit in a row.
    /// </summary>
    private const int DeficitCell = 6;

    /// <summary>
    /// The index of the cell of the islands in surplus in a row.
    /// </summary>
    private const int SurplusCell = 7;

    /// <summary>
    /// How long the test waits to see that nothing changes, in milliseconds.
    /// </summary>
    private const int NegativeWaitMilliseconds = 400;

    /// <summary>
    /// The not-found text in English.
    /// </summary>
    private const string NotFoundText = "Not found.";

    /// <summary>
    /// The state of a page waiting for its read, in <see cref="RegionBalanceStatusTextShowsRegionsHeading" />.
    /// </summary>
    private const string LoadingState = "Loading";

    /// <summary>
    /// The state of a page after a failed read, in <see cref="RegionBalanceStatusTextShowsRegionsHeading" />.
    /// </summary>
    private const string FailedState = "Failed";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The profile of the tests.
    /// </summary>
    private static readonly Guid _profile = new(ProfileText);

    /// <summary>
    /// Another profile.
    /// </summary>
    private static readonly Guid _otherProfile = new("22222222-2222-4222-8222-222222222222");

    /// <summary>
    /// The receive time of the tick at second 0.
    /// </summary>
    private static readonly DateTimeOffset _baseReceiveTime = new(2026, 11, 13, 12, 0, 0, TimeSpan.Zero);

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RegionBalanceTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public RegionBalanceTests(TestContext testContext)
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
    /// The page of a region shows the heading and tab title <c>Goods balance</c>, the line <c>&lt;region&gt; · &lt;profile&gt;</c>
    /// with the region linking to its island list, the banner, the as-of time of the latest tick, and the table with the
    /// columns of the spec: S2's good with island A at <c>-2.00</c> and B at <c>+3.00</c> shows the raw sums, the region delta
    /// <c>+1.00</c>, <c>Coverable</c> and each island under its cell.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The heading of the spec</param>
    /// <param name="regionLine">The line under the heading</param>
    /// <param name="headers">The header texts, joined by <c>|</c></param>
    /// <param name="row">The cell texts of the row, joined by <c>|</c></param>
    /// <param name="banner">The Companion banner in the language shown</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC2")]
    [DataRow(UiLanguage.English, "Goods balance", "Latium · Rome", "|Good|Production|Consumption|Delta|Status|Islands in deficit|Islands in surplus", "|Good 7|5.00|4.00|+1.00|Coverable|Alpha (-2.00)|Beta (+3.00)", "The Companion is not connected.")]
    [DataRow(UiLanguage.German, "Warenbilanz", "Latium DE · Rome", "|Ware|Produktion|Verbrauch|Delta|Status|Inseln im Defizit|Inseln im Überschuss", "|Ware 7|5,00|4,00|+1,00|Ausgleichbar|Alpha (-2,00)|Beta (+3,00)", "Der Companion ist nicht verbunden.")]
    public async Task RegionBalanceRenderShowsHeadingRegionLineAndAsOf(UiLanguage language, string heading, string regionLine, string headers, string row, string banner)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreProfileAsync(_profile, ProfileName);
        await StoreLatiumCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, -10, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 9f, 9f, 9f, 1, 100f))),
                                   PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 3f, -2f, 1, 100f)), PageTestHost.Island(SecondSession, 1, Beta, PageTestHost.Entry(7, 4f, 1f, 3f, 1, 100f))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 1, PageTestHost.WaitBound);

        var line = page.FindAll("p").First(paragraph => paragraph.QuerySelector("a") is not null);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should be the goods balance's");
        Assert.AreEqual($"Censio – {heading}", TabTitle(host, page), "The tab title should name the goods balance");
        Assert.AreEqual(regionLine, Normalize(line.TextContent), "The line under the heading should name the region and the profile");
        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{Session}", line.QuerySelector("a")?.GetAttribute("href"), "The region should link to its island list");
        Assert.AreEqual(banner, page.Find(".mud-alert").TextContent.Trim(), "The page should show the Companion banner in the language shown");
        Assert.AreEqual(_baseReceiveTime, page.FindComponent<DataStatus>().Instance.AsOf, "The as-of time should be the latest tick's");
        Assert.AreEqual(headers, string.Join('|', PageTestHost.Headers(page)), "The table should have the spec's columns in order, the icon column unlabelled");
        Assert.AreSequenceEqual(PageTestHost.Expect(row), Describe(page), "The row should show the latest tick's sums, the status and the islands of each cell");
    }

    /// <summary>
    /// The page offers no <c>Delete history</c> button, and the navigation of the frame holds, beside its four entries, the
    /// open group of the page's region with its button and five entries, one of them leading to the goods balance.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task RegionBalanceRenderShowsNoDeleteButton()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreLatiumCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 3f, -2f, 1, 100f))));

        host.Context.Services.GetRequiredService<BunitNavigationManager>().NavigateTo($"/profiles/{ProfileText}/sessions/{Session}/balance");

        // Act
        var layout = host.Context.Render<MainLayout>(parameters => parameters.AddCascadingValue(UiTheme.Light)
                                                                             .AddCascadingValue(UiLanguage.English)
                                                                             .Add(frame => frame.Body, RenderBalanceBody));

        // Assert
        await layout.WaitForStateAsync(() => layout.FindAll(RowSelector).Count == 1, PageTestHost.WaitBound);

        await layout.WaitForAssertionAsync(() => Assert.HasCount(10, layout.FindAll(".mud-nav-link"), "The navigation should hold its four entries, the region's button and its five entries"), PageTestHost.WaitBound);

        var navigation = layout.FindAll(".mud-nav-link").Select(link => link.GetAttribute("href") ?? string.Empty).ToList();

        Assert.IsEmpty(layout.FindAll("button").Where(button => button.TextContent.Trim() == "Delete history").ToList(), "The page should offer no Delete history button");
        Assert.HasCount(1, navigation.Where(link => link.EndsWith("/balance", StringComparison.Ordinal)).ToList(), "The group of the page's region should hold one entry of the goods balance");
    }

    /// <summary>
    /// The address of any session of the region shows the region's page: the larger session GUID of <c>Latium</c> shows the
    /// same heading, region link and rows as the smallest.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task RegionBalanceOtherSessionOfRegionShowsSameRegion()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreLatiumCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 3f, -2f, 1, 100f)), PageTestHost.Island(SecondSession, 1, Beta, PageTestHost.Entry(7, 4f, 1f, 3f, 1, 100f)), PageTestHost.Island(OtherSession, 1, "Other", PageTestHost.Entry(8, 1f, 1f, -5f, 1, 100f))));

        // Act
        var page = Render(host, UiLanguage.English, SecondSession);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 1, PageTestHost.WaitBound);

        Assert.AreEqual("Goods balance", page.Find("h1").TextContent.Trim(), "Any session of the region should show the region's page");
        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{Session}", RegionLink(page), "The region should link to the island list of its smallest session");
        Assert.AreSequenceEqual(PageTestHost.Expect("|Good 7|5.00|4.00|+1.00|Coverable|Alpha (-2.00)|Beta (+3.00)"), Describe(page), "The page should show the rows of the region, not of another");
    }

    /// <summary>
    /// A change of the address from region A's page to region B's never shows A's table under B's address: while B's read is
    /// in flight the page shows the loading text without a table, and afterwards B's rows and B's region link.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task RegionBalanceAddressChangeToOtherRegionShowsOtherRegion()
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        var state = CreateState(PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 1f, -1f, 1, 100f)), PageTestHost.Island(OtherSession, 1, Beta, PageTestHost.Entry(8, 1f, 1f, 2f, 1, 100f)));

        source.Hold(state);
        source.Store(_profile, StoredRead(state));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("|Good 7|1.00|1.00|-1.00|Deficit|Alpha (-1.00)|–"), Describe(page), "Region A's page should show its row first"), PageTestHost.WaitBound);

        source.EvictOnCheck(_profile);

        // Act
        page.Render(parameters => parameters.Add(balance => balance.Session, OtherSession.ToString(CultureInfo.InvariantCulture)));

        // Assert
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.Contains("Loading…", PageTestHost.Text(page), "While region B's read is in flight the page should show the loading text"), PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("table"), "While region B's read is in flight the page should show no table of region A");

        source.ReleaseReads();

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("|Good 8|1.00|1.00|+2.00|Surplus|–|Beta (+2.00)"), Describe(page), "After the read the page should show region B's row"), PageTestHost.WaitBound);

        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{OtherSession}", RegionLink(page), "The region line should link to region B");
    }

    /// <summary>
    /// The status reads by its word, <c>Deficit</c> in the error colour, <c>Coverable</c> in the text colour and <c>Surplus</c>
    /// in the success colour, and the region delta takes the colour of its sign; the rows are ordered by status.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="statuses">The status words of the rows, joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, "Deficit|Coverable|Surplus")]
    [DataRow(UiLanguage.German, "Defizit|Ausgleichbar|Überschuss")]
    public async Task RegionBalanceRenderStatusTakesItsColour(UiLanguage language, string statuses)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(3, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(1, 1f, 1f, -3f, 1, 100f), PageTestHost.Entry(2, 1f, 1f, -2f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, Beta, PageTestHost.Entry(1, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(2, 1f, 1f, 3f, 1, 100f))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 3, PageTestHost.WaitBound);

        Assert.AreEqual(statuses, string.Join('|', CellTexts(page, StatusCell)), "Each row should read its status by its word, ordered by status");
        Assert.AreEqual("error|none|success", string.Join('|', CellColours(page, StatusCell)), "Deficit should take the error colour, Coverable the text colour, Surplus the success colour");
        Assert.AreEqual("error|success|success", string.Join('|', CellColours(page, DeltaCell)), "The region delta should take the colour of its sign");
    }

    /// <summary>
    /// Each island cell lists its islands as <c>&lt;name&gt; (&lt;delta&gt;)</c>, the most negative first under deficit, each
    /// name a link to the good's page on that island and an empty name shown as the unnamed text; of eleven islands in
    /// deficit ten show, then <c>+1 more</c>; a cell without an island shows a dash.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="deficits">The text of the cell of the islands in deficit of the first row</param>
    /// <param name="surpluses">The text of the cell of the islands in surplus of the first row</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English, "Unnamed island (-11.00), Isle 10 (-10.00), Isle 9 (-9.00), Isle 8 (-8.00), Isle 7 (-7.00), Isle 6 (-6.00), Isle 5 (-5.00), Isle 4 (-4.00), Isle 3 (-3.00), Isle 2 (-2.00) +1 more", "Isle 12 (+100.00)")]
    [DataRow(UiLanguage.German, "Unbenannte Insel (-11,00), Isle 10 (-10,00), Isle 9 (-9,00), Isle 8 (-8,00), Isle 7 (-7,00), Isle 6 (-6,00), Isle 5 (-5,00), Isle 4 (-4,00), Isle 3 (-3,00), Isle 2 (-2,00) +1 weitere", "Isle 12 (+100,00)")]
    public async Task RegionBalanceRenderIslandCellsLinkGoodPages(UiLanguage language, string deficits, string surpluses)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, CreateCellIslands()));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 2, PageTestHost.WaitBound);

        var rows = Rows(page);
        var links = page.FindAll(RowSelector)[0].QuerySelectorAll("td")[DeficitCell].QuerySelectorAll("a").Select(link => link.GetAttribute("href") ?? string.Empty).ToList();

        Assert.AreEqual(deficits, rows[0][DeficitCell], "The cell should list the ten most negative islands, then the count of the others");
        Assert.AreEqual(surpluses, rows[0][SurplusCell], "The cell should list the island in surplus with its delta");
        Assert.AreSequenceEqual(ExpectedGoodLinks(7, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2), links, "Each shown island's name should link to the good's page on that island");
        Assert.AreEqual(Dash, rows[1][DeficitCell], "A cell without an island should show a dash");
    }

    /// <summary>
    /// The rows are ordered by status (<c>Deficit</c>, <c>Coverable</c>, <c>Surplus</c>), within a status by rounded region delta,
    /// the most negative first for <c>Deficit</c> and the largest first otherwise, then by shown name with letter case
    /// ignored, then by product GUID.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionBalanceRenderOrdersRowsByStatusDeltaAndName()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Dfew", "Dfew", null),
                                     PageTestHost.GoodEntry(2, "Dmany", "Dmany", null),
                                     PageTestHost.GoodEntry(3, "Csmall", "Csmall", null),
                                     PageTestHost.GoodEntry(4, "Cbig", "Cbig", null),
                                     PageTestHost.GoodEntry(5, "beta", "beta", null),
                                     PageTestHost.GoodEntry(6, "Alpha", "Alpha", null),
                                     PageTestHost.GoodEntry(7, "Zeta", "Zeta", null),
                                     PageTestHost.GoodEntry(21, "Same", "Same", null),
                                     PageTestHost.GoodEntry(20, "Same", "Same", null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(1, 1f, 1f, -1f, 1, 100f), PageTestHost.Entry(2, 1f, 1f, -3f, 1, 100f), PageTestHost.Entry(3, 1f, 1f, -1f, 1, 100f), PageTestHost.Entry(4, 1f, 1f, -1f, 1, 100f)),
                                                     PageTestHost.Island(Session,
                                                                         2,
                                                                         Beta,
                                                                         PageTestHost.Entry(21, 2f, 1f, 1f, 1, 100f),
                                                                         PageTestHost.Entry(3, 1f, 1f, 2f, 1, 100f),
                                                                         PageTestHost.Entry(4, 1f, 1f, 3f, 1, 100f),
                                                                         PageTestHost.Entry(5, 1f, 1f, 1f, 1, 100f),
                                                                         PageTestHost.Entry(6, 1f, 1f, 1f, 1, 100f),
                                                                         PageTestHost.Entry(7, 1f, 1f, 5f, 1, 100f),
                                                                         PageTestHost.Entry(20, 1f, 1f, 1f, 1, 100f))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 9, PageTestHost.WaitBound);

        string[] expected = ["Dmany 1.00", "Dfew 1.00", "Cbig 2.00", "Csmall 2.00", "Zeta 1.00", "Alpha 1.00", "beta 1.00", "Same 1.00", "Same 2.00"];

        Assert.AreSequenceEqual(expected, [.. Rows(page).Select(cells => $"{cells[GoodCell]} {cells[GoodCell + 1]}")], "The rows should be ordered by status, rounded region delta, name ignoring case and GUID");
    }

    /// <summary>
    /// With more than 500 goods to list, 500 rows show and the line of the count follows the table.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The line of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "Showing 500 of 501 goods.")]
    [DataRow(UiLanguage.German, "500 von 501 Waren angezeigt.")]
    public async Task RegionBalanceRenderShowsCapLine(UiLanguage language, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, [.. Enumerable.Range(1, 501).Select(guid => PageTestHost.Entry(guid, 1f, 1f, 1f, 1, 100f))])));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 500, PageTestHost.WaitBound);

        Assert.Contains(expected, page.FindAll("p").Select(paragraph => paragraph.TextContent.Trim()).ToList(), "The line of the count should follow the table");
    }

    /// <summary>
    /// A good the catalog lacks is named by the fallback of the language without an icon, a good whose icon is not stored
    /// shows none, a good with a stored icon shows it, and a region without a catalog entry is named as on the island list.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="names">The good names in row order, joined by <c>|</c></param>
    /// <param name="icons">The icon addresses in row order, joined by <c>|</c>, empty for none</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "Clay|Good 8|Wood", "||/icons/{0}")]
    [DataRow(UiLanguage.German, "Holz|Lehm|Ware 8", "/icons/{0}||")]
    public async Task RegionBalanceRenderShowsFallbackNamesWithoutIcon(UiLanguage language, string names, string icons)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(7, "Wood", "Holz", IconReference(7)), PageTestHost.GoodEntry(9, "Clay", "Lehm", IconReference(9)));
        await host.StoreIconAsync(IconReference(7));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(8, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(9, 1f, 1f, 1f, 1, 100f))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 3, PageTestHost.WaitBound);

        var shownIcons = page.FindAll(RowSelector).Select(row => row.QuerySelector("td img")?.GetAttribute("src") ?? string.Empty);

        Assert.AreEqual(names, string.Join('|', CellTexts(page, GoodCell)), "A good the catalog lacks should take the fallback name of the language");
        Assert.AreEqual(icons.Replace("{0}", IconReference(7), StringComparison.Ordinal), string.Join('|', shownIcons), "Only the good whose icon is stored should show it");
        Assert.AreEqual("Region 3245", page.Find("p a").TextContent.Trim(), "A region without a catalog entry should be named as on the island list");
    }

    /// <summary>
    /// A region, island and good name that look like markup show their characters, never markup.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionBalanceRenderShowsMarkupNamesAsText()
    {
        // Arrange
        const string regionName = "<b>Latium</b> & <i>co</i>";
        const string islandName = "<b>Isle</b><script>alert(1)</script>";
        const string goodName = "<i>Wood</i>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.RegionEntry(Session, LatiumGuid, regionName, regionName), PageTestHost.GoodEntry(7, goodName, goodName, null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, islandName, PageTestHost.Entry(7, 1f, 1f, -1f, 1, 100f))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 1, PageTestHost.WaitBound);

        var row = Rows(page)[0];

        Assert.AreEqual(regionName, page.Find("p a").TextContent.Trim(), "The region name should show its characters");
        Assert.AreEqual(goodName, row[GoodCell], "The good name should show its characters");
        Assert.AreEqual($"{islandName} (-1.00)", row[DeficitCell], "The island name should show its characters");
        Assert.IsEmpty(page.FindAll("p b, p i, tbody b, tbody i, tbody script"), "No name should be rendered as markup");
    }

    /// <summary>
    /// A malformed profile, a malformed session, an unknown profile and a session of no region of the profile show the
    /// not-found text under the regions heading and tab title, without a table, without the as-of line and without echoing
    /// the address.
    /// </summary>
    /// <param name="profile">The profile segment of the address</param>
    /// <param name="session">The session segment of the address</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow("x7q", "3245", DisplayName = "Malformed profile")]
    [DataRow(ProfileText, "x7q", DisplayName = "Malformed session")]
    [DataRow("3f2504e0-4f89-41d3-9a0c-0305e82c3301", "3245", DisplayName = "Unknown profile")]
    [DataRow(ProfileText, "9999", DisplayName = "Session of no region")]
    public async Task RegionBalanceAddressNamingNothingShowsNotFound(string profile, string session)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 1f, -1f, 1, 100f))));

        var head = host.Context.Render<HeadOutlet>();

        // Act
        var page = host.Render<RegionBalance>(UiLanguage.English,
                                              parameters => parameters.Add(balance => balance.Profile, profile)
                                                                      .Add(balance => balance.Session, session));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(NotFoundText, PageTestHost.Text(page), "An address naming nothing should show the not-found text"), PageTestHost.WaitBound);

        Assert.AreEqual("Regions", page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.AreEqual("Censio – Regions", head.Find("title").TextContent, "The tab title should be the regions title");
        Assert.IsEmpty(page.FindAll("table"), "An address naming nothing should show no table");
        Assert.DoesNotContain("As of", PageTestHost.Text(page), "A page that is not found should show no as-of line");
        Assert.DoesNotContain(session, PageTestHost.Text(page), "The page should not echo the session of the address");
    }

    /// <summary>
    /// A region none of whose islands has entries in the latest tick shows the text of E2 instead of the table, under the
    /// goods balance's heading, even while another region has values.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The heading of the page</param>
    /// <param name="expected">The text of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, "Goods balance", "No values for this region in the latest tick.")]
    [DataRow(UiLanguage.German, "Warenbilanz", "Keine Werte für diese Region im letzten Tick.")]
    public async Task RegionBalanceRegionWithoutValuesShowsNoValuesText(UiLanguage language, string heading, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, -10, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 1f, -1f, 1, 100f))),
                                   PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha), PageTestHost.Island(OtherSession, 1, Beta, PageTestHost.Entry(7, 1f, 1f, -1f, 1, 100f))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "A region without values in the latest tick should show the text of E2"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should stay the goods balance's");
        Assert.IsEmpty(page.FindAll("table"), "A region without values should show no table, nor older values");
    }

    /// <summary>
    /// A region with values but no good to list shows the text of E3 instead of the table, under the goods balance's
    /// heading.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The heading of the page</param>
    /// <param name="expected">The text of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, "Goods balance", "No deficits or surpluses in this region.")]
    [DataRow(UiLanguage.German, "Warenbilanz", "Keine Defizite oder Überschüsse in dieser Region.")]
    public async Task RegionBalanceNothingToListShowsNoBalanceText(UiLanguage language, string heading, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 1f, 0f, 1, 100f), PageTestHost.Entry(8, 1f, 1f, 0.004f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, Beta, PageTestHost.Entry(8, 1f, 1f, -0.004f, 1, 100f)),
                                                     PageTestHost.Island(OtherSession, 1, "Other", PageTestHost.Entry(7, 1f, 1f, -1f, 1, 100f))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "A region without a good to list should show the text of E3"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should stay the goods balance's");
        Assert.IsEmpty(page.FindAll("table"), "A region without a good to list should show no table");
    }

    /// <summary>
    /// A page still loading, a failed read and a profile without data show the texts of the data pages, with the banner,
    /// under the regions heading and tab title.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="state">The state: <c>Loading</c>, <c>Failed</c> or <c>NoData</c></param>
    /// <param name="heading">The regions heading of the language</param>
    /// <param name="expected">The text of the state</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, LoadingState, "Regions", "Loading…")]
    [DataRow(UiLanguage.German, LoadingState, "Regionen", "Wird geladen…")]
    [DataRow(UiLanguage.English, FailedState, "Regions", "The data cannot be read right now. Reload the page to try again.")]
    [DataRow(UiLanguage.German, FailedState, "Regionen", "Die Daten können gerade nicht gelesen werden. Laden Sie die Seite neu, um es erneut zu versuchen.")]
    [DataRow(UiLanguage.English, "NoData", "Regions", "No data yet. The pages fill once the Companion sends data.")]
    [DataRow(UiLanguage.German, "NoData", "Regionen", "Noch keine Daten. Die Seiten füllen sich, sobald der Companion Daten sendet.")]
    public async Task RegionBalanceStatusTextShowsRegionsHeading(UiLanguage language, string state, string heading, string expected)
    {
        // Arrange
        using var source = CreateStatusSource(state);

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var head = host.Context.Render<HeadOutlet>();

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), $"The page should show the text of the state {state}"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.AreEqual($"Censio – {heading}", head.Find("title").TextContent, "The tab title should be the regions title");
        Assert.HasCount(1, page.FindComponents<DataStatus>(), "The page should show the banner as the other data pages do");
        Assert.IsEmpty(page.FindAll("table"), "The page should show no table");
    }

    /// <summary>
    /// A stored tick of the profile updates the rows, statuses and island cells of the open page without a navigation, and
    /// the page reads no trend.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionBalanceTickOfProfileUpdatesRows()
    {
        // Arrange
        var trends = new FakeHistoryTrends();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: trends);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 3f, -2f, 1, 100f)), PageTestHost.Island(Session, 2, Beta, PageTestHost.Entry(7, 4f, 1f, 3f, 1, 100f))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("|Good 7|5.00|4.00|+1.00|Coverable|Alpha (-2.00)|Beta (+3.00)"), Describe(page), "The page should show the first tick's row"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 10, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 6f, -5f, 1, 100f)), PageTestHost.Island(Session, 2, Beta, PageTestHost.Entry(7, 4f, 1f, 3f, 1, 100f))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("|Good 7|5.00|7.00|-2.00|Deficit|Alpha (-5.00)|Beta (+3.00)"), Describe(page), "The page should follow the new tick"), PageTestHost.WaitBound);

        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
        Assert.AreEqual(0, trends.CallCount, "The page should read no trend");
    }

    /// <summary>
    /// A stored catalog re-renders the open page with the new names and their order.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionBalanceCatalogNoticeShowsNewNamesAndOrder()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Apple", "Apfel", null), PageTestHost.GoodEntry(2, "Berry", "Beere", null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(1, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(2, 1f, 1f, 1f, 1, 100f))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("Apple|Berry", string.Join('|', CellTexts(page, GoodCell)), "The page should show the first catalog's names"), PageTestHost.WaitBound);

        // Act
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Zucchini", "Zucchini", null), PageTestHost.GoodEntry(2, "Berry", "Beere", null));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Berry|Zucchini", string.Join('|', CellTexts(page, GoodCell)), "The page should show the new names in their order"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An icon stored while the page is open appears in its good's row without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionBalanceStoredIconAppearsLive()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Wood", "Holz", IconReference(1)));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(1, 1f, 1f, 1f, 1, 100f))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 1, PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("tbody img"), "The good should show no icon before its PNG is stored");

        // Act
        await host.StoreIconAsync(IconReference(1));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"/icons/{IconReference(1)}", page.Find("tbody td img").GetAttribute("src"), "The stored icon should appear without a reload"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A trade-routes notice of the profile and a tick of another profile make the page read nothing and leave its rows; a
    /// later catalog notice does read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionBalanceTradeRoutesNoticeOrOtherProfileLeavesPage()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 1f, -1f, 1, 100f)))));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreProfileAsync(_profile, ProfileName);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 1, PageTestHost.WaitBound);

        // Act
        await StoreTradeRoutesAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_otherProfile, 10, PageTestHost.Island(Session, 1, Beta, PageTestHost.Entry(8, 1f, 1f, 5f, 1, 100f))));
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(9, "Clay", "Lehm", null));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, source.Reads, "The catalog notice should cause one more read"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual([_profile, _profile], source.Reads.ToList(), "Only the first read and the catalog's should read, never for the trade routes or the other profile's tick");
        Assert.AreSequenceEqual(PageTestHost.Expect("|Good 7|1.00|1.00|-1.00|Deficit|Alpha (-1.00)|–"), Describe(page), "The shown rows should stay unchanged");
    }

    /// <summary>
    /// Creates the islands of the cell test in session 3245: islands 1 to 11 carry good 7 at <c>-1</c> to <c>-11</c>, island 11
    /// without a name, and island 12 carries good 7 at <c>+100</c> and good 8 at <c>+1</c>.
    /// </summary>
    /// <returns>The islands</returns>
    private static ContractTickIsland[] CreateCellIslands()
    {
        return [
                   .. Enumerable.Range(1, 11).Select(id => PageTestHost.Island(Session, (byte)id, id == 11 ? string.Empty : $"Isle {id}", PageTestHost.Entry(7, 1f, 1f, -id, 1, 100f))),
                   PageTestHost.Island(Session, 12, "Isle 12", PageTestHost.Entry(7, 1f, 1f, 100f, 1, 100f), PageTestHost.Entry(8, 1f, 1f, 1f, 1, 100f))
               ];
    }

    /// <summary>
    /// Gives the addresses of a good's page on islands of session 3245.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="islandIds">The island IDs, in order</param>
    /// <returns>The addresses</returns>
    private static List<string> ExpectedGoodLinks(int productGuid, params int[] islandIds)
    {
        return [.. islandIds.Select(id => PageAddress.GoodLink(_profile, new IslandKey(Session, (byte)id, 0), productGuid))];
    }

    /// <summary>
    /// Creates a state of the profile whose latest tick holds the islands, each listed.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <returns>The state</returns>
    private static StoredProfileState CreateState(params ContractTickIsland[] islands)
    {
        return new StoredProfileState
               {
                   LatestTradeRoutes = null,
                   Profile = new StoredProfile
                             {
                                 Id = _profile,
                                 Name = ProfileName
                             },
                   LatestTick = PageTestHost.Tick(_profile, 0, islands),
                   Islands = [
                                 .. islands.Select(island => new StoredIsland
                                                             {
                                                                 SessionGuid = island.SessionGuid,
                                                                 IslandId = island.IslandId,
                                                                 AreaIndex = island.AreaIndex,
                                                                 Name = island.Name
                                                             })
                             ]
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
    /// Creates the fake source of a state of <see cref="RegionBalanceStatusTextShowsRegionsHeading" />: a read held until
    /// released, a failed read, or a profile without a tick.
    /// </summary>
    /// <param name="state">The state</param>
    /// <returns>The source</returns>
    private static FakeProfileStateSource CreateStatusSource(string state)
    {
        var source = new FakeProfileStateSource(state == LoadingState);
        var read = state switch
                   {
                       LoadingState => StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(7, 1f, 1f, -1f, 1, 100f)))),
                       FailedState => new ProfileStateRead
                                      {
                                          State = null,
                                          Failure = new SqliteException("test read failure", 1)
                                      },
                       _ => StoredRead(new StoredProfileState
                                       {
                                           LatestTradeRoutes = null,
                                           Profile = new StoredProfile
                                                     {
                                                         Id = _profile,
                                                         Name = ProfileName
                                                     },
                                           LatestTick = null,
                                           Islands = []
                                       })
                   };

        source.Store(_profile, read);

        return source;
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
    /// Stores the catalog that merges sessions 3245 and 3246 into the region <c>Latium</c>.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>A task that completes when the catalog is stored</returns>
    private static Task StoreLatiumCatalogAsync(PageTestHost host)
    {
        return host.StoreCatalogAsync(PageTestHost.RegionEntry(Session, LatiumGuid, "Latium", "Latium DE"), PageTestHost.RegionEntry(SecondSession, LatiumGuid, "Latium 2", "Latium 2 DE"));
    }

    /// <summary>
    /// Renders the goods balance of a session of the test profile.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <param name="session">The session GUID of the address</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<RegionBalance> Render(PageTestHost host, UiLanguage language, int session)
    {
        return host.Render<RegionBalance>(language,
                                          parameters => parameters.Add(page => page.Profile, ProfileText)
                                                                  .Add(page => page.Session, session.ToString(CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Renders the goods balance of the smallest session of <c>Latium</c> as the body of the frame.
    /// </summary>
    /// <param name="builder">The render tree builder</param>
    private static void RenderBalanceBody(RenderTreeBuilder builder)
    {
        builder.OpenComponent<RegionBalance>(0);
        builder.AddComponentParameter(1, nameof(RegionBalance.Profile), ProfileText);
        builder.AddComponentParameter(2, nameof(RegionBalance.Session), "3245");
        builder.CloseComponent();
    }

    /// <summary>
    /// Gives the text of the page's tab title.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="page">The rendered page</param>
    /// <returns>The title</returns>
    private static string TabTitle(PageTestHost host, IRenderedComponent<RegionBalance> page)
    {
        var content = page.FindComponent<PageTitle>().Instance.ChildContent ?? throw new AssertFailedException("The page title should have content");

        return PageTestHost.Text(host.Context.Render(content)).Trim();
    }

    /// <summary>
    /// Gives the address of the region link in the line under the heading.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The address, or an empty text without a link</returns>
    private static string RegionLink(IRenderedComponent<RegionBalance> page)
    {
        return page.FindAll("p a") is [var first, ..]
                   ? first.GetAttribute("href") ?? string.Empty
                   : string.Empty;
    }

    /// <summary>
    /// Gives the cell texts of each body row, each with its runs of white space made one space.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The rows</returns>
    private static List<List<string>> Rows(IRenderedComponent<RegionBalance> page)
    {
        return [.. page.FindAll(RowSelector).Select(row => row.QuerySelectorAll("td").Select(cell => Normalize(cell.TextContent)).ToList())];
    }

    /// <summary>
    /// Describes each body row as its cell texts joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The rows</returns>
    private static List<string> Describe(IRenderedComponent<RegionBalance> page)
    {
        return [.. Rows(page).Select(cells => string.Join('|', cells))];
    }

    /// <summary>
    /// Gives the text of one cell of each body row.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="cell">The index of the cell</param>
    /// <returns>The texts in row order</returns>
    private static List<string> CellTexts(IRenderedComponent<RegionBalance> page, int cell)
    {
        return [.. Rows(page).Select(cells => cells[cell])];
    }

    /// <summary>
    /// Gives the colour of one cell of each body row.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="cell">The index of the cell</param>
    /// <returns>The colours in row order</returns>
    private static List<string> CellColours(IRenderedComponent<RegionBalance> page, int cell)
    {
        return [.. page.FindAll(RowSelector).Select(row => PageTestHost.Colour(row.QuerySelectorAll("td")[cell]))];
    }

    /// <summary>
    /// Makes every run of white space of a text one space and trims it.
    /// </summary>
    /// <param name="text">The text</param>
    /// <returns>The normalized text</returns>
    private static string Normalize(string text)
    {
        return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// Stores a set of one trade route of the test profile.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>A task that completes when the set is stored</returns>
    private async Task StoreTradeRoutesAsync(PageTestHost host)
    {
        var routes = new ContractTradeRoutes
                     {
                         Id = Guid.NewGuid(),
                         ProfileId = _profile,
                         ReceiveTime = _baseReceiveTime.AddSeconds(5),
                         Routes = [
                                      new ContractTradeRoute
                                      {
                                          Id = 1,
                                          Name = "Ostia",
                                          Folder = "F",
                                          MajorProblems = 0,
                                          MinorProblems = 0,
                                          Ships = 1,
                                          LostShips = 0,
                                          Stations = []
                                      }
                                  ]
                     };
        var result = await host.State.StoreTradeRoutesAsync(routes, TestContext.CancellationToken);

        Assert.AreEqual(ServerStoreOutcome.Stored, result.Outcome, "The test trade routes should be stored");
    }

    #endregion // Methods
}