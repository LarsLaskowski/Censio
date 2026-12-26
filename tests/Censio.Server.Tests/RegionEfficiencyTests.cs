using System.Collections.Concurrent;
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
/// Tests for the efficiency of a region, <see cref="RegionEfficiency" />: the table of islands is the page's first table,
/// the table of goods its second.
/// </summary>
[TestClass]
public sealed class RegionEfficiencyTests
{
    #region Constants

    /// <summary>
    /// The text of a cell without a value.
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
    /// The index of the table of islands among the page's tables.
    /// </summary>
    private const int IslandTable = 0;

    /// <summary>
    /// The index of the table of goods among the page's tables.
    /// </summary>
    private const int GoodsTable = 1;

    /// <summary>
    /// The index of the good's cell in a row of the table of goods.
    /// </summary>
    private const int GoodCell = 1;

    /// <summary>
    /// The index of the island's cell in a row of the table of goods.
    /// </summary>
    private const int IslandCell = 2;

    /// <summary>
    /// The index of the perfect production's cell in a row of the table of goods.
    /// </summary>
    private const int PerfectCell = 4;

    /// <summary>
    /// The index of the efficiency's cell in a row of the table of goods.
    /// </summary>
    private const int EfficiencyCell = 5;

    /// <summary>
    /// How long the test waits to see that nothing changes, in milliseconds.
    /// </summary>
    private const int NegativeWaitMilliseconds = 400;

    /// <summary>
    /// The not-found text in English.
    /// </summary>
    private const string NotFoundText = "Not found.";

    /// <summary>
    /// The state of a page waiting for its read, in <see cref="RegionEfficiencyStatusTextShowsRegionsHeading" />.
    /// </summary>
    private const string LoadingState = "Loading";

    /// <summary>
    /// The state of a page after a failed read, in <see cref="RegionEfficiencyStatusTextShowsRegionsHeading" />.
    /// </summary>
    private const string FailedState = "Failed";

    /// <summary>
    /// The heading of the page in English.
    /// </summary>
    private const string EnglishHeading = "Efficiency";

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
    /// Initializes a new instance of the <see cref="RegionEfficiencyTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public RegionEfficiencyTests(TestContext testContext)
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
    /// The page of a region shows the heading and tab title <c>Efficiency</c>, the line <c>&lt;region&gt; · &lt;profile&gt;</c>
    /// with the region linking to its island list, the banner, the as-of time of the latest tick, the productivity of the
    /// region, the table of islands and the table of goods with the columns of the spec, from the latest tick only: island
    /// Alpha (3 buildings at a summed <c>2.7</c>, <c>2.24</c> of a perfect <c>2</c>) and Beta (1 building at <c>0.5</c>,
    /// <c>1.5</c> of <c>1.75</c>) give the region <c>80%</c>, the islands <c>50%</c> and <c>90%</c>, and the rows <c>86%</c> and
    /// <c>112%</c>; each name links to its page.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The heading of the spec</param>
    /// <param name="regionLine">The line under the heading</param>
    /// <param name="productivityLine">The line of the region's productivity</param>
    /// <param name="tables">The header line and the rows of each table, cells joined by <c>|</c></param>
    /// <param name="banner">The Companion banner in the language shown</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English,
             EnglishHeading,
             "Latium · Rome",
             "Productivity of the region: 80%",
             new[] { "Island|Productivity", "Beta|50%", "Alpha|90%", "|Good|Island|Production|Perfect production|Efficiency|Productivity|Buildings", "|Good 7|Beta|1.50|1.75|86%|50%|1", "|Good 7|Alpha|2.24|2.00|112%|90%|3" },
             "The Companion is not connected.")]
    [DataRow(UiLanguage.German,
             "Effizienz",
             "Latium DE · Rome",
             "Produktivität der Region: 80 %",
             new[] { "Insel|Produktivität", "Beta|50 %", "Alpha|90 %", "|Ware|Insel|Produktion|Optimale Produktion|Effizienz|Produktivität|Gebäude", "|Ware 7|Beta|1,50|1,75|86 %|50 %|1", "|Ware 7|Alpha|2,24|2,00|112 %|90 %|3" },
             "Der Companion ist nicht verbunden.")]
    public async Task RegionEfficiencyRenderShowsHeadingRegionLineTablesAndAsOf(UiLanguage language, string heading, string regionLine, string productivityLine, string[] tables, string banner)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreProfileAsync(_profile, ProfileName);
        await StoreLatiumCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, -10, PageTestHost.Island(Session, 1, Alpha, Entry(7, 9f, 1f, 1, 1f, 100f))),
                                   PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 2.24f, 2f, 3, 2.7f, 90f)), PageTestHost.Island(SecondSession, 1, Beta, Entry(7, 1.5f, 1.75f, 1, 0.5f, 50f))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 2, PageTestHost.WaitBound);

        var line = page.FindAll("p").First(paragraph => paragraph.QuerySelector("a") is not null);
        var beta = new IslandKey(SecondSession, 1, 0);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should be the efficiency's");
        Assert.AreEqual($"Censio – {heading}", TabTitle(host, page), "The tab title should name the efficiency");
        Assert.AreEqual(regionLine, Normalize(line.TextContent), "The line under the heading should name the region and the profile");
        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{Session}", line.QuerySelector("a")?.GetAttribute("href"), "The region should link to its island list");
        Assert.AreEqual(banner, page.Find(".mud-alert").TextContent.Trim(), "The page should show the Companion banner in the language shown");
        Assert.AreEqual(_baseReceiveTime, page.FindComponent<DataStatus>().Instance.AsOf, "The as-of time should be the latest tick's");
        Assert.Contains(productivityLine, Paragraphs(page), "The page should show the productivity of the region");
        Assert.AreSequenceEqual(tables, DescribeTables(page), "The tables should have the spec's columns in order and the latest tick's figures");
        Assert.AreSequenceEqual(PageTestHost.Expect(PageAddress.IslandLink(_profile, beta), PageAddress.IslandLink(_profile, new IslandKey(Session, 1, 0))), CellLinks(page, IslandTable, 0), "Each island of the table of islands should link to its island detail");
        Assert.AreEqual(PageAddress.GoodLink(_profile, beta, 7), CellLinks(page, GoodsTable, GoodCell)[0], "The good should link to its page on the island");
        Assert.AreEqual(PageAddress.IslandLink(_profile, beta), CellLinks(page, GoodsTable, IslandCell)[0], "The island of a row should link to its island detail");
        Assert.IsTrue(page.FindAll(".mud-simple-table")[GoodsTable].ClassList.Contains("mt-4"), "The table of goods should stand 16 pixels below the table of islands");
    }

    /// <summary>
    /// A row without efficiency shows a dash and sorts after every row with a value, a very large ratio among them shown in
    /// full digits; a production or productivity that is no value shows a dash in its cell.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [TestCategory("AC3")]
    public async Task RegionEfficiencyRenderRowWithoutRatioShowsDashLast()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session,
                                                                         1,
                                                                         Alpha,
                                                                         Entry(1, 1f, 0f, 0, 0f, null),
                                                                         Entry(2, 2.24f, 2f, 1, 1f, 100f),
                                                                         Entry(3, 1f, 2f, 1, 1f, 100f),
                                                                         Entry(4, null, 1f, 1, 1f, 100f),
                                                                         Entry(5, float.MaxValue, float.Epsilon, 1, 1f, 100f))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 5, PageTestHost.WaitBound);

        var rows = GoodsRows(page);
        var huge = rows[2][EfficiencyCell];

        Assert.AreEqual("Good 3|Good 2|Good 5|Good 1|Good 4", string.Join('|', rows.Select(cells => cells[GoodCell])), "The rows without efficiency should come after every row with one");
        Assert.AreEqual($"50%|112%|{huge}|{Dash}|{Dash}", string.Join('|', rows.Select(cells => cells[EfficiencyCell])), "A row without efficiency should show a dash");
        Assert.AreEqual('%', huge[^1], "The very large ratio should show as a percent");
        Assert.AreEqual(string.Empty, huge[..^1].Trim("0123456789".ToCharArray()), $"The very large ratio should show in full digits, not as {huge}");
        Assert.AreEqual(Dash, rows[3][6], "A productivity that is no value should show a dash");
        Assert.AreEqual(Dash, rows[4][3], "A production that is no value should show a dash");
    }

    /// <summary>
    /// The rows are ordered by rounded efficiency, the lowest first, then by island name and good name as shown, letter case
    /// ignored, then island key, then product GUID: the raw <c>49.6</c> and <c>50.4</c> tie with <c>50</c>.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionEfficiencyRenderOrdersRowsByRatioIslandAndGood()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Zeta", "Zeta", null),
                                     PageTestHost.GoodEntry(2, "apple", "apple", null),
                                     PageTestHost.GoodEntry(3, "Mango", "Mango", null),
                                     PageTestHost.GoodEntry(20, "Same", "Same", null),
                                     PageTestHost.GoodEntry(21, "Same", "Same", null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Beta, Entry(1, 62f, 125f, 1, 1f, 100f), Entry(3, 1f, 10f, 1, 1f, 100f)),
                                                     PageTestHost.Island(Session, 2, "alpha", Entry(21, 3f, 6f, 1, 1f, 100f), Entry(1, 1f, 2f, 1, 1f, 100f), Entry(2, 63f, 125f, 1, 1f, 100f), Entry(20, 2f, 4f, 1, 1f, 100f)),
                                                     PageTestHost.Island(Session, 3, "alpha", Entry(2, 1f, 2f, 1, 1f, 100f))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 7, PageTestHost.WaitBound);

        string[] expected = ["Mango Beta 10.00", "apple alpha 125.00", "apple alpha 2.00", "Same alpha 4.00", "Same alpha 6.00", "Zeta alpha 2.00", "Zeta Beta 125.00"];

        Assert.AreSequenceEqual(expected, [.. GoodsRows(page).Select(cells => $"{cells[GoodCell]} {cells[IslandCell]} {cells[PerfectCell]}")], "The rows should be ordered by rounded efficiency, island name and good name ignoring case, island key and GUID");
    }

    /// <summary>
    /// The islands are ordered by rounded productivity, the lowest first, an island without productivity last, then by
    /// name as shown, letter case ignored, then by key: the raw <c>49.6</c> and <c>50.4</c> tie with <c>50</c>.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionEfficiencyRenderOrdersIslandsByProductivityAndName()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Beta, Entry(1, 1f, 1f, 1, 0.5f, 50f)),
                                                     PageTestHost.Island(Session, 2, "alpha", Entry(1, 1f, 1f, 1, 0.504f, 50f)),
                                                     PageTestHost.Island(Session, 3, "alpha", Entry(1, 1f, 1f, 1, 0.5f, 50f)),
                                                     PageTestHost.Island(Session, 4, "Gamma", Entry(1, 1f, 1f, 1, 0.1f, 10f)),
                                                     PageTestHost.Island(Session, 5, "Delta", Entry(1, 1f, 1f, 0, 0f, null)),
                                                     PageTestHost.Island(Session, 6, "Epsilon", Entry(1, 1f, 1f, 1, 0.496f, 50f))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 6, PageTestHost.WaitBound);

        string[] expected = ["Gamma|10%", "alpha|50%", "alpha|50%", "Beta|50%", "Epsilon|50%", $"Delta|{Dash}"];

        Assert.AreSequenceEqual(expected, DescribeRows(page, IslandTable), "The islands should be ordered by rounded productivity, without productivity last, then by name ignoring case");
        Assert.AreSequenceEqual(ExpectedIslandLinks(4, 2, 3, 1, 6, 5), CellLinks(page, IslandTable, 0), "Islands of the same name should be ordered by key");
    }

    /// <summary>
    /// With more than 500 rows, 500 show and the line of the count follows the table of goods.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The line of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "Showing 500 of 501 rows.")]
    [DataRow(UiLanguage.German, "500 von 501 Zeilen angezeigt.")]
    public async Task RegionEfficiencyRenderShowsCapLine(UiLanguage language, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, [.. Enumerable.Range(1, 501).Select(guid => Entry(guid, 1f, 1f, 1, 1f, 100f))])));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 500, PageTestHost.WaitBound);

        Assert.Contains(expected, Paragraphs(page), "The line of the count should follow the table");
    }

    /// <summary>
    /// A good the catalog lacks is named by the fallback of the language without an icon, a good whose icon is not stored
    /// shows none, a good with a stored icon shows it, an island with an empty name shows the unnamed text in both tables,
    /// and a region without a catalog entry is named as on the island list.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="names">The good names in row order, joined by <c>|</c></param>
    /// <param name="icons">The icon addresses in row order, joined by <c>|</c>, empty for none</param>
    /// <param name="unnamed">The unnamed island text of the language</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, "Clay|Good 8|Wood", "||/icons/{0}", "Unnamed island")]
    [DataRow(UiLanguage.German, "Holz|Lehm|Ware 8", "/icons/{0}||", "Unbenannte Insel")]
    public async Task RegionEfficiencyRenderShowsFallbackNamesWithoutIcon(UiLanguage language, string names, string icons, string unnamed)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(7, "Wood", "Holz", IconReference(7)), PageTestHost.GoodEntry(9, "Clay", "Lehm", IconReference(9)));
        await host.StoreIconAsync(IconReference(7));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, string.Empty, Entry(7, 1f, 1f, 1, 1f, 100f), Entry(8, 1f, 1f, 1, 1f, 100f), Entry(9, 1f, 1f, 1, 1f, 100f))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 3, PageTestHost.WaitBound);

        var rows = GoodsRows(page);
        var shownIcons = page.FindAll("table")[GoodsTable].QuerySelectorAll("tbody tr").Select(row => row.QuerySelector("td img")?.GetAttribute("src") ?? string.Empty);

        Assert.AreEqual(names, string.Join('|', rows.Select(cells => cells[GoodCell])), "A good the catalog lacks should take the fallback name of the language");
        Assert.AreEqual(icons.Replace("{0}", IconReference(7), StringComparison.Ordinal), string.Join('|', shownIcons), "Only the good whose icon is stored should show it");
        Assert.AreEqual($"{unnamed}|{unnamed}|{unnamed}", string.Join('|', rows.Select(cells => cells[IslandCell])), "An island with an empty name should show the unnamed text in the table of goods");
        Assert.AreEqual(unnamed, GridRows(page, IslandTable)[0][0], "An island with an empty name should show the unnamed text in the table of islands");
        Assert.AreEqual("Region 3245", page.Find("p a").TextContent.Trim(), "A region without a catalog entry should be named as on the island list");
    }

    /// <summary>
    /// A region, island and good name that look like markup show their characters, never markup.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionEfficiencyRenderShowsMarkupNamesAsText()
    {
        // Arrange
        const string regionName = "<b>Latium</b> & <i>co</i>";
        const string islandName = "<b>Isle</b><script>alert(1)</script>";
        const string goodName = "<i>Wood</i>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.RegionEntry(Session, LatiumGuid, regionName, regionName), PageTestHost.GoodEntry(7, goodName, goodName, null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, islandName, Entry(7, 1f, 1f, 1, 1f, 100f))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 1, PageTestHost.WaitBound);

        var row = GoodsRows(page)[0];

        Assert.AreEqual(regionName, page.Find("p a").TextContent.Trim(), "The region name should show its characters");
        Assert.AreEqual(goodName, row[GoodCell], "The good name should show its characters");
        Assert.AreEqual(islandName, row[IslandCell], "The island name should show its characters in the table of goods");
        Assert.AreEqual(islandName, GridRows(page, IslandTable)[0][0], "The island name should show its characters in the table of islands");
        Assert.IsEmpty(page.FindAll("p b, p i, tbody b, tbody i, tbody script"), "No name should be rendered as markup");
    }

    /// <summary>
    /// The address of any session of the region shows the region's page: the larger session GUID of <c>Latium</c> shows the
    /// same heading, region link and rows as the smallest.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionEfficiencyOtherSessionOfRegionShowsSameRegion()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreLatiumCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1f, 2f, 1, 1f, 100f)), PageTestHost.Island(SecondSession, 1, Beta, Entry(7, 3f, 4f, 1, 1f, 100f)), PageTestHost.Island(OtherSession, 1, "Other", Entry(8, 1f, 1f, 1, 1f, 100f))));

        // Act
        var page = Render(host, UiLanguage.English, SecondSession);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 2, PageTestHost.WaitBound);

        Assert.AreEqual(EnglishHeading, page.Find("h1").TextContent.Trim(), "Any session of the region should show the region's page");
        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{Session}", RegionLink(page), "The region should link to the island list of its smallest session");
        Assert.AreSequenceEqual(PageTestHost.Expect("|Good 7|Alpha|1.00|2.00|50%|100%|1", "|Good 7|Beta|3.00|4.00|75%|100%|1"), DescribeRows(page, GoodsTable), "The page should show the rows of the region, not of another");
    }

    /// <summary>
    /// A change of the address from region A's page to region B's never shows A's tables under B's address: while B's read is
    /// in flight the page shows the loading text without a table, and afterwards B's rows and B's region link.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionEfficiencyAddressChangeToOtherRegionShowsOtherRegion()
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        var state = CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1f, 2f, 1, 1f, 100f)), PageTestHost.Island(OtherSession, 1, Beta, Entry(8, 3f, 4f, 1, 1f, 100f)));

        source.Hold(state);
        source.Store(_profile, StoredRead(state));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("|Good 7|Alpha|1.00|2.00|50%|100%|1"), DescribeRows(page, GoodsTable), "Region A's page should show its row first"), PageTestHost.WaitBound);

        source.EvictOnCheck(_profile);

        // Act
        page.Render(parameters => parameters.Add(efficiency => efficiency.Session, OtherSession.ToString(CultureInfo.InvariantCulture)));

        // Assert
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.Contains("Loading…", PageTestHost.Text(page), "While region B's read is in flight the page should show the loading text"), PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("table"), "While region B's read is in flight the page should show no table of region A");

        source.ReleaseReads();

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("|Good 8|Beta|3.00|4.00|75%|100%|1"), DescribeRows(page, GoodsTable), "After the read the page should show region B's row"), PageTestHost.WaitBound);

        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{OtherSession}", RegionLink(page), "The region line should link to region B");
    }

    /// <summary>
    /// A change of the address to region B's session while the first read for region A is in flight discards that read:
    /// the page never shows A's row nor the not-found text and ends at B's rows after one more read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionEfficiencySessionChangedDuringReadShowsOnlyNewRegion()
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1f, 2f, 1, 1f, 100f)), PageTestHost.Island(OtherSession, 1, Beta, Entry(8, 3f, 4f, 1, 1f, 100f)))));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = Render(host, UiLanguage.English, Session);
        var markups = new ConcurrentQueue<string>();

        page.OnMarkupUpdated += (_, _) => markups.Enqueue(page.Markup);

        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        page.Render(parameters => parameters.Add(efficiency => efficiency.Session, OtherSession.ToString(CultureInfo.InvariantCulture)));
        source.ReleaseReads();

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("|Good 8|Beta|3.00|4.00|75%|100%|1"), DescribeRows(page, GoodsTable), "The page should show the rows of the region of its new address"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual([_profile, _profile], source.Reads.ToList(), "The page should read the new region once the old read ended");
        Assert.IsEmpty(markups.Where(markup => markup.Contains(Alpha, StringComparison.Ordinal)).ToList(), "The page should never show the region of its old address");
        Assert.IsEmpty(markups.Where(markup => markup.Contains("Not found.", StringComparison.Ordinal)).ToList(), "The page should never show the not-found text for the region of its new address");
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
    public async Task RegionEfficiencyAddressNamingNothingShowsNotFound(string profile, string session)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1f, 2f, 1, 1f, 100f))));

        var head = host.Context.Render<HeadOutlet>();

        // Act
        var page = host.Render<RegionEfficiency>(UiLanguage.English,
                                                 parameters => parameters.Add(efficiency => efficiency.Profile, profile)
                                                                         .Add(efficiency => efficiency.Session, session));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(NotFoundText, PageTestHost.Text(page), "An address naming nothing should show the not-found text"), PageTestHost.WaitBound);

        Assert.AreEqual("Regions", page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.AreEqual("Censio – Regions", head.Find("title").TextContent, "The tab title should be the regions title");
        Assert.IsEmpty(page.FindAll("table"), "An address naming nothing should show no table");
        Assert.DoesNotContain("As of", PageTestHost.Text(page), "A page that is not found should show no as-of line");
        Assert.DoesNotContain(session, PageTestHost.Text(page), "The page should not echo the session of the address");
    }

    /// <summary>
    /// A region none of whose islands has entries in the latest tick shows the text of E6 instead of the productivity line
    /// and the tables, under the efficiency's heading, even while another region has values.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The heading of the page</param>
    /// <param name="expected">The text of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, EnglishHeading, "No values for this region in the latest tick.")]
    [DataRow(UiLanguage.German, "Effizienz", "Keine Werte für diese Region im letzten Tick.")]
    public async Task RegionEfficiencyRegionWithoutValuesShowsNoValuesText(UiLanguage language, string heading, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, -10, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1f, 2f, 1, 1f, 100f))),
                                   PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha), PageTestHost.Island(OtherSession, 1, Beta, Entry(7, 1f, 2f, 1, 1f, 100f))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "A region without values in the latest tick should show the text of E6"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should stay the efficiency's");
        Assert.IsEmpty(page.FindAll("table"), "A region without values should show no table, nor older values");
        Assert.IsEmpty(Paragraphs(page).Where(paragraph => paragraph.StartsWith("Productivity", StringComparison.Ordinal) || paragraph.StartsWith("Produktivität", StringComparison.Ordinal)).ToList(), "A region without values should show no productivity line");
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
    public async Task RegionEfficiencyStatusTextShowsRegionsHeading(UiLanguage language, string state, string heading, string expected)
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
    /// A stored tick of the profile updates the rows, islands and productivity of the open page without a navigation, and the
    /// page reads no trend.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionEfficiencyTickOfProfileUpdatesRows()
    {
        // Arrange
        var trends = new FakeHistoryTrends();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: trends);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1f, 2f, 1, 0.5f, 50f))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|50%", "|Good 7|Alpha|1.00|2.00|50%|50%|1"), Describe(page), "The page should show the first tick's figures"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 10, PageTestHost.Island(Session, 1, Alpha, Entry(7, 2.24f, 2f, 1, 0.9f, 90f))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|90%", "|Good 7|Alpha|2.24|2.00|112%|90%|1"), Describe(page), "The page should follow the new tick"), PageTestHost.WaitBound);

        Assert.Contains("Productivity of the region: 90%", Paragraphs(page), "The region's productivity should follow the new tick");
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
        Assert.AreEqual(0, trends.CallCount, "The page should read no trend");
    }

    /// <summary>
    /// A stored catalog re-renders the open page with the new names and their order.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionEfficiencyCatalogNoticeShowsNewNamesAndOrder()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Apple", "Apfel", null), PageTestHost.GoodEntry(2, "Berry", "Beere", null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(1, 1f, 1f, 1, 1f, 100f), Entry(2, 1f, 1f, 1, 1f, 100f))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("Apple|Berry", GoodNames(page), "The page should show the first catalog's names"), PageTestHost.WaitBound);

        // Act
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Zucchini", "Zucchini", null), PageTestHost.GoodEntry(2, "Berry", "Beere", null));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Berry|Zucchini", GoodNames(page), "The page should show the new names in their order"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An icon stored while the page is open appears in its good's row without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionEfficiencyStoredIconAppearsLive()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Wood", "Holz", IconReference(1)));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(1, 1f, 1f, 1, 1f, 100f))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForStateAsync(() => GoodsRowCount(page) == 1, PageTestHost.WaitBound);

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
    public async Task RegionEfficiencyTradeRoutesNoticeOrOtherProfileLeavesPage()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1f, 2f, 1, 1f, 100f)))));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreProfileAsync(_profile, ProfileName);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForStateAsync(() => GoodsRowCount(page) == 1, PageTestHost.WaitBound);

        // Act
        await StoreTradeRoutesAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_otherProfile, 10, PageTestHost.Island(Session, 1, Beta, Entry(8, 1f, 4f, 1, 1f, 100f))));
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(9, "Clay", "Lehm", null));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, source.Reads, "The catalog notice should cause one more read"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual([_profile, _profile], source.Reads.ToList(), "Only the first read and the catalog's should read, never for the trade routes or the other profile's tick");
        Assert.AreSequenceEqual(PageTestHost.Expect("|Good 7|Alpha|1.00|2.00|50%|100%|1"), DescribeRows(page, GoodsTable), "The shown rows should stay unchanged");
    }

    /// <summary>
    /// Creates an entry with the figures the efficiency reads; consumption 1, delta 0.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="generation">The generation, or <see langword="null" /></param>
    /// <param name="perfectGeneration">The perfect generation, or <see langword="null" /></param>
    /// <param name="buildings">The building count</param>
    /// <param name="summed">The summed productivity, or <see langword="null" /></param>
    /// <param name="average">The average productivity, or <see langword="null" /></param>
    /// <returns>The entry</returns>
    private static ContractTickEntry Entry(int productGuid, float? generation, float? perfectGeneration, int buildings, float? summed, float? average)
    {
        return new ContractTickEntry
               {
                   ProductGuid = productGuid,
                   Generation = generation,
                   Consumption = 1f,
                   Delta = 0f,
                   PerfectGeneration = perfectGeneration,
                   PerfectConsumption = 1f,
                   BuildingCount = buildings,
                   Maintenance = 0,
                   Income = null,
                   Profit = 0,
                   SummedProductivity = summed,
                   AverageProductivity = average,
                   WorkforceAmounts = new Dictionary<int, int>(),
                   BuildingAmounts = new Dictionary<int, int>()
               };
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
    /// Creates the fake source of a state of <see cref="RegionEfficiencyStatusTextShowsRegionsHeading" />: a read held until
    /// released, a failed read, or a profile without a tick.
    /// </summary>
    /// <param name="state">The state</param>
    /// <returns>The source</returns>
    private static FakeProfileStateSource CreateStatusSource(string state)
    {
        var source = new FakeProfileStateSource(state == LoadingState);
        var read = state switch
                   {
                       LoadingState => StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1f, 2f, 1, 1f, 100f)))),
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
    /// Renders the efficiency of a session of the test profile.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <param name="session">The session GUID of the address</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<RegionEfficiency> Render(PageTestHost host, UiLanguage language, int session)
    {
        return host.Render<RegionEfficiency>(language,
                                             parameters => parameters.Add(page => page.Profile, ProfileText)
                                                                     .Add(page => page.Session, session.ToString(CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Gives the text of the page's tab title.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="page">The rendered page</param>
    /// <returns>The title</returns>
    private static string TabTitle(PageTestHost host, IRenderedComponent<RegionEfficiency> page)
    {
        var content = page.FindComponent<PageTitle>().Instance.ChildContent ?? throw new AssertFailedException("The page title should have content");

        return PageTestHost.Text(host.Context.Render(content)).Trim();
    }

    /// <summary>
    /// Gives the address of the region link in the line under the heading.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The address, or an empty text without a link</returns>
    private static string RegionLink(IRenderedComponent<RegionEfficiency> page)
    {
        return page.FindAll("p a") is [var first, ..]
                   ? first.GetAttribute("href") ?? string.Empty
                   : string.Empty;
    }

    /// <summary>
    /// Gives the number of body rows of the table of goods, or <c>-1</c> while the page does not show both tables.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The number of rows</returns>
    private static int GoodsRowCount(IRenderedComponent<RegionEfficiency> page)
    {
        return page.FindAll("table") is [_, var goods]
                   ? goods.QuerySelectorAll("tbody tr").Length
                   : -1;
    }

    /// <summary>
    /// Gives the cell texts of each body row of one of the page's tables, each with its runs of white space made one space;
    /// no rows when the page does not show the table.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="table">The index of the table</param>
    /// <returns>The rows</returns>
    private static List<List<string>> GridRows(IRenderedComponent<RegionEfficiency> page, int table)
    {
        return [.. page.FindAll("table").Skip(table).Take(1).SelectMany(element => element.QuerySelectorAll("tbody tr")).Select(row => row.QuerySelectorAll("td").Select(cell => Normalize(cell.TextContent)).ToList())];
    }

    /// <summary>
    /// Gives the cell texts of each body row of the table of goods.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The rows</returns>
    private static List<List<string>> GoodsRows(IRenderedComponent<RegionEfficiency> page)
    {
        return GridRows(page, GoodsTable);
    }

    /// <summary>
    /// Describes each body row of one of the page's tables as its cell texts joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="table">The index of the table</param>
    /// <returns>The rows</returns>
    private static List<string> DescribeRows(IRenderedComponent<RegionEfficiency> page, int table)
    {
        return [.. GridRows(page, table).Select(cells => string.Join('|', cells))];
    }

    /// <summary>
    /// Describes the body rows of the table of islands and then of the table of goods.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The rows</returns>
    private static List<string> Describe(IRenderedComponent<RegionEfficiency> page)
    {
        return [.. DescribeRows(page, IslandTable), .. DescribeRows(page, GoodsTable)];
    }

    /// <summary>
    /// Describes every table of the page: its header cells joined by <c>|</c>, then each body row's cells joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeTables(IRenderedComponent<RegionEfficiency> page)
    {
        return [.. page.FindAll("table").SelectMany(table => DescribeTable(table))];
    }

    /// <summary>
    /// Describes a table: its header cells joined by <c>|</c>, then each body row's cells joined by <c>|</c>.
    /// </summary>
    /// <param name="table">The table</param>
    /// <returns>The lines</returns>
    private static IEnumerable<string> DescribeTable(IElement table)
    {
        return [string.Join('|', table.QuerySelectorAll("thead th").Select(cell => Normalize(cell.TextContent))), .. table.QuerySelectorAll("tbody tr").Select(row => string.Join('|', row.QuerySelectorAll("td").Select(cell => Normalize(cell.TextContent))))];
    }

    /// <summary>
    /// Gives the addresses of the links in one cell of each body row of one of the page's tables.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="table">The index of the table</param>
    /// <param name="cell">The index of the cell</param>
    /// <returns>The addresses in row order, an empty text for a cell without a link</returns>
    private static List<string> CellLinks(IRenderedComponent<RegionEfficiency> page, int table, int cell)
    {
        return [.. page.FindAll("table").Skip(table).Take(1).SelectMany(element => element.QuerySelectorAll("tbody tr")).Select(row => row.QuerySelectorAll("td")[cell].QuerySelector("a")?.GetAttribute("href") ?? string.Empty)];
    }

    /// <summary>
    /// Gives the good names of the table of goods in row order, joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The names</returns>
    private static string GoodNames(IRenderedComponent<RegionEfficiency> page)
    {
        return string.Join('|', GoodsRows(page).Select(cells => cells[GoodCell]));
    }

    /// <summary>
    /// Gives the texts of the page's paragraphs, each with its runs of white space made one space.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The texts</returns>
    private static List<string> Paragraphs(IRenderedComponent<RegionEfficiency> page)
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