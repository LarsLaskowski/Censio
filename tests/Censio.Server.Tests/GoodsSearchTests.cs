using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

using AngleSharp.Dom;

using Bunit;
using Bunit.TestDoubles;

using Censio.Contracts;
using Censio.Pipe.Tests;
using Censio.Server.Components;
using Censio.Server.Components.Pages;
using Censio.Server.Data;
using Censio.Server.Data.Tests;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the goods search page <see cref="GoodsSearch" />.
/// </summary>
[TestClass]
public sealed class GoodsSearchTests
{
    #region Constants

    /// <summary>
    /// The profile of the tests in the form the addresses carry.
    /// </summary>
    private const string ProfileText = "11111111-1111-4111-8111-111111111111";

    /// <summary>
    /// The name of the profile of the tests.
    /// </summary>
    private const string ProfileName = "Rome";

    /// <summary>
    /// The session GUID of the region <c>Latium</c>.
    /// </summary>
    private const int Session = 3245;

    /// <summary>
    /// The session GUID of the region <c>Albion</c>.
    /// </summary>
    private const int OtherSession = 6627;

    /// <summary>
    /// The session GUID of a third region.
    /// </summary>
    private const int ThirdSession = 149679;

    /// <summary>
    /// The product GUID of the good <c>Wood</c> / <c>Holz</c>.
    /// </summary>
    private const int Wood = 7;

    /// <summary>
    /// The product GUID of a good the catalog does not name.
    /// </summary>
    private const int Unnamed = 8;

    /// <summary>
    /// The product GUID of the good <c>Clay</c> / <c>Lehm</c>.
    /// </summary>
    private const int Clay = 9;

    /// <summary>
    /// The product GUID of the good <c>Stone</c> / <c>Stein</c>.
    /// </summary>
    private const int Stone = 10;

    /// <summary>
    /// The product GUID of the good <c>Salt</c> / <c>Salz</c>.
    /// </summary>
    private const int Salt = 11;

    /// <summary>
    /// The address segment of the good <c>Wood</c>.
    /// </summary>
    private const string WoodText = "7";

    /// <summary>
    /// The address segment of the good <c>Clay</c>.
    /// </summary>
    private const string ClayText = "9";

    /// <summary>
    /// The name of the first island of most tests.
    /// </summary>
    private const string Alpha = "Alpha";

    /// <summary>
    /// The name of the second island of most tests.
    /// </summary>
    private const string Beta = "Beta";

    /// <summary>
    /// The selector of the goods of the list.
    /// </summary>
    private const string ListSelector = "ul li";

    /// <summary>
    /// The selector of the body rows of the result's tables.
    /// </summary>
    private const string RowSelector = "tbody tr";

    /// <summary>
    /// MudBlazor's spacing class that puts 16 px above an element.
    /// </summary>
    private const string SpacingClass = "mt-4";

    /// <summary>
    /// The selector of the result's tables.
    /// </summary>
    private const string TableSelector = ".censio-result-table";

    /// <summary>
    /// The classes of the columns of every result table, in order.
    /// </summary>
    private const string ColumnClasses = "censio-col-island|censio-col-number|censio-col-number|censio-col-number|censio-col-number|censio-col-link";

    /// <summary>
    /// The selector of the search field.
    /// </summary>
    private const string FieldSelector = "input";

    /// <summary>
    /// The number of figure cells a result row describes: island, production, consumption, delta and buildings.
    /// </summary>
    private const int FigureCells = 5;

    /// <summary>
    /// The index of the delta's cell in a result row.
    /// </summary>
    private const int DeltaCell = 3;

    /// <summary>
    /// How long the test waits to see that nothing changes, in milliseconds.
    /// </summary>
    private const int NegativeWaitMilliseconds = 400;

    /// <summary>
    /// The not-found text in English.
    /// </summary>
    private const string NotFoundText = "Not found.";

    /// <summary>
    /// The state of a page waiting for its read, in <see cref="GoodsSearchStatusTextShowsRegionsHeading" />.
    /// </summary>
    private const string LoadingState = "Loading";

    /// <summary>
    /// The state of a page after a failed read, in <see cref="GoodsSearchStatusTextShowsRegionsHeading" />.
    /// </summary>
    private const string FailedState = "Failed";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The debounce interval of the search field (plan, *Approach*).
    /// </summary>
    private static readonly TimeSpan _debounce = TimeSpan.FromMilliseconds(300);

    /// <summary>
    /// How far the clock is advanced after typing: just past the debounce interval.
    /// </summary>
    private static readonly TimeSpan _pastDebounce = TimeSpan.FromMilliseconds(301);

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
    /// Initializes a new instance of the <see cref="GoodsSearchTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public GoodsSearchTests(TestContext testContext)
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
    /// A good of the address that no island carries in the latest tick keeps the result heading with the good's name and
    /// shows the text of E2 instead of the tables, not the not-found text.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="name">The shown name of the good</param>
    /// <param name="expected">The text of E2</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, "Clay", "No island carries this good in the latest tick.")]
    [DataRow(UiLanguage.German, "Lehm", "Keine Insel führt diese Ware im letzten Tick.")]
    public async Task GoodsSearchUncarriedGoodShowsNoIslandText(UiLanguage language, string name, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f))));

        // Act
        var page = Render(host, language, ProfileText, ClayText);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "A good no island carries should show the text of E2"), PageTestHost.WaitBound);

        Assert.AreEqual(name, page.Find("h2").TextContent.Trim(), "The result heading should stay with the good's shown name");
        Assert.IsEmpty(page.FindAll("table"), "A good no island carries should show no table");
        Assert.IsTrue(page.FindAll("p").Single(paragraph => paragraph.TextContent.Trim() == expected).ClassList.Contains(SpacingClass), "The text of E2 should carry the spacing class");
        Assert.DoesNotContain(NotFoundText, PageTestHost.Text(page), "A well-formed good no island carries should not show the not-found text");
    }

    /// <summary>
    /// A result of two regions carries MudBlazor's spacing class on the search field, the good's heading, each region heading
    /// and each result table, and none of the headings and tables carries an inline style.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task GoodsSearchResultElementsCarrySpacingClass()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreTwoRegionResultAsync(host);

        // Act
        var page = Render(host, UiLanguage.English, ProfileText, WoodText);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(TableSelector).Count == 3, PageTestHost.WaitBound);

        var spaced = page.FindAll("h2").Concat(page.FindAll("h3")).Concat(page.FindAll(TableSelector)).ToList();

        Assert.HasCount(6, spaced, "The result should show one good heading, two region headings and three tables");
        Assert.IsTrue(spaced.All(element => element.ClassList.Contains(SpacingClass)), "The good's heading, each region heading and each table should carry the spacing class");
        Assert.IsEmpty(spaced.Where(element => element.HasAttribute("style")).ToList(), "No heading or table should carry an inline style");
        Assert.IsTrue(FieldCarriesSpacing(page), "The search field's root element should carry the spacing class");
    }

    /// <summary>
    /// With two regions the total table is a table of its own that carries the spacing class, so it stands 16 px below the
    /// last region's table, and it holds only the total row.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task GoodsSearchRenderSeparatesTotalTableBySpacing()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreTwoRegionResultAsync(host);

        // Act
        var page = Render(host, UiLanguage.English, ProfileText, WoodText);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(TableSelector).Count == 3, PageTestHost.WaitBound);

        var tables = page.FindAll(TableSelector);

        Assert.IsTrue(tables.All(table => table.ClassList.Contains(SpacingClass)), "Every table, the total table included, should carry the spacing class");
        Assert.AreEqual("Total|3.00|3.00|+3.00|2", string.Join(';', tables[2].QuerySelectorAll("tbody tr").Select(DescribeRow)), "The last table should hold only the total row");
    }

    /// <summary>
    /// A result of exactly one region renders one table with the region's island rows and its sum row and no total row.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The expected rows, joined by <c>;</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, "Alpha|1.00|1.00|+1.00|1;Sum|1.00|1.00|+1.00|1")]
    [DataRow(UiLanguage.German, "Alpha|1,00|1,00|+1,00|1;Summe|1,00|1,00|+1,00|1")]
    public async Task GoodsSearchSingleRegionShowsSumWithoutTotal(UiLanguage language, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        // Act
        var page = Render(host, language, ProfileText, WoodText);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 2, PageTestHost.WaitBound);

        Assert.AreEqual(expected, string.Join(';', Describe(page)), "The one region should show its island rows and its sum row only");
        Assert.HasCount(1, page.FindAll("table"), "A result of one region should render one table");
        Assert.DoesNotContain("Total", PageTestHost.Text(page), "A result of one region should show no total row in English");
        Assert.DoesNotContain("Gesamt", PageTestHost.Text(page), "A result of one region should show no total row in German");
    }

    /// <summary>
    /// Every result table of a result carries the same colgroup of six columns, so the columns stand at the same positions
    /// whatever the cells hold.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task GoodsSearchResultTablesShareColumnGroup()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreRegionCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, "A", PageTestHost.Entry(Wood, 0f, 0f, 0f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, "A very long island name that needs the whole width of its column and more", PageTestHost.Entry(Wood, 12345f, 12345f, 12345f, 12345, 100f)),
                                                     PageTestHost.Island(OtherSession, 1, "Delos", PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f))));

        // Act
        var page = Render(host, UiLanguage.English, ProfileText, WoodText);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(TableSelector).Count == 3, PageTestHost.WaitBound);

        var groups = page.FindAll($"{TableSelector} table").Select(table => string.Join('|', table.QuerySelectorAll("colgroup col").Select(column => column.ClassName))).ToList();

        Assert.HasCount(3, groups, "The result should show three tables");
        Assert.IsTrue(groups.All(group => group == ColumnClasses), "Every table should carry the same colgroup of the island, four number and the link column");
    }

    /// <summary>
    /// A search text no good matches shows the text of E1 instead of the list.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The text of E1</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(UiLanguage.English, "No good matches the search.")]
    [DataRow(UiLanguage.German, "Keine Ware passt zur Suche.")]
    public async Task GoodsSearchNoMatchShowsNoMatchText(UiLanguage language, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, language, ProfileText, null);

        await WaitForListAsync(page, 2);

        // Act
        await TypeAsync(page, clock, "zzz");

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "A search without a match should show the text of E1"), PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll(ListSelector), "A search without a match should show no list");
    }

    /// <summary>
    /// A latest tick whose islands carry no entries shows the text of E3 instead of the list.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The text of E3</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(UiLanguage.English, "No goods in the latest tick.")]
    [DataRow(UiLanguage.German, "Keine Waren im letzten Tick.")]
    public async Task GoodsSearchTickWithoutEntriesShowsNoGoodsText(UiLanguage language, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreTicksAsync(WoodAndClayTick(_profile, -10), PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha), PageTestHost.Island(OtherSession, 1, Beta)));

        // Act
        var page = Render(host, language, ProfileText, null);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "A tick without entries should show the text of E3"), PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll(ListSelector), "A tick without entries should show no list, nor an older tick's goods");
    }

    /// <summary>
    /// Each region's sum row sums the raw values of its islands' first entries and the total row the raw values of all listed
    /// islands, each rounded once after summing: three islands at <c>-0.004</c> show <c>0.00</c> each and sum to <c>-0.01</c> in
    /// the error colour, a value no island of a region carries sums to a dash, and the buildings are summed in 64 bits.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The expected rows, each its first five cells joined by <c>|</c>, the rows joined by <c>;</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, "Delos|2.00|–|–|1;Sum|2.00|–|–|1;Alpha|1.00|2.00|0.00|2;Beta|1.50|–|0.00|3;Gamma|–|0.25|0.00|2147483647;Sum|2.50|2.25|-0.01|2147483652;Total|4.50|2.25|-0.01|2147483653")]
    [DataRow(UiLanguage.German, "Delos|2,00|–|–|1;Summe|2,00|–|–|1;Alpha|1,00|2,00|0,00|2;Beta|1,50|–|0,00|3;Gamma|–|0,25|0,00|2147483647;Summe|2,50|2,25|-0,01|2147483652;Gesamt|4,50|2,25|-0,01|2147483653")]
    public async Task GoodsSearchRenderShowsSumAndTotalRows(UiLanguage language, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreRegionCatalogAsync(host);

        // Computed by hand from PageFormat: the float -0.004 widened is -0.004000000189989805, rounded 0 (shown 0.00, no
        // colour); three of them sum to -0.012000000569969416, rounded -0.01 (error colour). Production 1 + 1.5 = 2.5 in
        // Latium, 2.5 + 2 = 4.5 in total; consumption 2 + 0.25 = 2.25 (Albion carries none); buildings 2 + 3 + 2147483647 =
        // 2147483652, plus 1 = 2147483653, beyond an int.
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 2f, -0.004f, 2, 100f), PageTestHost.Entry(Wood, 50f, 50f, 50f, 50, 100f)),
                                                     PageTestHost.Island(Session, 2, Beta, PageTestHost.Entry(Wood, 1.5f, null, -0.004f, 3, 100f)),
                                                     PageTestHost.Island(Session, 3, "Gamma", PageTestHost.Entry(Wood, null, 0.25f, -0.004f, int.MaxValue, 100f)),
                                                     PageTestHost.Island(OtherSession, 1, "Delos", PageTestHost.Entry(Wood, 2f, null, null, 1, 100f))));

        // Act
        var page = Render(host, language, ProfileText, WoodText);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 7, PageTestHost.WaitBound);

        Assert.AreEqual(expected, string.Join(';', Describe(page)), "Each region should list its islands with their first entry, then its sum row, and the total row should follow the regions");
        Assert.AreEqual("none|none|none|none|none|error|error", string.Join('|', page.FindAll(RowSelector).Select(row => PageTestHost.Colour(row.QuerySelectorAll("td")[DeltaCell]))), "Only the sums rounding to a negative delta should show the error colour");
    }

    /// <summary>
    /// A stored tick of the page's profile updates an open list and an open result without a reload: the list shows the new
    /// tick's goods under the kept search text, the result the new tick's figures, and both the new tick's time.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task GoodsSearchTickOfProfileUpdatesListResultAndAsOf()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, -2f, 1, 100f), PageTestHost.Entry(Clay, 1f, 1f, 1f, 1, 100f))));

        var list = Render(host, UiLanguage.English, ProfileText, null);
        var result = Render(host, UiLanguage.English, ProfileText, WoodText);

        await WaitForListAsync(list, 2);
        await TypeAsync(list, clock, "o");
        await list.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Wood"), ListNames(list), "The typed text should narrow the list first"), PageTestHost.WaitBound);
        await result.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|1.00|1.00|-2.00|1", "Sum|1.00|1.00|-2.00|1"), Describe(result), "The result should show the first tick's figures"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 10, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 6f, -5f, 2, 100f), PageTestHost.Entry(Clay, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(Stone, 1f, 1f, 1f, 1, 100f))));

        // Assert
        await list.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Stone", "Wood"), ListNames(list), "The list should show the new tick's goods under the kept text"), PageTestHost.WaitBound);
        await result.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|1.00|6.00|-5.00|2", "Sum|1.00|6.00|-5.00|2"), Describe(result), "The result should show the new tick's figures"), PageTestHost.WaitBound);

        Assert.AreEqual("o", FieldText(list), "The field should keep its text");
        Assert.AreEqual(_baseReceiveTime.AddSeconds(10), list.FindComponent<DataStatus>().Instance.AsOf, "The list's as-of time should be the new tick's");
        Assert.AreEqual(_baseReceiveTime.AddSeconds(10), result.FindComponent<DataStatus>().Instance.AsOf, "The result's as-of time should be the new tick's");
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// A stored catalog re-renders the open list with the new names in their order, each good with its stored icon.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task GoodsSearchCatalogNoticeShowsNewNames()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Wood, "Apple", "Apfel", null), PageTestHost.GoodEntry(Clay, "Berry", "Beere", IconReference(Clay)));
        await host.StoreIconAsync(IconReference(Clay));
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Apple", "Berry"), ListNames(page), "The list should show the first catalog's names"), PageTestHost.WaitBound);

        // Act
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Wood, "Zucchini", "Zucchini", null), PageTestHost.GoodEntry(Clay, "Berry", "Beere", IconReference(Clay)));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Berry", "Zucchini"), ListNames(page), "The list should show the new names in their order"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect($"/icons/{IconReference(Clay)}", string.Empty), ListIcons(page), "Only the good whose icon is stored should show it");
        Assert.AreSequenceEqual(PageTestHost.Expect(PageAddress.GoodsResultLink(_profile, Clay), PageAddress.GoodsResultLink(_profile, Wood)), ListLinks(page), "Each good's name should link to its result");
    }

    /// <summary>
    /// A hello that renames the profile updates the profile line of the open page without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task GoodsSearchHelloRenameUpdatesProfileLine()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreProfileAsync(_profile, ProfileName);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await page.WaitForAssertionAsync(() => Assert.Contains(ProfileName, Paragraphs(page), "The page should show the profile's name"), PageTestHost.WaitBound);

        // Act
        await host.StoreProfileAsync(_profile, "Roma");

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("Roma", Paragraphs(page), "The page should show the new name"), PageTestHost.WaitBound);

        Assert.DoesNotContain(ProfileName, Paragraphs(page), "The page should no longer show the old name");
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// On a profile's list and result addresses a trade-routes notice of the profile and a tick of another profile make the
    /// page read nothing and leave it unchanged; a later catalog notice does read.
    /// </summary>
    /// <param name="good">The good segment of the address, or <see langword="null" /> for the list</param>
    /// <param name="shown">The shown goods or result rows, joined by <c>;</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(null, "Good 7")]
    [DataRow(WoodText, "Alpha|1.00|1.00|-1.00|1;Sum|1.00|1.00|-1.00|1")]
    public async Task GoodsSearchOtherProfileOrTradeRoutesNoticeLeavesPage(string? good, string shown)
    {
        // Arrange
        var clock = CreateClock();

        using var source = new FakeProfileStateSource(false);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, -1f, 1, 100f)))));

        await using var host = await CreateHostAsync(clock, source);

        await host.StoreProfileAsync(_profile, ProfileName);

        var page = Render(host, UiLanguage.English, ProfileText, good);

        await page.WaitForAssertionAsync(() => Assert.AreEqual(shown, Shown(page), "The page should show the stored state first"), PageTestHost.WaitBound);

        // Act
        await StoreTradeRoutesAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_otherProfile, 10, PageTestHost.Island(Session, 1, Beta, PageTestHost.Entry(Clay, 1f, 1f, 5f, 1, 100f))));
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Salt, "Salt", "Salz", null));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, source.Reads, "The catalog notice should cause one more read"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual([_profile, _profile], source.Reads.ToList(), "Only the first read and the catalog's should read, never for the trade routes or the other profile's tick");
        Assert.AreEqual(shown, Shown(page), "The shown goods or rows should stay unchanged");
    }

    /// <summary>
    /// The page without a profile in its address shows the goods of the profile with the newest latest tick and switches to
    /// another profile when its tick makes it the newest, keeping the field's text; a good of the list then leads to the
    /// result address of the shown profile.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task GoodsSearchWithoutProfileFollowsNewestProfile()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, null, null);

        await WaitForListAsync(page, 2);
        await TypeAsync(page, clock, "o");
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Wood"), ListNames(page), "The page should show the matching goods of the only profile with a tick"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_otherProfile, 10, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Stone, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(Salt, 1f, 1f, 1f, 1, 100f))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Stone"), ListNames(page), "The page should switch to the newest profile's goods under the kept text"), PageTestHost.WaitBound);

        Assert.AreEqual("o", FieldText(page), "The field should keep its text across the switch");
        Assert.AreSequenceEqual(PageTestHost.Expect(PageAddress.GoodsResultLink(_otherProfile, Stone)), ListLinks(page), "A good should lead to the result address of the shown profile");
    }

    /// <summary>
    /// The heading and the tab title are <c>Goods</c> / <c>Waren</c> on every address of the page that shows figures: the list,
    /// a result, a good no island carries and a list typed over a result; white space alone counts as an empty field.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="good">The good segment of the address, or <see langword="null" /> for the list</param>
    /// <param name="typed">The text typed into the field</param>
    /// <param name="listed">The number of goods the list should show, 0 when the result shows</param>
    /// <param name="heading">The heading of the page</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, null, " ", 2, "Goods", DisplayName = "List, English")]
    [DataRow(UiLanguage.German, null, " ", 2, "Waren", DisplayName = "List, German")]
    [DataRow(UiLanguage.English, WoodText, " ", 0, "Goods", DisplayName = "Result, English")]
    [DataRow(UiLanguage.German, WoodText, " ", 0, "Waren", DisplayName = "Result, German")]
    [DataRow(UiLanguage.English, ClayText, " ", 0, "Goods", DisplayName = "Uncarried good, English")]
    [DataRow(UiLanguage.German, ClayText, " ", 0, "Waren", DisplayName = "Uncarried good, German")]
    [DataRow(UiLanguage.English, WoodText, "hol", 1, "Goods", DisplayName = "List over a result, English")]
    [DataRow(UiLanguage.German, WoodText, "hol", 1, "Waren", DisplayName = "List over a result, German")]
    public async Task GoodsSearchRenderShowsHeadingAndTitle(UiLanguage language, string? good, string typed, int listed, string heading)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(Stone, 1f, 1f, 1f, 1, 100f))));

        var head = host.Context.Render<HeadOutlet>();
        var page = Render(host, language, ProfileText, good);

        await page.WaitForAssertionAsync(() => Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The page should show its figures first"), PageTestHost.WaitBound);

        // Act
        await TypeAsync(page, clock, typed);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(listed, page.FindAll(ListSelector), "The page should show the list or the result the typed text asks for"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should be the goods search's");
        Assert.AreEqual($"Censio – {heading}", head.Find("title").TextContent, "The tab title should name the goods search");
    }

    /// <summary>
    /// The page offers no <c>Delete history</c> button.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task GoodsSearchRenderShowsNoDeleteButton()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        // Act
        var page = Render(host, UiLanguage.English, ProfileText, WoodText);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 2, PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("button").Where(button => button.TextContent.Trim() == "Delete history").ToList(), "The page should offer no Delete history button");
    }

    /// <summary>
    /// Typing into the field narrows the list, without a button, to the goods whose English or German name contains the
    /// trimmed text with letter case ignored, fallback names included.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="typed">The text typed</param>
    /// <param name="expected">The shown goods, joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, "HOLZ", "Wood", DisplayName = "German name, English shown")]
    [DataRow(UiLanguage.German, "wOOd", "Holz", DisplayName = "English name, German shown")]
    [DataRow(UiLanguage.English, "  ware 8  ", "Good 8", DisplayName = "German fallback, trimmed")]
    [DataRow(UiLanguage.German, "GOOD 8", "Ware 8", DisplayName = "English fallback")]
    [DataRow(UiLanguage.English, "o", "Good 8|Wood", DisplayName = "Several matches in order")]
    public async Task GoodsSearchTypingFiltersList(UiLanguage language, string typed, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(Unnamed, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(Clay, 1f, 1f, 1f, 1, 100f))));

        var page = Render(host, language, ProfileText, null);

        await WaitForListAsync(page, 3);

        // Act
        await TypeAsync(page, clock, typed);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(expected, string.Join('|', ListNames(page)), "The list should show the goods whose English or German name contains the trimmed text"), PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("button"), "The search should need no button");
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The search should not navigate or reload");
    }

    /// <summary>
    /// With more than 500 goods to list, 500 show and the line of the count follows the list.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The line of E9</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, "Showing 500 of 501 goods.")]
    [DataRow(UiLanguage.German, "500 von 501 Waren angezeigt.")]
    public async Task GoodsSearchRenderShowsCapLine(UiLanguage language, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, [.. Enumerable.Range(1, 501).Select(guid => PageTestHost.Entry(guid, 1f, 1f, 1f, 1, 100f))])));

        // Act
        var page = Render(host, language, ProfileText, null);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(ListSelector).Count == 500, PageTestHost.WaitBound);

        Assert.Contains(expected, Paragraphs(page), "The line of the count should follow the list");
    }

    /// <summary>
    /// The field accepts at most 100 characters, and the server, not trusting it, matches only the first 100 characters of a
    /// longer text: 101 characters whose first 100 are a good's name find that good.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task GoodsSearchFieldHasMaxLength()
    {
        // Arrange
        var name = new string('a', 100);
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Wood, name, name, null), PageTestHost.GoodEntry(Clay, "Clay", "Lehm", null));
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await WaitForListAsync(page, 2);

        // Act
        await TypeAsync(page, clock, name + "b");

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(name), ListNames(page), "Only the first 100 characters of the text should be matched"), PageTestHost.WaitBound);

        Assert.AreEqual("100", page.Find(FieldSelector).GetAttribute("maxlength"), "The field should accept at most 100 characters");
    }

    /// <summary>
    /// A malformed profile, a malformed or overlong good and an unknown profile show the not-found text under the regions
    /// heading and tab title, without a table, a list or the as-of line, and without echoing the address.
    /// </summary>
    /// <param name="profile">The profile segment of the address</param>
    /// <param name="good">The good segment of the address, or <see langword="null" /></param>
    /// <param name="segment">The segment the page should not echo</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow("x7q", null, "x7q", DisplayName = "Malformed profile")]
    [DataRow(ProfileText, "x7q", "x7q", DisplayName = "Malformed good")]
    [DataRow(ProfileText, "12345678901", "12345678901", DisplayName = "Good of eleven digits")]
    [DataRow("3f2504e0-4f89-41d3-9a0c-0305e82c3301", null, "3f2504e0", DisplayName = "Unknown profile")]
    [DataRow("3f2504e0-4f89-41d3-9a0c-0305e82c3301", WoodText, "3f2504e0", DisplayName = "Unknown profile with a good")]
    public async Task GoodsSearchAddressNamingNothingShowsNotFound(string profile, string? good, string segment)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var head = host.Context.Render<HeadOutlet>();

        // Act
        var page = Render(host, UiLanguage.English, profile, good);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(NotFoundText, PageTestHost.Text(page), "An address naming nothing should show the not-found text"), PageTestHost.WaitBound);

        Assert.AreEqual("Regions", page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.AreEqual("Censio – Regions", head.Find("title").TextContent, "The tab title should be the regions title");
        Assert.IsEmpty(page.FindAll("table"), "An address naming nothing should show no table");
        Assert.IsEmpty(page.FindAll(ListSelector), "An address naming nothing should show no list");
        Assert.DoesNotContain("As of", PageTestHost.Text(page), "A page that is not found should show no as-of line");
        Assert.DoesNotContain(segment, PageTestHost.Text(page), "The page should not echo the address");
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
    [TestCategory("AC7")]
    [DataRow(UiLanguage.English, LoadingState, "Regions", "Loading…")]
    [DataRow(UiLanguage.German, LoadingState, "Regionen", "Wird geladen…")]
    [DataRow(UiLanguage.English, FailedState, "Regions", "The data cannot be read right now. Reload the page to try again.")]
    [DataRow(UiLanguage.German, FailedState, "Regionen", "Die Daten können gerade nicht gelesen werden. Laden Sie die Seite neu, um es erneut zu versuchen.")]
    [DataRow(UiLanguage.English, "NoData", "Regions", "No data yet. The pages fill once the Companion sends data.")]
    [DataRow(UiLanguage.German, "NoData", "Regionen", "Noch keine Daten. Die Seiten füllen sich, sobald der Companion Daten sendet.")]
    public async Task GoodsSearchStatusTextShowsRegionsHeading(UiLanguage language, string state, string heading, string expected)
    {
        // Arrange
        var clock = CreateClock();

        using var source = CreateStatusSource(state);

        await using var host = await CreateHostAsync(clock, source);

        var head = host.Context.Render<HeadOutlet>();

        // Act
        var page = Render(host, language, ProfileText, WoodText);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), $"The page should show the text of the state {state}"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.AreEqual($"Censio – {heading}", head.Find("title").TextContent, "The tab title should be the regions title");
        Assert.HasCount(1, page.FindComponents<DataStatus>(), "The page should show the banner as the other data pages do");
        Assert.IsEmpty(page.FindAll("table"), "The page should show no table");
    }

    /// <summary>
    /// The page without a profile in its address, before any profile holds a tick, shows the text of a page without data
    /// under the regions heading and no table.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="heading">The regions heading of the language</param>
    /// <param name="expected">The text of a page without data</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(UiLanguage.English, "Regions", "No data yet. The pages fill once the Companion sends data.")]
    [DataRow(UiLanguage.German, "Regionen", "Noch keine Daten. Die Seiten füllen sich, sobald der Companion Daten sendet.")]
    public async Task GoodsSearchWithoutProfileBeforeAnyTickShowsNoDataText(UiLanguage language, string heading, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        // Act
        var page = Render(host, language, null, null);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "The page should show the text of a page without data"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, page.Find("h1").TextContent.Trim(), "The heading should be the regions heading");
        Assert.IsEmpty(page.FindAll("table"), "The page should show no table");
        Assert.IsEmpty(page.FindAll(ListSelector), "The page should list no good");
    }

    /// <summary>
    /// A new good in the address while the read of the old one is in flight discards that read: the page never shows the old
    /// good's result and ends at the new good's after one more read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task GoodsSearchGoodChangedDuringReadShowsOnlyNewGood()
    {
        // Arrange
        var clock = CreateClock();

        using var source = new FakeProfileStateSource(true);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 3f, 3f, -1f, 1, 100f), PageTestHost.Entry(Clay, 2f, 2f, 5f, 4, 100f)))));

        await using var host = await CreateHostAsync(clock, source);

        var page = Render(host, UiLanguage.English, ProfileText, WoodText);
        var markups = new ConcurrentQueue<string>();

        page.OnMarkupUpdated += (_, _) => markups.Enqueue(page.Markup);

        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        page.Render(parameters => parameters.Add(search => search.Good, ClayText));
        source.ReleaseReads();

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|2.00|2.00|+5.00|4", "Sum|2.00|2.00|+5.00|4"), Describe(page), "The page should show the result of the good of its new address"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual([_profile, _profile], source.Reads.ToList(), "The page should read the new good once the old read ended");
        Assert.IsEmpty(markups.Where(markup => markup.Contains("-1.00", StringComparison.Ordinal)).ToList(), "The page should never show the result of the good of its old address");
    }

    /// <summary>
    /// In a result each region's name links to its island list, each island's name to its goods table and the last cell's
    /// <c>Charts</c> / <c>Diagramme</c> link to the good's page on that island; the result's header has the spec's columns.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="headers">The header texts of a result table, joined by <c>|</c></param>
    /// <param name="charts">The text of the charts link</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(UiLanguage.English, "Island|Production|Consumption|Delta|Buildings|", "Charts")]
    [DataRow(UiLanguage.German, "Insel|Produktion|Verbrauch|Delta|Gebäude|", "Diagramme")]
    public async Task GoodsSearchResultLinksIslandGoodPageAndRegion(UiLanguage language, string headers, string charts)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreRegionCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f)), PageTestHost.Island(Session, 2, Beta, PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f))));

        // Act
        var page = Render(host, language, ProfileText, WoodText);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 3, PageTestHost.WaitBound);

        var alpha = new IslandKey(Session, 1, 0);
        var beta = new IslandKey(Session, 2, 0);

        Assert.AreEqual(headers, string.Join('|', PageTestHost.Headers(page).Take(6)), "A result table should have the spec's columns, the last one unlabelled");
        Assert.AreSequenceEqual(PageTestHost.Expect(PageAddress.RegionLink(_profile, Session)), [.. page.FindAll("h3 a").Select(link => link.GetAttribute("href") ?? string.Empty)], "The region's name should link to its island list");
        Assert.AreSequenceEqual(PageTestHost.Expect(PageAddress.IslandLink(_profile, alpha), PageAddress.GoodLink(_profile, alpha, Wood), PageAddress.IslandLink(_profile, beta), PageAddress.GoodLink(_profile, beta, Wood)), [.. PageTestHost.RowLinks(page).Select(link => link ?? string.Empty)], "Each island row should link the island's goods table and the good's page on that island");
        Assert.AreSequenceEqual(PageTestHost.Expect(charts, charts), [.. page.FindAll(RowSelector).Select(row => row.QuerySelectorAll("td")[^1].TextContent.Trim()).Where(text => text.Length > 0)], "The last cell of each island row should be the charts link");
    }

    /// <summary>
    /// The address of a result, opened as after a reload or from a copied address, shows the good's heading with its icon
    /// and its rows, with an empty field.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task GoodsSearchResultAddressShowsGoodWithEmptyField()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Wood, "Wood", "Holz", IconReference(Wood)));
        await host.StoreIconAsync(IconReference(Wood));
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        // Act
        var page = Render(host, UiLanguage.English, ProfileText, WoodText);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 2, PageTestHost.WaitBound);

        Assert.AreEqual("Wood", page.Find("h2").TextContent.Trim(), "The result heading should name the good of the address");
        Assert.AreEqual($"/icons/{IconReference(Wood)}", page.Find("h2 img").GetAttribute("src"), "The result heading should show the good's icon");
        Assert.AreEqual("Alpha|1.00|1.00|+1.00|1", Describe(page)[0], "The result should list the island carrying the good");
        Assert.AreEqual(string.Empty, FieldText(page), "The field should be empty");
        Assert.IsEmpty(page.FindAll(ListSelector), "The result should show no list");
    }

    /// <summary>
    /// Selecting a good of the list leads to its result address; the page shown for that address empties the field and shows
    /// the result in place of the list.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task GoodsSearchSelectingGoodClearsField()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await WaitForListAsync(page, 2);
        await TypeAsync(page, clock, "o");
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(PageAddress.GoodsResultLink(_profile, Wood)), ListLinks(page), "The matching good should link to its result address"), PageTestHost.WaitBound);

        // Act
        page.Render(parameters => parameters.Add(search => search.Good, WoodText));

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 2, PageTestHost.WaitBound);

        Assert.AreEqual("Wood", page.Find("h2").TextContent.Trim(), "The result of the selected good should show");
        Assert.AreEqual(string.Empty, FieldText(page), "Selecting a good should empty the field");
        Assert.IsEmpty(page.FindAll(ListSelector), "The result should show in place of the list");
    }

    /// <summary>
    /// Typing over a shown result shows the matching list in its place, and emptying the field shows the result again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task GoodsSearchTypingOverResultShowsListThenResult()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, WoodText);

        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 2, PageTestHost.WaitBound);
        await TypeAsync(page, clock, "LEH");
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Clay"), ListNames(page), "Typing over the result should show the matching list"), PageTestHost.WaitBound);

        Assert.IsEmpty(page.FindAll("table"), "The list should show in place of the result");
        Assert.AreEqual("Goods", page.Find("h1").TextContent.Trim(), "The heading should stay the goods search's over the list");

        // Act
        await TypeAsync(page, clock, string.Empty);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 2, PageTestHost.WaitBound);

        Assert.AreEqual("Wood", page.Find("h2").TextContent.Trim(), "Emptying the field should show the result again");
        Assert.IsEmpty(page.FindAll(ListSelector), "Emptying the field should hide the list");
    }

    /// <summary>
    /// On a result's address, typing a part of the good's name shows the list in place of the result; clicking the good's
    /// list link, which leads to the address already shown, empties the field and shows the result again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task GoodsSearchSelectingShownGoodFromListClearsFieldAndShowsResult()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, WoodText);

        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 2, PageTestHost.WaitBound);
        await TypeAsync(page, clock, "woo");
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(PageAddress.GoodsResultLink(_profile, Wood)), ListLinks(page), "The list should link the good to the address already shown"), PageTestHost.WaitBound);

        // Act
        await page.Find($"{ListSelector} a").ClickAsync(new MouseEventArgs());
        page.Render(parameters => parameters.Add(search => search.Good, WoodText));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(string.Empty, FieldText(page), "Selecting the shown good from the list should empty the field"), PageTestHost.WaitBound);

        Assert.AreEqual("Wood", page.Find("h2").TextContent.Trim(), "The result heading of the good should show again");
        Assert.HasCount(1, page.FindAll("table"), "The result table of the region should show again, without a total table");
        Assert.IsEmpty(page.FindAll(ListSelector), "The result should show in place of the list");
    }

    /// <summary>
    /// Once a result replaced the list and a tick replaced the view the list was found in, that view's goods search is
    /// collected: the page keeps no view other than the shown one (N2).
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    public async Task GoodsSearchResultAfterListKeepsNoEarlierView()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = host.Render<GoodsSearchProbe>(UiLanguage.English, parameters => parameters.Add(search => search.Profile, ProfileText).Add(search => search.Good, null));

        await page.WaitForStateAsync(() => page.FindAll(ListSelector).Count == 2, PageTestHost.WaitBound);

        var listedGoods = WeakShownGoods(page);

        page.Render(parameters => parameters.Add(search => search.Good, WoodText));

        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 2, PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 10, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 2f, 2f, 1f, 1, 100f))));
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|2.00|2.00|+1.00|1", "Sum|2.00|2.00|+1.00|1"), DescribeShown(page), "The tick should replace the shown view"), PageTestHost.WaitBound);

        // One more render of the same view, so that the renderer's previous render tree, which still holds the frames of the
        // earlier view, is replaced as well: only what the page itself keeps can hold the earlier view then
        page.Render();

        Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|2.00|2.00|+1.00|1", "Sum|2.00|2.00|+1.00|1"), DescribeShown(page), "The render should show the same result");
#pragma warning disable S1215 // The test checks that the page leaves an earlier view collectable, which only a collection shows
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
#pragma warning restore S1215

        // Assert
        Assert.IsFalse(listedGoods.IsAlive, "The page should keep no view other than the shown one, so the goods search of the view its list was found in is collected (N2)");
    }

    /// <summary>
    /// The result orders its regions by shown name with letter case ignored, equal names told apart and ordered by region
    /// GUID, and each region's islands by shown name, the unnamed island by its fallback, equal names by island key.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="regions">The region headings in order, joined by <c>|</c></param>
    /// <param name="islands">The island names of the rows of the first <c>Latium</c> in order, joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(UiLanguage.English, "albion|Latium (900001)|Latium (900002)", "Alpha 1.00|beta 2.00|Gamma 4.00|Gamma 5.00|Unnamed island 3.00")]
    [DataRow(UiLanguage.German, "albion|Latium (900001)|Latium (900002)", "Alpha 1,00|beta 2,00|Gamma 4,00|Gamma 5,00|Unbenannte Insel 3,00")]
    public async Task GoodsSearchRenderOrdersRegionsAndIslandsByName(UiLanguage language, string regions, string islands)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreCatalogAsync(PageTestHost.RegionEntry(Session, 900001, "Latium", "Latium"), PageTestHost.RegionEntry(OtherSession, 900002, "Latium", "Latium"), PageTestHost.RegionEntry(ThirdSession, 900003, "albion", "albion"));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(OtherSession, 1, "Zeta", PageTestHost.Entry(Wood, 9f, 1f, 1f, 1, 100f)),
                                                     PageTestHost.Island(Session, 5, "Gamma", PageTestHost.Entry(Wood, 5f, 1f, 1f, 1, 100f)),
                                                     PageTestHost.Island(Session, 3, string.Empty, PageTestHost.Entry(Wood, 3f, 1f, 1f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, "beta", PageTestHost.Entry(Wood, 2f, 1f, 1f, 1, 100f)),
                                                     PageTestHost.Island(Session, 4, "Gamma", PageTestHost.Entry(Wood, 4f, 1f, 1f, 1, 100f)),
                                                     PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f)),
                                                     PageTestHost.Island(ThirdSession, 1, "Omega", PageTestHost.Entry(Wood, 8f, 1f, 1f, 1, 100f))));

        // Act
        var page = Render(host, language, ProfileText, WoodText);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll(RowSelector).Count == 11, PageTestHost.WaitBound);

        var rows = PageTestHost.Rows(page);

        Assert.AreEqual(regions, string.Join('|', page.FindAll("h3").Select(heading => heading.TextContent.Trim())), "The regions should be ordered and named as on the region overview");
        Assert.AreEqual(islands, string.Join('|', rows.Skip(2).Take(5).Select(cells => $"{cells[0]} {cells[1]}")), "The islands should be ordered by shown name, then by island key");
    }

    /// <summary>
    /// Typing into the field reads nothing through the page reader: the source the reader reads counts no read after the
    /// first.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task GoodsSearchTypingReadsNothing()
    {
        // Arrange
        var clock = CreateClock();

        using var source = new FakeProfileStateSource(false);

        source.Store(_profile, StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(Clay, 1f, 1f, 1f, 1, 100f)))));

        await using var host = await CreateHostAsync(clock, source);

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await WaitForListAsync(page, 2);

        Assert.HasCount(1, source.Reads, "The page should have read once to show the list");

        // Act
        await TypeAsync(page, clock, "9");

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Good 9"), ListNames(page), "The typed text should narrow the list"), PageTestHost.WaitBound);

        Assert.HasCount(1, source.Reads, "Typing should cause no read");
    }

    /// <summary>
    /// The search text is never logged, never put into a link or the address and never rendered as markup: a text with
    /// markup and pattern characters matches a name holding them literally, the name shows as text, and no log line, no
    /// link and no address carries the text.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task GoodsSearchSearchTextInNoLinkOrLog()
    {
        // Arrange
        const string typed = "<b>%2A*";
        const string name = "Wood <b>%2A*</b>";

        var clock = CreateClock();
        var logs = new RecordingLoggerProvider();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken,
                                                              configureServices: services =>
                                                                                 {
                                                                                     services.AddSingleton<TimeProvider>(clock);
                                                                                     services.AddLogging(logging => logging.AddProvider(logs));
                                                                                 });

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Wood, name, "Holz", null), PageTestHost.GoodEntry(Clay, "Clay", "Lehm", null));
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await WaitForListAsync(page, 2);

        // Act
        await TypeAsync(page, clock, typed);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(name), ListNames(page), "The text should match the name holding its characters literally"), PageTestHost.WaitBound);

        var navigation = host.Context.Services.GetRequiredService<BunitNavigationManager>();

        Assert.IsEmpty(page.FindAll("ul li b"), "The name should not be rendered as markup");
        Assert.IsEmpty(page.FindAll("a").Select(link => link.GetAttribute("href") ?? string.Empty).Where(link => link.Contains("%2A", StringComparison.Ordinal) || link.Contains('<', StringComparison.Ordinal) || link.Contains('*', StringComparison.Ordinal)).ToList(), "No link should carry the search text");
        Assert.DoesNotContain("%2A", navigation.Uri, "The address should not carry the search text");
        Assert.IsEmpty(navigation.History, "The search should not navigate");
        Assert.IsEmpty(logs.Logger.Entries, "The page should log nothing");
    }

    /// <summary>
    /// Creates the clock the search field's debounce runs on.
    /// </summary>
    /// <returns>The clock</returns>
    private static RecordingTimeProvider CreateClock()
    {
        return new RecordingTimeProvider(_baseReceiveTime);
    }

    /// <summary>
    /// Creates a tick of a profile whose island <c>Alpha</c> carries <c>Wood</c> and <c>Clay</c>.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="receiveSeconds">The receive time in seconds</param>
    /// <returns>The tick</returns>
    private static ContractTick WoodAndClayTick(Guid profileId, long receiveSeconds)
    {
        return PageTestHost.Tick(profileId, receiveSeconds, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f), PageTestHost.Entry(Clay, 1f, 1f, 1f, 1, 100f)));
    }

    /// <summary>
    /// Stores the catalog that names <c>Wood</c>, <c>Clay</c>, <c>Stone</c> and <c>Salt</c> in English and German.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>A task that completes when the catalog is stored</returns>
    private static Task StoreGoodsCatalogAsync(PageTestHost host)
    {
        return host.StoreCatalogAsync(PageTestHost.GoodEntry(Wood, "Wood", "Holz", null),
                                      PageTestHost.GoodEntry(Clay, "Clay", "Lehm", null),
                                      PageTestHost.GoodEntry(Stone, "Stone", "Stein", null),
                                      PageTestHost.GoodEntry(Salt, "Salt", "Salz", null));
    }

    /// <summary>
    /// Stores the region catalog and a tick with the good <c>Wood</c> on two islands of <c>Latium</c> and one of <c>Albion</c>,
    /// so the result has two regions and a total of production 3, consumption 3, delta 3 and buildings 2 (1 + 0 + 1).
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>A task that completes when the data is stored</returns>
    private static async Task StoreTwoRegionResultAsync(PageTestHost host)
    {
        await StoreRegionCatalogAsync(host);
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f)),
                                                     PageTestHost.Island(Session, 2, Beta, PageTestHost.Entry(Wood, 1f, 1f, 1f, 0, 100f)),
                                                     PageTestHost.Island(OtherSession, 1, "Delos", PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f))));
    }

    /// <summary>
    /// Tells whether the search field's root element, an ancestor of its input, carries the spacing class.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns><see langword="true" /> when an ancestor of the input carries the spacing class</returns>
    private static bool FieldCarriesSpacing(IRenderedComponent<GoodsSearch> page)
    {
        var element = page.Find(FieldSelector).ParentElement;

        while (element is not null)
        {
            if (element.ClassList.Contains(SpacingClass))
            {
                return true;
            }

            element = element.ParentElement;
        }

        return false;
    }

    /// <summary>
    /// Stores the catalog that names the session 3245 <c>Latium</c> and the session 6627 <c>Albion</c>.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>A task that completes when the catalog is stored</returns>
    private static Task StoreRegionCatalogAsync(PageTestHost host)
    {
        return host.StoreCatalogAsync(PageTestHost.RegionEntry(Session, 900001, "Latium", "Latium DE"), PageTestHost.RegionEntry(OtherSession, 900002, "Albion", "Albion DE"));
    }

    /// <summary>
    /// Creates a state of the test profile whose latest tick holds the islands, each listed.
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
    /// Creates the fake source of a state of <see cref="GoodsSearchStatusTextShowsRegionsHeading" />: a read held until
    /// released, a failed read, or a profile without a tick.
    /// </summary>
    /// <param name="state">The state</param>
    /// <returns>The source</returns>
    private static FakeProfileStateSource CreateStatusSource(string state)
    {
        var source = new FakeProfileStateSource(state == LoadingState);
        var read = state switch
                   {
                       LoadingState => StoredRead(CreateState(PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, -1f, 1, 100f)))),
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
    /// Renders the goods search for an address.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <param name="profile">The profile segment of the address, or <see langword="null" /> for <c>/goods</c></param>
    /// <param name="good">The good segment of the address, or <see langword="null" /> for the list</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<GoodsSearch> Render(PageTestHost host, UiLanguage language, string? profile, string? good)
    {
        return host.Render<GoodsSearch>(language,
                                        parameters => parameters.Add(page => page.Profile, profile)
                                                                .Add(page => page.Good, good));
    }

    /// <summary>
    /// Waits until the list shows a number of goods.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="count">The number of goods</param>
    /// <returns>A task that completes when the list shows them</returns>
    private static Task WaitForListAsync(IRenderedComponent<GoodsSearch> page, int count)
    {
        return page.WaitForAssertionAsync(() => Assert.HasCount(count, page.FindAll(ListSelector), "The list should show the goods of the latest tick"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Gives the text of the search field.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The text, empty for none</returns>
    private static string FieldText(IRenderedComponent<GoodsSearch> page)
    {
        return page.Find(FieldSelector).GetAttribute("value") ?? string.Empty;
    }

    /// <summary>
    /// Gives the shown names of the goods of the list, in order.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The names</returns>
    private static List<string> ListNames(IRenderedComponent<GoodsSearch> page)
    {
        return [.. page.FindAll(ListSelector).Select(item => Normalize(item.TextContent))];
    }

    /// <summary>
    /// Gives the addresses the goods of the list link to, in order.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The addresses, empty for a good without a link</returns>
    private static List<string> ListLinks(IRenderedComponent<GoodsSearch> page)
    {
        return [.. page.FindAll(ListSelector).Select(item => item.QuerySelector("a")?.GetAttribute("href") ?? string.Empty)];
    }

    /// <summary>
    /// Gives the icon addresses of the goods of the list, in order.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The addresses, empty for a good without an icon</returns>
    private static List<string> ListIcons(IRenderedComponent<GoodsSearch> page)
    {
        return [.. page.FindAll(ListSelector).Select(item => item.QuerySelector("img")?.GetAttribute("src") ?? string.Empty)];
    }

    /// <summary>
    /// Gives the trimmed texts of the page's paragraphs.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The texts</returns>
    private static List<string> Paragraphs(IRenderedComponent<GoodsSearch> page)
    {
        return [.. page.FindAll("p").Select(paragraph => Normalize(paragraph.TextContent))];
    }

    /// <summary>
    /// Describes each body row of the result's tables as the texts of its first five cells joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The rows</returns>
    private static List<string> Describe(IRenderedComponent<GoodsSearch> page)
    {
        return [.. page.FindAll(RowSelector).Select(DescribeRow)];
    }

    /// <summary>
    /// Describes a body row as the texts of its first five cells joined by <c>|</c>.
    /// </summary>
    /// <param name="row">The row</param>
    /// <returns>The description</returns>
    private static string DescribeRow(IElement row)
    {
        return string.Join('|', row.QuerySelectorAll("td").Take(FigureCells).Select(cell => Normalize(cell.TextContent)));
    }

    /// <summary>
    /// Describes the body rows of a rendered component as the texts of their first five cells joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered component</param>
    /// <returns>The descriptions</returns>
    private static List<string> DescribeShown(IRenderedComponent<GoodsSearchProbe> page)
    {
        return [.. page.FindAll(RowSelector).Select(DescribeRow)];
    }

    /// <summary>
    /// Gives a weak reference to the goods search of the view the page shows, so that no strong reference outlives the call.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The weak reference</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference WeakShownGoods(IRenderedComponent<GoodsSearchProbe> page)
    {
        return new WeakReference(page.Instance.ShownGoods ?? throw new AssertFailedException("The page should show a view with a goods search"));
    }

    /// <summary>
    /// Describes what the page shows: the goods of the list, or else the result's rows, joined by <c>;</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The description</returns>
    private static string Shown(IRenderedComponent<GoodsSearch> page)
    {
        return string.Join(';', ListNames(page).Concat(Describe(page)));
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
    /// Types a text into the search field and advances the clock past the debounce interval once the field's timer runs.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="clock">The clock of the field</param>
    /// <param name="text">The text, the field's whole value</param>
    /// <returns>A task that completes when the debounce interval has passed</returns>
    private async Task TypeAsync(IRenderedComponent<GoodsSearch> page, RecordingTimeProvider clock, string text)
    {
        var timers = clock.Delays.Count(delay => delay == _debounce);

        await page.Find(FieldSelector).InputAsync(new ChangeEventArgs
                                                  {
                                                      Value = text
                                                  });
        await clock.WaitForDelaysAsync(_debounce, timers + 1, TestContext.CancellationToken).WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        clock.Advance(_pastDebounce);
    }

    /// <summary>
    /// Creates a host whose search field runs on the given clock, over the state or a fake source.
    /// </summary>
    /// <param name="clock">The clock of the search field</param>
    /// <param name="source">The fake source the page reader reads, or <see langword="null" /> for the state</param>
    /// <returns>The host</returns>
    private Task<PageTestHost> CreateHostAsync(RecordingTimeProvider clock, FakeProfileStateSource? source = null)
    {
        return PageTestHost.CreateAsync(TestContext.CancellationToken, source, configureServices: services => services.AddSingleton<TimeProvider>(clock));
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