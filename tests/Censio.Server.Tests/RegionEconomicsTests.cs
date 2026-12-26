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
/// Tests for the economics of a region, <see cref="RegionEconomics" />: the table of islands is the page's first table, the
/// table of goods its second.
/// </summary>
[TestClass]
public sealed class RegionEconomicsTests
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
    /// An island name in lower case, so that the order shows whether letter case is ignored.
    /// </summary>
    private const string LowerAlpha = "alpha";

    /// <summary>
    /// The row of good 7 on island Alpha with maintenance 1, no income, profit 2 and one building.
    /// </summary>
    private const string AlphaRow = "|Good 7|Alpha|1|–|2|1";

    /// <summary>
    /// The start of the region total line in English.
    /// </summary>
    private const string RegionTotalEnglish = "Region total:";

    /// <summary>
    /// The start of the region total line in German.
    /// </summary>
    private const string RegionTotalGerman = "Summe der Region:";

    /// <summary>
    /// The index of the table of islands among the page's tables.
    /// </summary>
    private const int IslandTable = 0;

    /// <summary>
    /// The index of the table of goods among the page's tables.
    /// </summary>
    private const int GoodsTable = 1;

    /// <summary>
    /// The index of the maintenance's cell in a row of the table of islands.
    /// </summary>
    private const int IslandMaintenanceCell = 1;

    /// <summary>
    /// The index of the profit's cell in a row of the table of islands.
    /// </summary>
    private const int IslandProfitCell = 3;

    /// <summary>
    /// The index of the good's cell in a row of the table of goods.
    /// </summary>
    private const int GoodCell = 1;

    /// <summary>
    /// The index of the island's cell in a row of the table of goods.
    /// </summary>
    private const int IslandCell = 2;

    /// <summary>
    /// The index of the maintenance's cell in a row of the table of goods.
    /// </summary>
    private const int MaintenanceCell = 3;

    /// <summary>
    /// The index of the income's cell in a row of the table of goods.
    /// </summary>
    private const int IncomeCell = 4;

    /// <summary>
    /// The index of the profit's cell in a row of the table of goods.
    /// </summary>
    private const int ProfitCell = 5;

    /// <summary>
    /// How long the test waits to see that nothing changes, in milliseconds.
    /// </summary>
    private const int NegativeWaitMilliseconds = 400;

    /// <summary>
    /// The heading of the page in English.
    /// </summary>
    private const string EnglishHeading = "Economics";

    /// <summary>
    /// The colour of a value in the error colour, as <see cref="PageTestHost.Colour" /> names it.
    /// </summary>
    private const string ErrorColour = "error";

    /// <summary>
    /// The colour of a value in the text colour, as <see cref="PageTestHost.Colour" /> names it.
    /// </summary>
    private const string NoColour = "none";

    /// <summary>
    /// The not-found text in English.
    /// </summary>
    private const string NotFoundText = "Not found.";

    /// <summary>
    /// The state of a page waiting for its read, in <see cref="RegionEconomicsStatusTextShowsRegionsHeading" />.
    /// </summary>
    private const string LoadingState = "Loading";

    /// <summary>
    /// The state of a page after a failed read, in <see cref="RegionEconomicsStatusTextShowsRegionsHeading" />.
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
    /// Initializes a new instance of the <see cref="RegionEconomicsTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public RegionEconomicsTests(TestContext testContext)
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
    /// The page of a region shows the heading and tab title <c>Economics</c>, the line <c>&lt;region&gt; · &lt;profile&gt;</c>
    /// with the region linking to its island list, the banner, the as-of time of the latest tick, the region total line before
    /// the tables, the table of islands and the table of goods with the columns of the spec, from the latest tick only: island
    /// Alpha (maintenance <c>20</c>, income <c>30.4</c>, profit <c>10</c>, 3 buildings) and Beta (<c>5</c>, <c>2.5</c>,
    /// <c>-3</c>, 1 building) give the region <c>25</c>, <c>32.90</c> and <c>7</c>; each name links to its page.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The heading of the spec</param>
    /// <param name="regionLine">The line under the heading</param>
    /// <param name="totalLine">The region total line</param>
    /// <param name="tables">The header line and the rows of each table, cells joined by <c>|</c></param>
    /// <param name="banner">The Companion banner in the language shown</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English,
             EnglishHeading,
             "Latium · Rome",
             "Region total: maintenance 25 · income 32.90 · profit 7",
             new[] { "Island|Maintenance|Income|Profit", "Beta|5|2.50|-3", "Alpha|20|30.40|10", "|Good|Island|Maintenance|Income|Profit|Buildings", "|Good 7|Beta|5|2.50|-3|1", "|Good 7|Alpha|20|30.40|10|3" },
             "The Companion is not connected.")]
    [DataRow(UiLanguage.German,
             "Wirtschaft",
             "Latium DE · Rome",
             "Summe der Region: Unterhalt 25 · Einkommen 32,90 · Gewinn 7",
             new[] { "Insel|Unterhalt|Einkommen|Gewinn", "Beta|5|2,50|-3", "Alpha|20|30,40|10", "|Ware|Insel|Unterhalt|Einkommen|Gewinn|Gebäude", "|Ware 7|Beta|5|2,50|-3|1", "|Ware 7|Alpha|20|30,40|10|3" },
             "Der Companion ist nicht verbunden.")]
    public async Task RegionEconomicsRenderShowsHeadingRegionLineTotalTablesAndAsOf(UiLanguage language, string heading, string regionLine, string totalLine, string[] tables, string banner)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreProfileAsync(_profile, ProfileName);
        await StoreLatiumCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, -10, PageTestHost.Island(Session, 1, Alpha, Entry(7, 999, 999f, 999, 9))),
                                   PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 20, 30.4f, 10, 3)), PageTestHost.Island(SecondSession, 1, Beta, Entry(7, 5, 2.5f, -3, 1))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 2, PageTestHost.WaitBound);

        var line = page.FindAll("p").First(paragraph => paragraph.QuerySelector("a") is not null);
        var beta = new IslandKey(SecondSession, 1, 0);
        var order = page.FindAll("p, table").Select(element => element.TagName == "TABLE" ? "<table>" : Normalize(element.TextContent)).ToList();

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should be the economics'");
        Assert.AreEqual($"Censio – {heading}", TabTitle(host, page), "The tab title should name the economics");
        Assert.AreEqual(regionLine, Normalize(line.TextContent), "The line under the heading should name the region and the profile");
        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{Session}", line.QuerySelector("a")?.GetAttribute("href"), "The region should link to its island list");
        Assert.AreEqual(banner, page.Find(".mud-alert").TextContent.Trim(), "The page should show the Companion banner in the language shown");
        Assert.AreEqual(_baseReceiveTime, page.FindComponent<DataStatus>().Instance.AsOf, "The as-of time should be the latest tick's");
        Assert.AreEqual(totalLine, TotalLine(page), "The page should show the region total line with the sums of the latest tick");
        Assert.IsLessThan(order.IndexOf("<table>"), order.IndexOf(totalLine), "The region total line should come before the tables");
        Assert.AreSequenceEqual(tables, DescribeTables(page), "The tables should have the spec's columns in order and the latest tick's figures");
        Assert.AreSequenceEqual(PageTestHost.Expect(PageAddress.IslandLink(_profile, beta), PageAddress.IslandLink(_profile, new IslandKey(Session, 1, 0))), CellLinks(page, IslandTable, 0), "Each island of the table of islands should link to its island detail");
        Assert.AreEqual(PageAddress.GoodLink(_profile, beta, 7), CellLinks(page, GoodsTable, GoodCell)[0], "The good should link to its page on the island");
        Assert.AreEqual(PageAddress.IslandLink(_profile, beta), CellLinks(page, GoodsTable, IslandCell)[0], "The island of a row should link to its island detail");
        Assert.IsTrue(page.FindAll(".mud-simple-table")[GoodsTable].ClassList.Contains("mt-4"), "The table of goods should stand 16 pixels below the table of islands");
    }

    /// <summary>
    /// A row shows the entry's maintenance and profit as whole numbers with grouped thousands, its income with two decimals and
    /// grouped thousands and its building count without grouping, in the language shown; the island's sums show the same way.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expectedRow">The row of the table of goods, cells joined by <c>|</c></param>
    /// <param name="expectedIsland">The row of the table of islands, cells joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, "|Good 7|Alpha|1,234|1,234.50|-30|1234", "Alpha|1,234|1,234.50|-30")]
    [DataRow(UiLanguage.German, "|Ware 7|Alpha|1.234|1.234,50|-30|1234", "Alpha|1.234|1.234,50|-30")]
    public async Task RegionEconomicsRenderFormatsRowFigures(UiLanguage language, string expectedRow, string expectedIsland)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1234, 1234.5f, -30, 1234))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 1, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect(expectedRow), DescribeRows(page, GoodsTable), "The row should show the entry's figures formatted as the spec says");
        Assert.AreSequenceEqual(PageTestHost.Expect(expectedIsland), DescribeRows(page, IslandTable), "The island's sums should show formatted as the row's figures");
    }

    /// <summary>
    /// The income sums are rounded once, after summing: three incomes of <c>0.004</c> each show <c>0.00</c>, their island sum
    /// and the region total <c>0.01</c>.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task RegionEconomicsRenderIncomeSumRoundedOnce()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(1, 0, 0.004f, 0, 1), Entry(2, 0, 0.004f, 0, 1), Entry(3, 0, 0.004f, 0, 1))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 3, PageTestHost.WaitBound);

        Assert.AreEqual("0.00|0.00|0.00", string.Join('|', GoodsRows(page).Select(cells => cells[IncomeCell])), "Each income should show rounded on its own");
        Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|0|0.01|0"), DescribeRows(page, IslandTable), "The island's income should be rounded once after summing");
        Assert.AreEqual("Region total: maintenance 0 · income 0.01 · profit 0", TotalLine(page), "The region's income should be rounded once after summing");
    }

    /// <summary>
    /// A row with 0 buildings shows <c>0</c> and its reported values; an income that is no value shows a dash and adds nothing
    /// to the sums, an island without any income shows a dash as its income, and a region without any income shows
    /// <c>income –</c> in its total line.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task RegionEconomicsRenderZeroBuildingsAndMissingIncome()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Alpha, Entry(1, 3, 1.5f, -2, 0), Entry(2, 4, null, 6, 2)),
                                                     PageTestHost.Island(Session, 2, Beta, Entry(3, 1, null, 1, 1)),
                                                     PageTestHost.Island(OtherSession, 1, "Gamma", Entry(4, 2, null, -1, 1))));

        // Act
        var page = Render(host, UiLanguage.English, Session);
        var other = Render(host, UiLanguage.English, OtherSession);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 3, PageTestHost.WaitBound);
        await other.WaitForStateAsync(() => GoodsRowCount(other) == 1, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect("|Good 1|Alpha|3|1.50|-2|0", $"|Good 3|Beta|1|{Dash}|1|1", $"|Good 2|Alpha|4|{Dash}|6|2"), DescribeRows(page, GoodsTable), "A row with 0 buildings should show 0 and its values, an income without value a dash");
        Assert.AreSequenceEqual(PageTestHost.Expect($"Beta|1|{Dash}|1", "Alpha|7|1.50|4"), DescribeRows(page, IslandTable), "An island without income should show a dash, an income without value should add nothing");
        Assert.AreEqual("Region total: maintenance 8 · income 1.50 · profit 5", TotalLine(page), "The region total should sum the incomes that have a value");
        Assert.AreSequenceEqual(PageTestHost.Expect($"Gamma|2|{Dash}|-1"), DescribeRows(other, IslandTable), "An island without income should show a dash as its income");
        Assert.AreEqual($"Region total: maintenance 2 · income {Dash} · profit -1", TotalLine(other), "A region without income should show a dash in its total line");
    }

    /// <summary>
    /// A profit below 0 gets the error colour, one of 0 or above none: the rows of profit <c>-1</c>, <c>0</c> and <c>1</c>
    /// show <c>error</c>, <c>none</c> and <c>none</c>, and their island sum of <c>0</c> none.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task RegionEconomicsProfitClassMarksOnlyNegative()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(1, 1, null, -1, 1), Entry(2, 1, null, 0, 1), Entry(3, 1, null, 1, 1))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 3, PageTestHost.WaitBound);

        Assert.AreEqual($"-1|0|1 {ErrorColour}|{NoColour}|{NoColour}", $"{string.Join('|', GoodsRows(page).Select(cells => cells[ProfitCell]))} {string.Join('|', CellColours(page, GoodsTable, ProfitCell))}", "Only the profit below 0 should show in the error colour");
        Assert.AreEqual(NoColour, CellColours(page, IslandTable, IslandProfitCell).Single(), "A profit sum of 0 should show in the text colour");
    }

    /// <summary>
    /// The class of a profit is the error text class below 0, down to the smallest sum, and none from 0 up.
    /// </summary>
    /// <param name="profit">The profit</param>
    /// <param name="expected">The expected class, or <see langword="null" /></param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(-1L, "mud-error-text")]
    [DataRow(long.MinValue, "mud-error-text")]
    [DataRow(0L, null)]
    [DataRow(1L, null)]
    public void RegionEconomicsProfitClassGivesErrorClassOnlyBelowZero(long profit, string? expected)
    {
        // Act
        var shown = RegionEconomics.ProfitClass(profit);

        // Assert
        Assert.AreEqual(expected, shown, $"The profit {profit.ToString(CultureInfo.InvariantCulture)} should give the class {expected ?? "<none>"}");
    }

    /// <summary>
    /// A negative profit shows its minus sign in the error colour in a row, an island sum and the region total; a profit of 0
    /// or above and every maintenance, a negative one included, show in the text colour.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task RegionEconomicsRenderNegativeProfitShowsSignAndErrorColour()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Alpha, Entry(1, -5, null, -50, 1), Entry(3, 10, 1f, 20, 1)),
                                                     PageTestHost.Island(Session, 2, Beta, Entry(2, 10, 1f, 0, 1))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 3, PageTestHost.WaitBound);

        var total = page.FindAll("p").Single(paragraph => Normalize(paragraph.TextContent).StartsWith(RegionTotalEnglish, StringComparison.Ordinal));

        Assert.AreEqual("-50|0|20", string.Join('|', GoodsRows(page).Select(cells => cells[ProfitCell])), "The rows' profits should show with their sign");
        Assert.AreEqual($"{ErrorColour}|{NoColour}|{NoColour}", string.Join('|', CellColours(page, GoodsTable, ProfitCell)), "Only the negative profit of a row should show in the error colour");
        Assert.AreEqual($"-5|10|10 {NoColour}|{NoColour}|{NoColour}", $"{string.Join('|', GoodsRows(page).Select(cells => cells[MaintenanceCell]))} {string.Join('|', CellColours(page, GoodsTable, MaintenanceCell))}", "Every maintenance of a row, a negative one included, should show in the text colour");
        Assert.AreEqual($"-30|0 {ErrorColour}|{NoColour}", $"{string.Join('|', GridRows(page, IslandTable).Select(cells => cells[IslandProfitCell]))} {string.Join('|', CellColours(page, IslandTable, IslandProfitCell))}", "Only the negative profit sum of an island should show in the error colour");
        Assert.AreEqual($"{NoColour}|{NoColour}", string.Join('|', CellColours(page, IslandTable, IslandMaintenanceCell)), "Every maintenance sum of an island should show in the text colour");
        Assert.AreEqual("Region total: maintenance 15 · income 2.00 · profit -30", Normalize(total.TextContent), "The region total should show its negative profit with its sign");
        Assert.AreSequenceEqual(PageTestHost.Expect("-30"), [.. total.QuerySelectorAll(".mud-error-text").Select(element => Normalize(element.TextContent))], "Only the region's negative profit should show in the error colour in the total line");
    }

    /// <summary>
    /// The rows are ordered by profit, the lowest first and compared as numbers, then by island name and good name as shown,
    /// letter case ignored, then island key, then product GUID.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionEconomicsRenderOrdersRowsByProfitIslandAndGood()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Zeta", "Zeta", null),
                                     PageTestHost.GoodEntry(2, "apple", "apple", null),
                                     PageTestHost.GoodEntry(3, "Mango", "Mango", null),
                                     PageTestHost.GoodEntry(4, "Aardvark", "Aardvark", null),
                                     PageTestHost.GoodEntry(20, "Same", "Same", null),
                                     PageTestHost.GoodEntry(21, "Same", "Same", null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Beta, Entry(1, 125, null, 0, 1), Entry(3, 10, null, -5, 1), Entry(5, 9, null, -100, 1), Entry(6, 8, null, 3, 1)),
                                                     PageTestHost.Island(Session, 2, LowerAlpha, Entry(21, 6, null, 0, 1), Entry(1, 2, null, 0, 1), Entry(2, 125, null, 0, 1), Entry(20, 4, null, 0, 1), Entry(4, 7, null, 10, 1)),
                                                     PageTestHost.Island(Session, 3, LowerAlpha, Entry(2, 2, null, 0, 1))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 10, PageTestHost.WaitBound);

        string[] expected = ["Good 5 Beta 9", "Mango Beta 10", "apple alpha 125", "apple alpha 2", "Same alpha 4", "Same alpha 6", "Zeta alpha 2", "Zeta Beta 125", "Good 6 Beta 8", "Aardvark alpha 7"];

        Assert.AreSequenceEqual(expected, [.. GoodsRows(page).Select(cells => $"{cells[GoodCell]} {cells[IslandCell]} {cells[MaintenanceCell]}")], "The rows should be ordered by profit, island name and good name ignoring case, island key and GUID");
    }

    /// <summary>
    /// The islands are ordered by their profit sum, the lowest first, then by name as shown, letter case ignored, then by key:
    /// island Delta, whose rows of <c>-20</c> and <c>25</c> sum to <c>5</c>, comes last.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task RegionEconomicsRenderOrdersIslandsByProfitAndName()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Beta, Entry(1, 1, null, 0, 1)),
                                                     PageTestHost.Island(Session, 2, LowerAlpha, Entry(1, 1, null, 0, 1)),
                                                     PageTestHost.Island(Session, 3, LowerAlpha, Entry(1, 1, null, 0, 1)),
                                                     PageTestHost.Island(Session, 4, "Gamma", Entry(1, 1, null, -10, 1)),
                                                     PageTestHost.Island(Session, 5, "Delta", Entry(1, 1, null, -20, 1), Entry(2, 1, null, 25, 1)),
                                                     PageTestHost.Island(Session, 6, "Epsilon", Entry(1, 1, null, 0, 1))));

        // Act
        var page = Render(host, UiLanguage.English, Session);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 7, PageTestHost.WaitBound);

        string[] expected = [$"Gamma|1|{Dash}|-10", $"alpha|1|{Dash}|0", $"alpha|1|{Dash}|0", $"Beta|1|{Dash}|0", $"Epsilon|1|{Dash}|0", $"Delta|2|{Dash}|5"];

        Assert.AreSequenceEqual(expected, DescribeRows(page, IslandTable), "The islands should be ordered by profit sum, then by name ignoring case");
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
    public async Task RegionEconomicsRenderShowsCapLine(UiLanguage language, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, [.. Enumerable.Range(1, 501).Select(guid => Entry(guid, 1, null, 0, 1))])));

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
    public async Task RegionEconomicsRenderShowsFallbackNamesWithoutIcon(UiLanguage language, string names, string icons, string unnamed)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(7, "Wood", "Holz", IconReference(7)), PageTestHost.GoodEntry(9, "Clay", "Lehm", IconReference(9)));
        await host.StoreIconAsync(IconReference(7));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, string.Empty, Entry(7, 1, null, 0, 1), Entry(8, 1, null, 0, 1), Entry(9, 1, null, 0, 1))));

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
    public async Task RegionEconomicsRenderShowsMarkupNamesAsText()
    {
        // Arrange
        const string regionName = "<b>Latium</b> & <i>co</i>";
        const string islandName = "<b>Isle</b><script>alert(1)</script>";
        const string goodName = "<i>Wood</i>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.RegionEntry(Session, LatiumGuid, regionName, regionName), PageTestHost.GoodEntry(7, goodName, goodName, null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, islandName, Entry(7, 1, null, 0, 1))));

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
    public async Task RegionEconomicsOtherSessionOfRegionShowsSameRegion()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreLatiumCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, null, 2, 1)), PageTestHost.Island(SecondSession, 1, Beta, Entry(7, 3, null, 4, 1)), PageTestHost.Island(OtherSession, 1, "Other", Entry(8, 1, null, 1, 1))));

        // Act
        var page = Render(host, UiLanguage.English, SecondSession);

        // Assert
        await page.WaitForStateAsync(() => GoodsRowCount(page) == 2, PageTestHost.WaitBound);

        Assert.AreEqual(EnglishHeading, page.Find("h1").TextContent.Trim(), "Any session of the region should show the region's page");
        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{Session}", RegionLink(page), "The region should link to the island list of its smallest session");
        Assert.AreSequenceEqual(PageTestHost.Expect(AlphaRow, $"|Good 7|Beta|3|{Dash}|4|1"), DescribeRows(page, GoodsTable), "The page should show the rows of the region, not of another");
    }

    /// <summary>
    /// A change of the address from region A's page to region B's never shows A's tables under B's address: while B's read is
    /// in flight the page shows the loading text without a table, and afterwards B's rows and B's region link.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionEconomicsAddressChangeToOtherRegionShowsOtherRegion()
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        var state = CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, null, 2, 1)), PageTestHost.Island(OtherSession, 1, Beta, Entry(8, 3, null, 4, 1)));

        source.Hold(state);
        source.Store(_profile, StoredRead(state));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(AlphaRow), DescribeRows(page, GoodsTable), "Region A's page should show its row first"), PageTestHost.WaitBound);

        source.EvictOnCheck(_profile);

        // Act
        page.Render(parameters => parameters.Add(economics => economics.Session, OtherSession.ToString(CultureInfo.InvariantCulture)));

        // Assert
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.Contains("Loading…", PageTestHost.Text(page), "While region B's read is in flight the page should show the loading text"), PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("table"), "While region B's read is in flight the page should show no table of region A");

        source.ReleaseReads();

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect($"|Good 8|Beta|3|{Dash}|4|1"), DescribeRows(page, GoodsTable), "After the read the page should show region B's row"), PageTestHost.WaitBound);

        Assert.AreEqual($"/profiles/{ProfileText}/sessions/{OtherSession}", RegionLink(page), "The region line should link to region B");
    }

    /// <summary>
    /// A region none of whose islands has entries in the latest tick shows the text of E7 instead of the total line and the
    /// tables, under the economics' heading, even while another region has values.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The heading of the page</param>
    /// <param name="expected">The text of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, EnglishHeading, "No values for this region in the latest tick.")]
    [DataRow(UiLanguage.German, "Wirtschaft", "Keine Werte für diese Region im letzten Tick.")]
    public async Task RegionEconomicsRegionWithoutValuesShowsNoValuesText(UiLanguage language, string heading, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, -10, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, null, 2, 1))),
                                   PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha), PageTestHost.Island(OtherSession, 1, Beta, Entry(7, 1, null, 2, 1))));

        // Act
        var page = Render(host, language, Session);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "A region without values in the latest tick should show the text of E7"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should stay the economics'");
        Assert.IsEmpty(page.FindAll("table"), "A region without values should show no table, nor older values");
        Assert.AreEqual(string.Empty, TotalLine(page), "A region without values should show no total line");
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
    public async Task RegionEconomicsStatusTextShowsRegionsHeading(UiLanguage language, string state, string heading, string expected)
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
        Assert.AreEqual(string.Empty, TotalLine(page), "The page should show no total line");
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
    public async Task RegionEconomicsAddressNamingNothingShowsNotFound(string profile, string session)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, null, 2, 1))));

        // Act
        var page = host.Render<RegionEconomics>(UiLanguage.English,
                                                parameters => parameters.Add(economics => economics.Profile, profile)
                                                                        .Add(economics => economics.Session, session));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(NotFoundText, PageTestHost.Text(page), "An address naming nothing should show the not-found text"), PageTestHost.WaitBound);

        Assert.AreEqual("Regions", page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.AreEqual("Censio – Regions", TabTitle(host, page), "The tab title should be the regions title");
        Assert.IsEmpty(page.FindAll("table"), "An address naming nothing should show no table");
        Assert.DoesNotContain("As of", PageTestHost.Text(page), "A page that is not found should show no as-of line");
        Assert.DoesNotContain(session, PageTestHost.Text(page), "The page should not echo the session of the address");
    }

    /// <summary>
    /// A stored tick of the profile updates the rows, islands and region total of the open page without a navigation, and the
    /// page reads no trend.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionEconomicsTickOfProfileUpdatesRows()
    {
        // Arrange
        var trends = new FakeHistoryTrends();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, trends: trends);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, 2f, 3, 1))));

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|1|2.00|3", "|Good 7|Alpha|1|2.00|3|1"), Describe(page), "The page should show the first tick's figures"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 10, PageTestHost.Island(Session, 1, Alpha, Entry(7, 5, 4.5f, -1, 2))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|5|4.50|-1", "|Good 7|Alpha|5|4.50|-1|2"), Describe(page), "The page should follow the new tick"), PageTestHost.WaitBound);

        Assert.AreEqual("Region total: maintenance 5 · income 4.50 · profit -1", TotalLine(page), "The region total should follow the new tick");
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
        Assert.AreEqual(0, trends.CallCount, "The page should read no trend");
    }

    /// <summary>
    /// A stored catalog re-renders the open page with the new names and their order.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionEconomicsCatalogNoticeShowsNewNamesAndOrder()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Apple", "Apfel", null), PageTestHost.GoodEntry(2, "Berry", "Beere", null));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(1, 1, null, 0, 1), Entry(2, 1, null, 0, 1))));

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
    public async Task RegionEconomicsStoredIconAppearsLive()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1, "Wood", "Holz", IconReference(1)));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, Entry(1, 1, null, 0, 1))));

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
    public async Task RegionEconomicsTradeRoutesNoticeOrOtherProfileLeavesPage()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, null, 2, 1)))));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreProfileAsync(_profile, ProfileName);

        var page = Render(host, UiLanguage.English, Session);

        await page.WaitForStateAsync(() => GoodsRowCount(page) == 1, PageTestHost.WaitBound);

        // Act
        await StoreTradeRoutesAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_otherProfile, 10, PageTestHost.Island(Session, 1, Beta, Entry(8, 9, null, 9, 1))));
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(9, "Clay", "Lehm", null));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, source.Reads, "The catalog notice should cause one more read"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual([_profile, _profile], source.Reads.ToList(), "Only the first read and the catalog's should read, never for the trade routes or the other profile's tick");
        Assert.AreSequenceEqual(PageTestHost.Expect(AlphaRow), DescribeRows(page, GoodsTable), "The shown rows should stay unchanged");
    }

    /// <summary>
    /// Creates an entry with the figures the economics reads; generation, consumption and perfect values 1, delta 0.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="maintenance">The maintenance</param>
    /// <param name="income">The income, or <see langword="null" /></param>
    /// <param name="profit">The profit</param>
    /// <param name="buildings">The building count</param>
    /// <returns>The entry</returns>
    private static ContractTickEntry Entry(int productGuid, int maintenance, float? income, int profit, int buildings)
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
                   Maintenance = maintenance,
                   Income = income,
                   Profit = profit,
                   SummedProductivity = 1f,
                   AverageProductivity = 100f,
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
    /// Creates the fake source of a state of <see cref="RegionEconomicsStatusTextShowsRegionsHeading" />: a read held until
    /// released, a failed read, or a profile without a tick.
    /// </summary>
    /// <param name="state">The state</param>
    /// <returns>The source</returns>
    private static FakeProfileStateSource CreateStatusSource(string state)
    {
        var source = new FakeProfileStateSource(state == LoadingState);
        var read = state switch
                   {
                       LoadingState => StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, Entry(7, 1, null, 2, 1)))),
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
    /// Renders the economics of a session of the test profile.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <param name="session">The session GUID of the address</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<RegionEconomics> Render(PageTestHost host, UiLanguage language, int session)
    {
        return host.Render<RegionEconomics>(language,
                                            parameters => parameters.Add(page => page.Profile, ProfileText)
                                                                    .Add(page => page.Session, session.ToString(CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Gives the text of the page's tab title.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="page">The rendered page</param>
    /// <returns>The title</returns>
    private static string TabTitle(PageTestHost host, IRenderedComponent<RegionEconomics> page)
    {
        var content = page.FindComponent<PageTitle>().Instance.ChildContent ?? throw new AssertFailedException("The page title should have content");

        return PageTestHost.Text(host.Context.Render(content)).Trim();
    }

    /// <summary>
    /// Gives the address of the region link in the line under the heading.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The address, or an empty text without a link</returns>
    private static string RegionLink(IRenderedComponent<RegionEconomics> page)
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
    private static int GoodsRowCount(IRenderedComponent<RegionEconomics> page)
    {
        return page.FindAll("table") is [_, var goods]
                   ? goods.QuerySelectorAll("tbody tr").Length
                   : -1;
    }

    /// <summary>
    /// Gives the cells of each body row of one of the page's tables; no rows when the page does not show the table.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="table">The index of the table</param>
    /// <returns>The rows</returns>
    private static List<List<IElement>> GridCells(IRenderedComponent<RegionEconomics> page, int table)
    {
        return [.. page.FindAll("table").Skip(table).Take(1).SelectMany(element => element.QuerySelectorAll("tbody tr")).Select(row => row.QuerySelectorAll("td").ToList())];
    }

    /// <summary>
    /// Gives the cell texts of each body row of one of the page's tables, each with its runs of white space made one space;
    /// no rows when the page does not show the table.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="table">The index of the table</param>
    /// <returns>The rows</returns>
    private static List<List<string>> GridRows(IRenderedComponent<RegionEconomics> page, int table)
    {
        return [.. GridCells(page, table).Select(cells => cells.Select(cell => Normalize(cell.TextContent)).ToList())];
    }

    /// <summary>
    /// Gives the colour of one cell of each body row of one of the page's tables, as <see cref="PageTestHost.Colour" /> names
    /// it.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="table">The index of the table</param>
    /// <param name="cell">The index of the cell</param>
    /// <returns>The colours in row order</returns>
    private static List<string> CellColours(IRenderedComponent<RegionEconomics> page, int table, int cell)
    {
        return [.. GridCells(page, table).Select(cells => PageTestHost.Colour(cells[cell]))];
    }

    /// <summary>
    /// Gives the cell texts of each body row of the table of goods.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The rows</returns>
    private static List<List<string>> GoodsRows(IRenderedComponent<RegionEconomics> page)
    {
        return GridRows(page, GoodsTable);
    }

    /// <summary>
    /// Describes each body row of one of the page's tables as its cell texts joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="table">The index of the table</param>
    /// <returns>The rows</returns>
    private static List<string> DescribeRows(IRenderedComponent<RegionEconomics> page, int table)
    {
        return [.. GridRows(page, table).Select(cells => string.Join('|', cells))];
    }

    /// <summary>
    /// Describes the body rows of the table of islands and then of the table of goods.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The rows</returns>
    private static List<string> Describe(IRenderedComponent<RegionEconomics> page)
    {
        return [.. DescribeRows(page, IslandTable), .. DescribeRows(page, GoodsTable)];
    }

    /// <summary>
    /// Describes every table of the page: its header cells joined by <c>|</c>, then each body row's cells joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeTables(IRenderedComponent<RegionEconomics> page)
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
    private static List<string> CellLinks(IRenderedComponent<RegionEconomics> page, int table, int cell)
    {
        return [.. GridCells(page, table).Select(cells => cells[cell].QuerySelector("a")?.GetAttribute("href") ?? string.Empty)];
    }

    /// <summary>
    /// Gives the good names of the table of goods in row order, joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The names</returns>
    private static string GoodNames(IRenderedComponent<RegionEconomics> page)
    {
        return string.Join('|', GoodsRows(page).Select(cells => cells[GoodCell]));
    }

    /// <summary>
    /// Gives the texts of the page's paragraphs, each with its runs of white space made one space.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The texts</returns>
    private static List<string> Paragraphs(IRenderedComponent<RegionEconomics> page)
    {
        return [.. page.FindAll("p").Select(paragraph => Normalize(paragraph.TextContent))];
    }

    /// <summary>
    /// Gives the text of the region total line in either language, or an empty text when the page shows none.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The text</returns>
    private static string TotalLine(IRenderedComponent<RegionEconomics> page)
    {
        return Paragraphs(page).FirstOrDefault(paragraph => paragraph.StartsWith(RegionTotalEnglish, StringComparison.Ordinal) || paragraph.StartsWith(RegionTotalGerman, StringComparison.Ordinal)) ?? string.Empty;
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