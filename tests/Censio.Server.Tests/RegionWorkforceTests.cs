using System.Globalization;
using System.Security.Cryptography;

using AngleSharp.Dom;

using Bunit;
using Bunit.TestDoubles;

using Censio.Contracts;
using Censio.Server.Components;
using Censio.Server.Components.Pages;
using Censio.Server.Data;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the workforce of a region, <see cref="RegionWorkforce" />: the table of islands and workforce types is the page's
/// first table, the drill-down of a selected cell its second; the region total row is the last row of the first table.
/// </summary>
[TestClass]
public sealed class RegionWorkforceTests
{
    #region Constants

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
    /// The workforce GUID of most tests.
    /// </summary>
    private const int Workers = 100;

    /// <summary>
    /// The index of the workforce table among the page's tables.
    /// </summary>
    private const int WorkforceTable = 0;

    /// <summary>
    /// The index of the drill-down table among the page's tables.
    /// </summary>
    private const int DrillDownTable = 1;

    /// <summary>
    /// How long the test waits to see that nothing changes, in milliseconds.
    /// </summary>
    private const int NegativeWaitMilliseconds = 400;

    /// <summary>
    /// The heading of the page in English.
    /// </summary>
    private const string EnglishHeading = "Workforce";

    /// <summary>
    /// The heading of the page in German.
    /// </summary>
    private const string GermanHeading = "Arbeitskräfte";

    /// <summary>
    /// The header line of a table of one fallback-named type 100, in English.
    /// </summary>
    private const string WorkersHeader = "Island|Workforce 100";

    /// <summary>
    /// The header line of the drill-down table in English.
    /// </summary>
    private const string DrillDownHeader = "|Good|Buildings|Amount";

    /// <summary>
    /// The heading of the drill-down of type 100 on island Alpha, without a catalog.
    /// </summary>
    private const string AlphaDrillDownHeading = "Workforce 100 · Alpha";

    /// <summary>
    /// The not-found text in English.
    /// </summary>
    private const string NotFoundText = "Not found.";

    /// <summary>
    /// The value of <c>aria-pressed</c> of a cell that is not selected.
    /// </summary>
    private const string NotPressed = "false";

    /// <summary>
    /// The state of a page waiting for its read, in <see cref="RegionWorkforceStatusTextShowsRegionsHeading" />.
    /// </summary>
    private const string LoadingState = "Loading";

    /// <summary>
    /// The state of a page after a failed read, in <see cref="RegionWorkforceStatusTextShowsRegionsHeading" />.
    /// </summary>
    private const string FailedState = "Failed";

    /// <summary>
    /// The state of a profile without data.
    /// </summary>
    private const string NoDataState = "NoData";

    /// <summary>
    /// The state of a profile whose region of the address is gone: the session is in no region.
    /// </summary>
    private const string RegionGoneState = "RegionGone";

    /// <summary>
    /// The state of a profile whose region of the address holds no entries.
    /// </summary>
    private const string EmptyRegionState = "EmptyRegion";

    /// <summary>
    /// The case of a tick that makes the selected cell <c>0</c>.
    /// </summary>
    private const string ZeroCase = "Zero";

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
    /// Initializes a new instance of the <see cref="RegionWorkforceTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public RegionWorkforceTests(TestContext testContext)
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
    /// The page of a region shows the heading and tab title <c>Workforce</c>, the line <c>&lt;region&gt; · &lt;profile&gt;</c>
    /// with the region linking to its island list, the banner, the as-of time of the latest tick and one table from the latest
    /// tick only: island Alpha (<c>20</c> of type 100, <c>1</c> of type 200) and Beta (<c>5</c> of type 100) give the region
    /// <c>25</c> and <c>1</c>; each island links to its detail and no drill-down shows before a selection.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The heading of the spec</param>
    /// <param name="regionLine">The line under the heading</param>
    /// <param name="table">The header line and the rows of the table, cells joined by <c>|</c></param>
    /// <param name="banner">The Companion banner in the language shown</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English, EnglishHeading, "Latium · Rome", new[] { "Island|Workforce 100|Workforce 200", "Alpha|20|1", "Beta|5|0", "Region total|25|1" }, "The Companion is not connected.")]
    [DataRow(UiLanguage.German, GermanHeading, "Latium DE · Rome", new[] { "Insel|Arbeitskraft 100|Arbeitskraft 200", "Alpha|20|1", "Beta|5|0", "Summe der Region|25|1" }, "Der Companion ist nicht verbunden.")]
    public async Task RegionWorkforceRenderShowsHeadingRegionLineTableAndAsOf(UiLanguage language, string heading, string regionLine, string[] table, string banner)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreProfileAsync(_profile, ProfileName);
        await StoreLatiumCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, -10, PageTestHost.Island(Session, 1, Alpha, Entry(7, 9, (Workers, 999)))),
                                   PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 3, (Workers, 20), (200, 1))), PageTestHost.Island(SecondSession, 1, Beta, Entry(7, 1, (Workers, 5)))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(table, DescribeTable(page, WorkforceTable), "The table should have the island column, one column per type and the region row with the latest tick's sums"), PageTestHost.WaitBound);

        var line = page.FindAll("p").First(paragraph => paragraph.QuerySelector("a") is not null);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should be the workforce's");
        Assert.AreEqual($"Censio – {heading}", TabTitle(host, page), "The tab title should name the workforce");
        Assert.AreEqual(regionLine, Normalize(line.TextContent), "The line under the heading should name the region and the profile");
        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{Session}", line.QuerySelector("a")?.GetAttribute("href"), "The region should link to its island list");
        Assert.AreEqual(banner, page.Find(".mud-alert").TextContent.Trim(), "The page should show the Companion banner in the language shown");
        Assert.AreEqual(_baseReceiveTime, page.FindComponent<DataStatus>().Instance.AsOf, "The as-of time should be the latest tick's");
        Assert.AreSequenceEqual(PageTestHost.Expect(PageAddress.IslandLink(_profile, new IslandKey(Session, 1, 0)), PageAddress.IslandLink(_profile, new IslandKey(SecondSession, 1, 0))), IslandLinks(page), "Each island should link to its island detail");
        Assert.HasCount(1, page.FindAll("table"), "The page should show one table before a cell is selected");
        Assert.IsEmpty(page.FindAll("h2"), "The page should show no drill-down before a cell is selected");
        Assert.IsTrue(page.Find(".mud-simple-table").ClassList.Contains("mt-4"), "The table should stand 16 pixels below the as-of line");
    }

    /// <summary>
    /// A column is headed by the catalog names of its GUID whatever the entry's kind: both names, an English name only and a
    /// German name only show in both languages, a good's entry names its GUID too, and a GUID the catalog lacks or an entry
    /// without names gives the fallback of the language; an island with an empty name shows the unnamed text.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="header">The header line of the table</param>
    /// <param name="unnamed">The unnamed island text of the language</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English, "Island|Workers|Artisans|Patrizier|Bread|Workforce 500|Workforce 600", "Unnamed island")]
    [DataRow(UiLanguage.German, "Insel|Arbeiter|Artisans|Patrizier|Brot|Arbeitskraft 500|Arbeitskraft 600", "Unbenannte Insel")]
    public async Task RegionWorkforceRenderShowsWorkforceNamesAndFallbacks(UiLanguage language, string header, string unnamed)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(WorkforceEntry(100, "Workers", "Arbeiter"), WorkforceEntry(200, "Artisans", null), WorkforceEntry(300, null, "Patrizier"), PageTestHost.GoodEntry(400, "Bread", "Brot", null), WorkforceEntry(600, null, null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, string.Empty, Entry(1, 1, (100, 60), (200, 50), (300, 40), (400, 30), (500, 20), (600, 10)))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(header, DescribeTable(page, WorkforceTable).FirstOrDefault(), "Each column should be headed by its catalog name, the other language's, or the fallback"), PageTestHost.WaitBound);

        Assert.AreEqual($"{unnamed}|60|50|40|30|20|10", DescribeTable(page, WorkforceTable)[1], "An island with an empty name should show the unnamed text");
    }

    /// <summary>
    /// A region, island, workforce and good name that look like markup show their characters, never markup, in the table and
    /// in the drill-down.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task RegionWorkforceRenderShowsMarkupNamesAsText()
    {
        // Arrange
        const string regionName = "<b>Latium</b> & <i>co</i>";
        const string islandName = "<b>Isle</b><script>alert(1)</script>";
        const string workforceName = "<i>Workers</i>";
        const string goodName = "<b>Wood</b>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.RegionEntry(Session, LatiumGuid, regionName, regionName), WorkforceEntry(Workers, workforceName, workforceName), PageTestHost.GoodEntry(7, goodName, goodName, null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, islandName, Entry(7, 1, (Workers, 5)))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, Rows(page, WorkforceTable), "The page should show the island and the region row"), PageTestHost.WaitBound);

        // Act
        await SelectAsync(page, 0, 1);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"{workforceName} · {islandName}", DrillDownHeading(page), "The drill-down heading should show the names' characters"), PageTestHost.WaitBound);

        Assert.AreEqual(regionName, page.Find("p a").TextContent.Trim(), "The region name should show its characters");
        Assert.AreEqual($"Island|{workforceName}", DescribeTable(page, WorkforceTable)[0], "The workforce name should show its characters in the column header");
        Assert.AreEqual($"{islandName}|5", DescribeTable(page, WorkforceTable)[1], "The island name should show its characters in the table");
        Assert.AreEqual($"|{goodName}|1|5", DescribeTable(page, DrillDownTable)[1], "The good name should show its characters in the drill-down");
        Assert.IsEmpty(page.FindAll("p b, p i, thead b, thead i, tbody b, tbody i, tbody script, h2 b, h2 i, h2 script"), "No name should be rendered as markup");
    }

    /// <summary>
    /// The address of any session of the region shows the region's page: the larger session GUID of <c>Latium</c> shows the
    /// same heading, region link and rows as the smallest, never another region's.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task RegionWorkforceOtherSessionOfRegionShowsSameRegion()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreLatiumCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 2))), PageTestHost.Island(SecondSession, 1, Beta, Entry(7, 1, (Workers, 4))), PageTestHost.Island(OtherSession, 1, "Other", Entry(8, 1, (Workers, 1000)))));

        // Act
        var page = Render(host, UiLanguage.English, SecondSession);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(WorkersHeader, "Alpha|2", "Beta|4", "Region total|6"), DescribeTable(page, WorkforceTable), "The page should show the islands of the region, not of another"), PageTestHost.WaitBound);

        Assert.AreEqual(EnglishHeading, page.Find("h1").TextContent.Trim(), "Any session of the region should show the region's page");
        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{Session}", RegionLink(page), "The region should link to the island list of its smallest session");
    }

    /// <summary>
    /// The islands are ordered by name as shown, letter case ignored, then by key: <c>alpha</c> (2), <c>alpha</c> (3),
    /// <c>Beta</c> (1), <c>Gamma</c> (4), then the region row.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task RegionWorkforceRenderOrdersIslandsByNameAndKey()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Beta, Entry(1, 1, (Workers, 10))),
                                                     PageTestHost.Island(Session, 2, "alpha", Entry(1, 1, (Workers, 20))),
                                                     PageTestHost.Island(Session, 3, "alpha", Entry(1, 1, (Workers, 30))),
                                                     PageTestHost.Island(Session, 4, "Gamma", Entry(1, 1, (Workers, 40)))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(WorkersHeader, "alpha|20", "alpha|30", "Beta|10", "Gamma|40", "Region total|100"), DescribeTable(page, WorkforceTable), "The islands should be ordered by name ignoring case, then the region row"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(ExpectedIslandLinks(2, 3, 1, 4), IslandLinks(page), "Islands of the same name should be ordered by key");
    }

    /// <summary>
    /// The sums show as whole numbers with grouped thousands in the language shown, a negative sum with a leading minus.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="table">The header line and the rows of the table, cells joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, new[] { WorkersHeader, "Alpha|2,234", "Beta|-150", "Region total|2,084" })]
    [DataRow(UiLanguage.German, new[] { "Insel|Arbeitskraft 100", "Alpha|2.234", "Beta|-150", "Summe der Region|2.084" })]
    public async Task RegionWorkforceRenderFormatsSumsWithGroupedThousands(UiLanguage language, string[] table)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(1, 1, (Workers, 1234)), Entry(2, 1, (Workers, 1000))), PageTestHost.Island(Session, 2, Beta, Entry(1, 1, (Workers, -150)))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(table, DescribeTable(page, WorkforceTable), "The sums should show with grouped thousands in the language shown"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An island with entries but no amount of a shown type shows <c>0</c> in that cell as plain text, an island without any
    /// workforce is a row of <c>0</c>, and a type with amount 0 only (type 300) has no column.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task RegionWorkforceRenderZeroCellShowsZeroAsPlainText()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Alpha, Entry(1, 1, (Workers, 5), (300, 0))),
                                                     PageTestHost.Island(Session, 2, Beta, Entry(1, 1)),
                                                     PageTestHost.Island(Session, 3, "Gamma", Entry(1, 1, (200, 3)))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Island|Workforce 100|Workforce 200", "Alpha|5|0", "Beta|0|0", "Gamma|0|3", "Region total|5|3"), DescribeTable(page, WorkforceTable), "A cell without an amount should show 0 and no column should be all 0"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect("-|B|-", "-|-|-", "-|-|B", "-|-|-"), ButtonMarks(page), "A cell of 0 should be plain text, without a button");
    }

    /// <summary>
    /// A non-zero island cell is a button of type <c>button</c>, not pressed, and pressed once it is selected.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task RegionWorkforceRenderNonZeroCellIsPressableButton()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5)))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, Rows(page, WorkforceTable), "The page should show the island and the region row"), PageTestHost.WaitBound);

        var button = CellButton(page, 0, 1);

        Assert.AreEqual("button|false|5", $"{button.GetAttribute("type")}|{button.GetAttribute("aria-pressed")}|{Normalize(button.TextContent)}", "The non-zero cell should be a button of type button, not pressed, holding the sum");

        // Act
        await button.ClickAsync(new MouseEventArgs());

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("true", CellButton(page, 0, 1).GetAttribute("aria-pressed"), "The selected cell should be marked pressed"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A cell of <c>0</c>, the island names and every cell of the region row are plain text without a button; only the
    /// non-zero island cells are buttons.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task RegionWorkforceRenderZeroAndTotalCellsHaveNoButton()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(1, 1, (Workers, 5), (200, 0))), PageTestHost.Island(Session, 2, Beta, Entry(1, 1, (200, 3)))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Island|Workforce 100|Workforce 200", "Alpha|5|0", "Beta|0|3", "Region total|5|3"), DescribeTable(page, WorkforceTable), "The page should show both islands and the region row"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect("-|B|-", "-|-|B", "-|-|-"), ButtonMarks(page), "Only the non-zero island cells should be buttons");
        Assert.HasCount(2, page.FindAll("button").Where(button => button.Closest("table") is not null).ToList(), "The table should hold exactly the two buttons of the non-zero island cells");
    }

    /// <summary>
    /// Selecting a non-zero island cell shows, below the table, the heading <c>&lt;workforce&gt; · &lt;island&gt;</c> and a
    /// table of the island's goods with a non-zero amount of the type, the largest first, with icon, good, building count and
    /// amount, adding up to the cell; the good links to its page on the island.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The drill-down heading</param>
    /// <param name="table">The header line and the rows of the drill-down, cells joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, "Workers · Alpha", new[] { DrillDownHeader, "|Good 8|2|60", "|Wood|3|40" })]
    [DataRow(UiLanguage.German, "Arbeiter · Alpha", new[] { "|Ware|Gebäude|Menge", "|Ware 8|2|60", "|Holz|3|40" })]
    public async Task RegionWorkforceSelectCellShowsDrillDown(UiLanguage language, string heading, string[] table)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(WorkforceEntry(Workers, "Workers", "Arbeiter"), PageTestHost.GoodEntry(7, "Wood", "Holz", IconReference(7)));
        await host.StoreIconAsync(IconReference(7));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Alpha, Entry(7, 3, (Workers, 40)), Entry(8, 2, (Workers, 60)), Entry(9, 1, (200, 5)), Entry(10, 4, (Workers, 0))),
                                                     PageTestHost.Island(Session, 2, Beta, Entry(7, 1, (Workers, 1000)))));

        var page = Render(host, language, Session);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("100", Rows(page, WorkforceTable).FirstOrDefault()?.ElementAtOrDefault(1), "Alpha's cell of the workers should be the sum 100"), PageTestHost.WaitBound);

        // Act
        await SelectAsync(page, 0, 1);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(table, DescribeTable(page, DrillDownTable), "The drill-down should list the island's goods with a non-zero amount, largest first"), PageTestHost.WaitBound);

        var alpha = new IslandKey(Session, 1, 0);
        var icons = page.FindAll("table")[DrillDownTable].QuerySelectorAll("tbody tr").Select(row => row.QuerySelector("td img")?.GetAttribute("src") ?? string.Empty);

        Assert.AreEqual(heading, DrillDownHeading(page), "The drill-down heading should name the workforce and the island");
        Assert.AreSequenceEqual(PageTestHost.Expect("TABLE", "H2", "TABLE"), [.. page.FindAll("table, h2").Select(element => element.TagName)], "The drill-down should follow the table");
        Assert.AreEqual($"|/icons/{IconReference(7)}", string.Join('|', icons), "Only the good whose icon is stored should show it");
        Assert.AreSequenceEqual(PageTestHost.Expect(PageAddress.GoodLink(_profile, alpha, 8), PageAddress.GoodLink(_profile, alpha, 7)), CellLinks(page, DrillDownTable, 1), "Each good should link to its page on the island");
        Assert.IsTrue(page.Find("h2").ClassList.Contains("mt-4"), "The drill-down heading should stand 16 pixels below the table");
        Assert.IsTrue(page.FindAll(".mud-simple-table")[DrillDownTable].ClassList.Contains("mt-4"), "The drill-down table should stand 16 pixels below its heading");
    }

    /// <summary>
    /// Selecting the open drill-down's cell again closes the section without a read: a selection of a stored profile adds one
    /// read, the close none.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task RegionWorkforceSelectSameCellClosesWithoutRead()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5))))));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, Rows(page, WorkforceTable), "The page should show the island and the region row"), PageTestHost.WaitBound);
        await SelectAsync(page, 0, 1);
        await page.WaitForAssertionAsync(() => Assert.AreEqual(AlphaDrillDownHeading, DrillDownHeading(page), "The selection should open the drill-down"), PageTestHost.WaitBound);

        Assert.HasCount(2, source.Reads, "The selection should have read once more, or the count below would prove less");

        // Act
        await SelectAsync(page, 0, 1);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(string.Empty, DrillDownHeading(page), "Selecting the cell again should close the drill-down"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.HasCount(1, page.FindAll("table"), "The drill-down table should be gone");
        Assert.AreEqual(NotPressed, Pressed(page), "No cell should be marked pressed");
        Assert.HasCount(2, source.Reads, "Closing the drill-down should not read");
    }

    /// <summary>
    /// Selecting another non-zero cell shows that cell's drill-down: while its read is held, the earlier cell's section stays
    /// and only the new cell is marked pressed; after the read the new cell's section shows.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task RegionWorkforceSelectOtherCellShowsOtherDrillDown()
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        var state = CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5))), PageTestHost.Island(Session, 2, Beta, Entry(8, 2, (Workers, 3))));

        source.Hold(state);
        source.Store(_profile, StoredRead(state));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(3, Rows(page, WorkforceTable), "The page should show both islands and the region row"), PageTestHost.WaitBound);
        await SelectAsync(page, 0, 1);
        await page.WaitForAssertionAsync(() => Assert.AreEqual(AlphaDrillDownHeading, DrillDownHeading(page), "The first selection should open Alpha's drill-down"), PageTestHost.WaitBound);

        source.EvictOnCheck(_profile);

        // Act
        var selection = SelectAsync(page, 1, 1);

        // Assert
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.AreEqual("false|true", Pressed(page), "Only the newly selected cell should be marked pressed while its read runs"), PageTestHost.WaitBound);

        Assert.AreEqual(AlphaDrillDownHeading, DrillDownHeading(page), "The earlier drill-down should stay while the new read runs");
        Assert.AreSequenceEqual(PageTestHost.Expect(DrillDownHeader, "|Good 7|1|5"), DescribeTable(page, DrillDownTable), "The earlier drill-down's rows should stay while the new read runs");

        source.ReleaseReads();
        await selection;

        await page.WaitForAssertionAsync(() => Assert.AreEqual("Workforce 100 · Beta", DrillDownHeading(page), "After the read the new cell's drill-down should show"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect(DrillDownHeader, "|Good 8|2|3"), DescribeTable(page, DrillDownTable), "The new cell's rows should show");
    }

    /// <summary>
    /// A drill-down of more than 500 goods shows 500 and the line of the count; its cell is the sum over all of them.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The line of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, "Showing 500 of 501 rows.")]
    [DataRow(UiLanguage.German, "500 von 501 Zeilen angezeigt.")]
    public async Task RegionWorkforceRenderShowsDrillDownCapLine(UiLanguage language, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, [.. Enumerable.Range(1, 501).Select(guid => Entry(guid, 1, (Workers, 1)))])));

        var page = Render(host, language, Session);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("501", Rows(page, WorkforceTable).FirstOrDefault()?.ElementAtOrDefault(1), "The cell should be the sum over all 501 goods"), PageTestHost.WaitBound);

        // Act
        await SelectAsync(page, 0, 1);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(500, Rows(page, DrillDownTable), "The drill-down should show 500 rows"), PageTestHost.WaitBound);

        Assert.Contains(expected, Paragraphs(page), "The line of the count should follow the drill-down");
    }

    /// <summary>
    /// A stored tick of the profile updates the table and the open drill-down without a navigation, the drill-down staying
    /// open while its cell is still shown and non-zero, and the page reads no trend.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionWorkforceTickOfProfileUpdatesTableAndDrillDown()
    {
        // Arrange
        var trends = new FakeHistoryTrends();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: trends);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5)), Entry(8, 1, (Workers, 2)))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, Rows(page, WorkforceTable), "The page should show the island and the region row"), PageTestHost.WaitBound);
        await SelectAsync(page, 0, 1);
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(DrillDownHeader, "|Good 7|1|5", "|Good 8|1|2"), DescribeTable(page, DrillDownTable), "The drill-down should show the first tick's rows"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 10, PageTestHost.Island(Session, 1, Alpha, Entry(7, 4, (Workers, 9)), Entry(8, 1, (Workers, 2)))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(DrillDownHeader, "|Good 7|4|9", "|Good 8|1|2"), DescribeTable(page, DrillDownTable), "The drill-down should follow the new tick"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect(WorkersHeader, "Alpha|11", "Region total|11"), DescribeTable(page, WorkforceTable), "The table should follow the new tick");
        Assert.AreEqual(AlphaDrillDownHeading, DrillDownHeading(page), "The drill-down should stay open");
        Assert.AreEqual("true", Pressed(page), "The selected cell should stay marked pressed");
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
        Assert.AreEqual(0, trends.CallCount, "The page should read no trend");
    }

    /// <summary>
    /// A stored tick that makes the open drill-down's cell <c>0</c>, or drops its type from the 50 shown columns, closes the
    /// drill-down and marks no cell pressed.
    /// </summary>
    /// <param name="change">The change: <c>Zero</c> or <c>Unshown</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(ZeroCase)]
    [DataRow("Unshown")]
    public async Task RegionWorkforceTickClosesDrillDownOfZeroOrUnshownCell(string change)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5))), PageTestHost.Island(Session, 2, Beta, Entry(7, 1, (Workers, 3)))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(3, Rows(page, WorkforceTable), "The page should show both islands and the region row"), PageTestHost.WaitBound);
        await SelectAsync(page, 0, 1);
        await page.WaitForAssertionAsync(() => Assert.AreEqual(AlphaDrillDownHeading, DrillDownHeading(page), "The selection should open the drill-down"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(ClosingTick(change));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(ExpectedLineAfterClosingTick(change), DescribeTable(page, WorkforceTable), $"The table should follow the tick of the case {change}"), PageTestHost.WaitBound);

        Assert.AreEqual(string.Empty, DrillDownHeading(page), $"The tick of the case {change} should close the drill-down");
        Assert.HasCount(1, page.FindAll("table"), "The drill-down table should be gone");
        Assert.DoesNotContain("true", Pressed(page), "No cell should be marked pressed");
    }

    /// <summary>
    /// A tick that empties the open drill-down's region, or a profile without data, closes the drill-down; a later tick that
    /// restores the cell does not reopen it, and no cell is marked pressed.
    /// </summary>
    /// <param name="gone">The read in between: <c>EmptyRegion</c> or <c>NoData</c></param>
    /// <param name="text">The text the page shows in between</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(EmptyRegionState, "No values for this region in the latest tick.")]
    [DataRow(NoDataState, "No data yet. The pages fill once the Companion sends data.")]
    public async Task RegionWorkforceTickWithoutRegionThenRestoredKeepsDrillDownClosed(string gone, string text)
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        var restored = StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5)))));

        source.Store(_profile, restored);

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, Rows(page, WorkforceTable), "The page should show the island and the region row"), PageTestHost.WaitBound);
        await SelectAsync(page, 0, 1);
        await page.WaitForAssertionAsync(() => Assert.AreEqual(AlphaDrillDownHeading, DrillDownHeading(page), "The selection should open the drill-down"), PageTestHost.WaitBound);

        source.Store(_profile, GoneRead(gone));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 10, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5)))));
        await page.WaitForAssertionAsync(() => Assert.Contains(text, PageTestHost.Text(page), $"The page should show the text of the case {gone}"), PageTestHost.WaitBound);

        source.Store(_profile, restored);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 20, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5)))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(WorkersHeader, "Alpha|5", "Region total|5"), DescribeTable(page, WorkforceTable), "The restoring tick should show the table again"), PageTestHost.WaitBound);

        Assert.AreEqual(string.Empty, DrillDownHeading(page), "The restoring tick should not reopen the drill-down");
        Assert.AreEqual(NotPressed, Pressed(page), "No cell should be marked pressed");
    }

    /// <summary>
    /// A stored catalog re-renders the open page with the new workforce and good names, in the column header, the drill-down
    /// heading and its rows.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionWorkforceCatalogNoticeShowsNewNames()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(WorkforceEntry(Workers, "Workers", "Arbeiter"), PageTestHost.GoodEntry(7, "Wood", "Holz", null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5)))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, Rows(page, WorkforceTable), "The page should show the island and the region row"), PageTestHost.WaitBound);
        await SelectAsync(page, 0, 1);
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Workers · Alpha", DrillDownHeading(page), "The drill-down should show the first catalog's name"), PageTestHost.WaitBound);

        // Act
        await host.StoreCatalogAsync(WorkforceEntry(Workers, "Labourers", "Tagelöhner"), PageTestHost.GoodEntry(7, "Timber", "Bauholz", null));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Labourers · Alpha", DrillDownHeading(page), "The drill-down heading should show the new name"), PageTestHost.WaitBound);

        Assert.AreEqual("Island|Labourers", DescribeTable(page, WorkforceTable)[0], "The column header should show the new name");
        Assert.AreSequenceEqual(PageTestHost.Expect(DrillDownHeader, "|Timber|1|5"), DescribeTable(page, DrillDownTable), "The drill-down should show the good's new name");
    }

    /// <summary>
    /// An icon stored while the drill-down is open appears in its good's row without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionWorkforceStoredIconAppearsInDrillDown()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(7, "Wood", "Holz", IconReference(7)));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5)))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, Rows(page, WorkforceTable), "The page should show the island and the region row"), PageTestHost.WaitBound);
        await SelectAsync(page, 0, 1);
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, Rows(page, DrillDownTable), "The drill-down should show the good"), PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("tbody img"), "The good should show no icon before its PNG is stored");

        // Act
        await host.StoreIconAsync(IconReference(7));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"/icons/{IconReference(7)}", page.FindAll("table")[DrillDownTable].QuerySelector("tbody td img")?.GetAttribute("src"), "The stored icon should appear without a reload"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A trade-routes notice of the profile and a tick of another profile make the page read nothing and leave its table and
    /// open drill-down; a later catalog notice does read, and the drill-down stays.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionWorkforceTradeRoutesNoticeOrOtherProfileLeavesPage()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5))))));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreProfileAsync(_profile, ProfileName);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, Rows(page, WorkforceTable), "The page should show the island and the region row"), PageTestHost.WaitBound);
        await SelectAsync(page, 0, 1);
        await page.WaitForAssertionAsync(() => Assert.AreEqual(AlphaDrillDownHeading, DrillDownHeading(page), "The selection should open the drill-down"), PageTestHost.WaitBound);

        // Act
        await StoreTradeRoutesAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_otherProfile, 10, PageTestHost.Island(Session, 1, Beta, Entry(8, 9, (Workers, 9)))));
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(9, "Clay", "Lehm", null));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(3, source.Reads, "The catalog notice should cause one more read"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual([_profile, _profile, _profile], source.Reads.ToList(), "Only the load, the selection and the catalog should read, never the trade routes or the other profile's tick");
        Assert.AreSequenceEqual(PageTestHost.Expect(WorkersHeader, "Alpha|5", "Region total|5"), DescribeTable(page, WorkforceTable), "The shown table should stay unchanged");
        Assert.AreEqual(AlphaDrillDownHeading, DrillDownHeading(page), "The drill-down should stay open");
    }

    /// <summary>
    /// A region whose islands have entries but no type with a non-zero sum shows the text of E2 instead of the table, under the
    /// workforce heading, even while another region has workforce.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The heading of the page</param>
    /// <param name="expected">The text of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, EnglishHeading, "No workforce in this region in the latest tick.")]
    [DataRow(UiLanguage.German, GermanHeading, "Keine Arbeitskräfte in dieser Region im letzten Tick.")]
    public async Task RegionWorkforceRegionWithoutWorkforceShowsNoWorkforceText(UiLanguage language, string heading, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1), Entry(8, 1, (Workers, 0), (0, 0))), PageTestHost.Island(OtherSession, 1, Beta, Entry(7, 1, (Workers, 5)))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "A region without workforce should show the text of E2"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should stay the workforce's");
        Assert.IsEmpty(page.FindAll("table"), "A region without workforce should show no table");
    }

    /// <summary>
    /// A region none of whose islands has entries in the latest tick shows the text of E3 instead of the table, under the
    /// workforce heading, even while another region has values.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The heading of the page</param>
    /// <param name="expected">The text of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, EnglishHeading, "No values for this region in the latest tick.")]
    [DataRow(UiLanguage.German, GermanHeading, "Keine Werte für diese Region im letzten Tick.")]
    public async Task RegionWorkforceRegionWithoutValuesShowsNoValuesText(UiLanguage language, string heading, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, -10, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5)))),
                                   PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha), PageTestHost.Island(OtherSession, 1, Beta, Entry(7, 1, (Workers, 5)))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "A region without values in the latest tick should show the text of E3"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should stay the workforce's");
        Assert.IsEmpty(page.FindAll("table"), "A region without values should show no table, nor older values");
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
    [DataRow(UiLanguage.English, NoDataState, "Regions", "No data yet. The pages fill once the Companion sends data.")]
    [DataRow(UiLanguage.German, NoDataState, "Regionen", "Noch keine Daten. Die Seiten füllen sich, sobald der Companion Daten sendet.")]
    public async Task RegionWorkforceStatusTextShowsRegionsHeading(UiLanguage language, string state, string heading, string expected)
    {
        // Arrange
        using var source = CreateStatusSource(state);

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), $"The page should show the text of the state {state}"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.AreEqual($"Censio – {heading}", TabTitle(host, page), "The tab title should be the regions title");
        Assert.HasCount(1, page.FindComponents<DataStatus>(), "The page should show the banner as the other data pages do");
        Assert.IsEmpty(page.FindAll("table"), "The page should show no table");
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
    public async Task RegionWorkforceAddressNamingNothingShowsNotFound(string profile, string session)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5)))));

        // Act
        var page = host.Render<RegionWorkforce>(UiLanguage.English,
                                                parameters => parameters.Add(workforce => workforce.Profile, profile)
                                                                        .Add(workforce => workforce.Session, session));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(NotFoundText, PageTestHost.Text(page), "An address naming nothing should show the not-found text"), PageTestHost.WaitBound);

        Assert.AreEqual("Regions", page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.AreEqual("Censio – Regions", TabTitle(host, page), "The tab title should be the regions title");
        Assert.IsEmpty(page.FindAll("table"), "An address naming nothing should show no table");
        Assert.DoesNotContain("As of", PageTestHost.Text(page), "A page that is not found should show no as-of line");
        Assert.DoesNotContain(session, PageTestHost.Text(page), "The page should not echo the session of the address");
    }

    /// <summary>
    /// A failed read for a selected cell shows the reload text in place of the table, under the regions heading, and no
    /// drill-down.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The regions heading of the language</param>
    /// <param name="expected">The reload text of the language</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, "Regions", "The data cannot be read right now. Reload the page to try again.")]
    [DataRow(UiLanguage.German, "Regionen", "Die Daten können gerade nicht gelesen werden. Laden Sie die Seite neu, um es erneut zu versuchen.")]
    public async Task RegionWorkforceSelectionReadFailureShowsReloadText(UiLanguage language, string heading, string expected)
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5))))));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = Render(host, language, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, Rows(page, WorkforceTable), "The page should show the island and the region row"), PageTestHost.WaitBound);

        source.Store(_profile, FailedRead());

        // Act
        await SelectAsync(page, 0, 1);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "A failed read for a selected cell should show the reload text"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.IsEmpty(page.FindAll("table"), "The reload text should show in place of the table");
        Assert.IsEmpty(page.FindAll("h2"), "A failed read should show no drill-down");
    }

    /// <summary>
    /// A read for a selected cell that finds the region gone shows the not-found text, and one that finds the profile without
    /// data the no-data text, each under the regions heading, as a load would.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="gone">The read for the selection: <c>RegionGone</c> (the session in no region) or <c>NoData</c></param>
    /// <param name="heading">The regions heading of the language</param>
    /// <param name="expected">The text of the case</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, RegionGoneState, "Regions", NotFoundText)]
    [DataRow(UiLanguage.German, RegionGoneState, "Regionen", "Nicht gefunden.")]
    [DataRow(UiLanguage.English, NoDataState, "Regions", "No data yet. The pages fill once the Companion sends data.")]
    [DataRow(UiLanguage.German, NoDataState, "Regionen", "Noch keine Daten. Die Seiten füllen sich, sobald der Companion Daten sendet.")]
    public async Task RegionWorkforceSelectionAfterRegionGoneShowsNotFound(UiLanguage language, string gone, string heading, string expected)
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5))))));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = Render(host, language, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, Rows(page, WorkforceTable), "The page should show the island and the region row"), PageTestHost.WaitBound);

        source.Store(_profile, GoneRead(gone));

        // Act
        await SelectAsync(page, 0, 1);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), $"The read for the selection should show the text of the case {gone}"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.IsEmpty(page.FindAll("table"), "The text should show in place of the table");
        Assert.IsEmpty(page.FindAll("h2"), "The page should show no drill-down");
    }

    /// <summary>
    /// More than 50 types with a non-zero sum show the 50 with the largest region total, ties by GUID, and the line of the
    /// count follows the table: of types 1 to 50 with <c>1</c> and type 51 with <c>2</c>, type 51 comes first and type 50 is
    /// dropped.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="islandHeader">The island column's header of the language</param>
    /// <param name="fallbackFormat">The workforce fallback name of the language</param>
    /// <param name="expected">The line of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, "Island", "Workforce {0}", "Showing 50 of 51 workforce types.")]
    [DataRow(UiLanguage.German, "Insel", "Arbeitskraft {0}", "50 von 51 Arbeitskraftarten angezeigt.")]
    public async Task RegionWorkforceRenderShowsTypesCapLine(UiLanguage language, string islandHeader, string fallbackFormat, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(1, 1, [.. Enumerable.Range(1, RegionWorkforceBuilder.MaxTypes).Select(guid => (guid, 1)), (RegionWorkforceBuilder.MaxTypes + 1, 2)]))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, Paragraphs(page), "The line of the count should follow the table"), PageTestHost.WaitBound);

        List<int> shown = [RegionWorkforceBuilder.MaxTypes + 1, .. Enumerable.Range(1, RegionWorkforceBuilder.MaxTypes - 1)];

        Assert.AreEqual(string.Join('|', [islandHeader, .. shown.Select(guid => string.Format(CultureInfo.InvariantCulture, fallbackFormat, guid))]), DescribeTable(page, WorkforceTable)[0], "The 50 types with the largest region total, ties by GUID, should be shown");
    }

    /// <summary>
    /// A selection reads the profile once more through the page reader and shows the cell's drill-down from that read: the
    /// source's state changed between the load and the selection, and the page shows the new figures.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionWorkforceSelectionReadsThroughPageReader()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5))))));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(WorkersHeader, "Alpha|5", "Region total|5"), DescribeTable(page, WorkforceTable), "The page should show the load's table"), PageTestHost.WaitBound);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5)), Entry(9, 2, (Workers, 4))))));

        // Act
        await SelectAsync(page, 0, 1);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(DrillDownHeader, "|Good 7|1|5", "|Good 9|2|4"), DescribeTable(page, DrillDownTable), "The drill-down should come from the selection's read"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect(WorkersHeader, "Alpha|9", "Region total|9"), DescribeTable(page, WorkforceTable), "The table should come from the same read");
        Assert.AreSequenceEqual([_profile, _profile], source.Reads.ToList(), "The load and the selection should each read the profile once through the page reader");
    }

    /// <summary>
    /// A change of the address from region A's page, with a drill-down open, to region B's never shows A's table or drill-down
    /// under B's address: while B's read is in flight the page shows the loading text without a table, and afterwards B's
    /// table without a drill-down and B's region link.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionWorkforceAddressChangeToOtherRegionShowsOtherRegion()
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        var state = CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5))), PageTestHost.Island(OtherSession, 1, Beta, Entry(8, 3, (Workers, 4))));

        source.Hold(state);
        source.Store(_profile, StoredRead(state));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, Rows(page, WorkforceTable), "Region A's page should show its island and the region row first"), PageTestHost.WaitBound);
        await SelectAsync(page, 0, 1);
        await page.WaitForAssertionAsync(() => Assert.AreEqual(AlphaDrillDownHeading, DrillDownHeading(page), "Region A's drill-down should open"), PageTestHost.WaitBound);

        source.EvictOnCheck(_profile);

        // Act
        page.Render(parameters => parameters.Add(workforce => workforce.Session, OtherSession.ToString(CultureInfo.InvariantCulture)));

        // Assert
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.Contains("Loading…", PageTestHost.Text(page), "While region B's read is in flight the page should show the loading text"), PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("table"), "While region B's read is in flight the page should show no table of region A");
        Assert.IsEmpty(page.FindAll("h2"), "While region B's read is in flight the page should show no drill-down of region A");

        source.ReleaseReads();

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(WorkersHeader, "Beta|4", "Region total|4"), DescribeTable(page, WorkforceTable), "After the read the page should show region B's table"), PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("h2"), "Region B's page should show no drill-down of region A's cell");
        Assert.AreEqual(NotPressed, Pressed(page), "No cell of region B should be marked pressed");
        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{OtherSession}", RegionLink(page), "The region line should link to region B");
    }

    /// <summary>
    /// Creates an entry with a building count and a workforce map; generation, consumption and perfect values 1, delta 0.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="buildings">The building count</param>
    /// <param name="workforce">The workforce amounts by GUID</param>
    /// <returns>The entry</returns>
    private static ContractTickEntry Entry(int productGuid, int buildings, params (int Guid, int Amount)[] workforce)
    {
        return new ContractTickEntry
               {
                   ProductGuid = productGuid,
                   Generation = 1f,
                   Consumption = 1f,
                   Delta = 0f,
                   PerfectGeneration = 1f,
                   PerfectConsumption = 1f,
                   BuildingCount = buildings,
                   Maintenance = 0,
                   Income = null,
                   Profit = 0,
                   SummedProductivity = 1f,
                   AverageProductivity = 100f,
                   WorkforceAmounts = workforce.ToDictionary(pair => pair.Guid, pair => pair.Amount),
                   BuildingAmounts = new Dictionary<int, int>()
               };
    }

    /// <summary>
    /// Gives the JSON of a catalog workforce entry.
    /// </summary>
    /// <param name="guid">The workforce GUID</param>
    /// <param name="english">The English name, or <see langword="null" /></param>
    /// <param name="german">The German name, or <see langword="null" /></param>
    /// <returns>The JSON</returns>
    private static string WorkforceEntry(int guid, string? english, string? german)
    {
        var names = new List<string>();

        if (english is not null)
        {
            names.Add($"\"en\":{System.Text.Json.JsonSerializer.Serialize(english)}");
        }

        if (german is not null)
        {
            names.Add($"\"de\":{System.Text.Json.JsonSerializer.Serialize(german)}");
        }

        return string.Create(CultureInfo.InvariantCulture, $"{{\"guid\":{guid},\"kind\":\"workforce\",\"names\":{{{string.Join(',', names)}}},\"regionGuid\":null,\"regionTypes\":null,\"icon\":null}}");
    }

    /// <summary>
    /// Gives the addresses of the island details of islands of session 3245.
    /// </summary>
    /// <param name="islandIds">The island IDs, in order</param>
    /// <returns>The addresses</returns>
    private static List<string> ExpectedIslandLinks(params int[] islandIds)
    {
        return [.. islandIds.Select(id => PageAddress.IslandLink(_profile, new IslandKey(Session, (byte)id, 0)))];
    }

    /// <summary>
    /// Gives the tick of <see cref="RegionWorkforceTickClosesDrillDownOfZeroOrUnshownCell" />: island Alpha's type 100 becomes
    /// <c>0</c> while Beta keeps the column, or 50 types of total 10 each push type 100 (total 8) beyond the 50 shown.
    /// </summary>
    /// <param name="change">The change: <c>Zero</c> or <c>Unshown</c></param>
    /// <returns>The tick</returns>
    private static ContractTick ClosingTick(string change)
    {
        var alpha = change == ZeroCase
                        ? Entry(7, 1, (Workers, 0))
                        : Entry(7, 1, [(Workers, 5), .. Enumerable.Range(1001, RegionWorkforceBuilder.MaxTypes).Select(guid => (guid, 10))]);

        return PageTestHost.Tick(_profile, 10, PageTestHost.Island(Session, 1, Alpha, alpha), PageTestHost.Island(Session, 2, Beta, Entry(7, 1, (Workers, 3))));
    }

    /// <summary>
    /// Gives a line the table shows after the tick of <see cref="ClosingTick" />: Alpha's <c>0</c>, or Beta's row of 50 zeros.
    /// </summary>
    /// <param name="change">The change: <c>Zero</c> or <c>Unshown</c></param>
    /// <returns>The line</returns>
    private static string ExpectedLineAfterClosingTick(string change)
    {
        return change == ZeroCase
                   ? "Alpha|0"
                   : string.Join('|', [Beta, .. Enumerable.Repeat("0", RegionWorkforceBuilder.MaxTypes)]);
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
    /// Gives a failed read result.
    /// </summary>
    /// <returns>The read result</returns>
    private static ProfileStateRead FailedRead()
    {
        return new ProfileStateRead
               {
                   State = null,
                   Failure = new SqliteException("test read failure", 1)
               };
    }

    /// <summary>
    /// Gives the read result of a profile without data (<c>NoData</c>: no tick), whose region of the address holds no entries
    /// (<c>EmptyRegion</c>: island Alpha listed without entries) or is gone (<c>RegionGone</c>: only an island of another
    /// region).
    /// </summary>
    /// <param name="gone">The case</param>
    /// <returns>The read result</returns>
    private static ProfileStateRead GoneRead(string gone)
    {
        return gone switch
               {
                   NoDataState => StoredRead(new StoredProfileState
                                             {
                                                 LatestTradeRoutes = null,
                                                 Profile = new StoredProfile
                                                           {
                                                               Id = _profile,
                                                               Name = ProfileName
                                                           },
                                                 LatestTick = null,
                                                 Islands = []
                                             }),
                   EmptyRegionState => StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha))),
                   _ => StoredRead(CreateState(PageTestHost.Island(OtherSession, 1, Beta, Entry(7, 1, (Workers, 5)))))
               };
    }

    /// <summary>
    /// Creates the fake source of a state of <see cref="RegionWorkforceStatusTextShowsRegionsHeading" />: a read held until
    /// released, a failed read, or a profile without a tick.
    /// </summary>
    /// <param name="state">The state</param>
    /// <returns>The source</returns>
    private static FakeProfileStateSource CreateStatusSource(string state)
    {
        var source = new FakeProfileStateSource(state == LoadingState);
        var read = state switch
                   {
                       LoadingState => StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, (Workers, 5))))),
                       FailedState => FailedRead(),
                       _ => GoneRead(NoDataState)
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
    /// Renders the workforce of a session of the test profile.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <param name="session">The session GUID of the address</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<RegionWorkforce> Render(PageTestHost host, UiLanguage language, int session)
    {
        return host.Render<RegionWorkforce>(language,
                                            parameters => parameters.Add(page => page.Profile, ProfileText)
                                                                    .Add(page => page.Session, session.ToString(CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Gives the text of the page's tab title.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="page">The rendered page</param>
    /// <returns>The title</returns>
    private static string TabTitle(PageTestHost host, IRenderedComponent<RegionWorkforce> page)
    {
        var content = page.FindComponent<PageTitle>().Instance.ChildContent ?? throw new AssertFailedException("The page title should have content");

        return PageTestHost.Text(host.Context.Render(content)).Trim();
    }

    /// <summary>
    /// Gives the address of the region link in the line under the heading.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The address, or an empty text without a link</returns>
    private static string RegionLink(IRenderedComponent<RegionWorkforce> page)
    {
        return page.FindAll("p a") is [var first, ..]
                   ? first.GetAttribute("href") ?? string.Empty
                   : string.Empty;
    }

    /// <summary>
    /// Gives the cells of each body row of one of the page's tables, the region row included; no rows when the page does not
    /// show the table.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="table">The index of the table</param>
    /// <returns>The rows</returns>
    private static List<List<IElement>> RowCells(IRenderedComponent<RegionWorkforce> page, int table)
    {
        return [.. page.FindAll("table").Skip(table).Take(1).SelectMany(element => element.QuerySelectorAll("tbody tr, tfoot tr")).Select(row => row.QuerySelectorAll("td, th").ToList())];
    }

    /// <summary>
    /// Gives the cell texts of each body row of one of the page's tables, each with its runs of white space made one space.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="table">The index of the table</param>
    /// <returns>The rows</returns>
    private static List<List<string>> Rows(IRenderedComponent<RegionWorkforce> page, int table)
    {
        return [.. RowCells(page, table).Select(cells => cells.Select(cell => Normalize(cell.TextContent)).ToList())];
    }

    /// <summary>
    /// Describes one of the page's tables: its header cells joined by <c>|</c>, then each body row's cells joined by <c>|</c>;
    /// no lines when the page does not show the table.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="table">The index of the table</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeTable(IRenderedComponent<RegionWorkforce> page, int table)
    {
        var header = page.FindAll("table").Skip(table).Take(1).Select(element => string.Join('|', element.QuerySelectorAll("thead th, thead td").Select(cell => Normalize(cell.TextContent))));

        return [.. header, .. Rows(page, table).Select(cells => string.Join('|', cells))];
    }

    /// <summary>
    /// Gives the addresses of the links in the island cells of the workforce table, the region row left out.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The addresses in row order, an empty text for a cell without a link</returns>
    private static List<string> IslandLinks(IRenderedComponent<RegionWorkforce> page)
    {
        return [.. RowCells(page, WorkforceTable).SkipLast(1).Select(cells => cells[0].QuerySelector("a")?.GetAttribute("href") ?? string.Empty)];
    }

    /// <summary>
    /// Gives the addresses of the links in one cell of each body row of one of the page's tables.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="table">The index of the table</param>
    /// <param name="cell">The index of the cell</param>
    /// <returns>The addresses in row order, an empty text for a cell without a link</returns>
    private static List<string> CellLinks(IRenderedComponent<RegionWorkforce> page, int table, int cell)
    {
        return [.. RowCells(page, table).Select(cells => cells[cell].QuerySelector("a")?.GetAttribute("href") ?? string.Empty)];
    }

    /// <summary>
    /// Marks each cell of each row of the workforce table, the region row included, as <c>B</c> when it holds a button and
    /// <c>-</c> otherwise, joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The marks per row</returns>
    private static List<string> ButtonMarks(IRenderedComponent<RegionWorkforce> page)
    {
        return [.. RowCells(page, WorkforceTable).Select(cells => string.Join('|', cells.Select(cell => cell.QuerySelector("button") is null ? "-" : "B")))];
    }

    /// <summary>
    /// Gives the button of a cell of the workforce table.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="row">The index of the row</param>
    /// <param name="column">The index of the cell</param>
    /// <returns>The button</returns>
    private static IElement CellButton(IRenderedComponent<RegionWorkforce> page, int row, int column)
    {
        return RowCells(page, WorkforceTable)[row][column].QuerySelector("button") ?? throw new AssertFailedException($"The cell {row}/{column} should be a button");
    }

    /// <summary>
    /// Selects a cell of the workforce table by clicking its button. The button is found and clicked in one step on the
    /// dispatcher, because a render between the two replaces its click handler.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="row">The index of the row</param>
    /// <param name="column">The index of the cell</param>
    /// <returns>A task that completes when the click was handled</returns>
    private static Task SelectAsync(IRenderedComponent<RegionWorkforce> page, int row, int column)
    {
        return page.InvokeAsync(() => CellButton(page, row, column).ClickAsync(new MouseEventArgs()));
    }

    /// <summary>
    /// Gives the <c>aria-pressed</c> values of the buttons of the workforce table in document order, joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The values</returns>
    private static string Pressed(IRenderedComponent<RegionWorkforce> page)
    {
        return string.Join('|', RowCells(page, WorkforceTable).SelectMany(cells => cells).Select(cell => cell.QuerySelector("button")).OfType<IElement>().Select(button => button.GetAttribute("aria-pressed") ?? "<none>"));
    }

    /// <summary>
    /// Gives the text of the drill-down heading, or an empty text when the page shows none.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The text</returns>
    private static string DrillDownHeading(IRenderedComponent<RegionWorkforce> page)
    {
        return string.Join('|', page.FindAll("h2").Select(heading => Normalize(heading.TextContent)));
    }

    /// <summary>
    /// Gives the texts of the page's paragraphs, each with its runs of white space made one space.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The texts</returns>
    private static List<string> Paragraphs(IRenderedComponent<RegionWorkforce> page)
    {
        return [.. page.FindAll("p").Select(paragraph => Normalize(paragraph.TextContent))];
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