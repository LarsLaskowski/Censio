using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

using AngleSharp.Dom;

using Bunit;
using Bunit.TestDoubles;

using Censio.Contracts;
using Censio.Pipe.Tests;
using Censio.Server.Components;
using Censio.Server.Components.Layout;
using Censio.Server.Components.Pages;
using Censio.Server.Data;
using Censio.Server.Data.Tests;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using MudBlazor;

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
    /// The selector of the clear button of the search field.
    /// </summary>
    private const string ClearSelector = "button.censio-clear-button";

    /// <summary>
    /// The selector of the block of the search field, its count and its status message.
    /// </summary>
    private const string SearchBlockSelector = ".censio-goods-search";

    /// <summary>
    /// The selector of the visible count beside the search field.
    /// </summary>
    private const string CountSelector = ".censio-goods-search > span";

    /// <summary>
    /// The selector of the status message of the search.
    /// </summary>
    private const string StatusSelector = ".censio-goods-search [role='status']";

    /// <summary>
    /// The selector of the tiles.
    /// </summary>
    private const string TileSelector = "a.censio-tile";

    /// <summary>
    /// The text of no matching good in English.
    /// </summary>
    private const string NoMatchText = "No good matches the search.";

    /// <summary>
    /// The text of a latest tick without goods in English.
    /// </summary>
    private const string NoGoodsText = "No goods in the latest tick.";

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

    /// <summary>
    /// The good segment of the address of the good of <see cref="CoverageScenario" />.
    /// </summary>
    private const string CoveredText = "1001";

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
    [TestCategory("AC8")]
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
    [TestCategory("AC5")]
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
    [TestCategory("AC5")]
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
    [TestCategory("AC5")]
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
    [TestCategory("AC5")]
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
    /// A stored set of trade routes of the shown profile and a tick of another profile leave the list of an open page: the
    /// page reads nothing and leaves it unchanged; a later catalog notice does read.
    /// </summary>
    /// <param name="good">The good segment of the address, or <see langword="null" /> for the list</param>
    /// <param name="shown">The shown goods, joined by <c>;</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [TestCategory("AC15")]
    [DataRow(null, "Good 7")]
    public Task GoodsSearchOtherProfileOrTradeRoutesNoticeLeavesPage(string? good, string shown)
    {
        return AssertNoticeLeavesPageAsync(good, shown, true);
    }

    /// <summary>
    /// A tick of another profile leaves the result of a good of an open page: the page reads nothing and leaves it
    /// unchanged; a later catalog notice does read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public Task GoodsSearchResultOtherProfileLeavesPage()
    {
        return AssertNoticeLeavesPageAsync(WoodText, "Alpha|1.00|1.00|-1.00|1;Sum|1.00|1.00|-1.00|1", false);
    }

    /// <summary>
    /// The result of a good marks an island's covered deficit as the island page does.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC11")]
    public async Task GoodsSearchCoveredDeficitShowsMarker()
    {
        // Arrange
        await using var host = await CreateHostAsync(CreateClock());

        await host.StoreTicksAsync(CoverageScenario.Tick(_profile, 0, 2f));
        await CoverageScenario.StoreRouteAsync(host, _profile);

        // Act
        var page = Render(host, UiLanguage.English, ProfileText, CoveredText);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"-1.00|none|{CoverageScenario.Marker}", DescribeDeficit(page), "The island's covered deficit should be marked"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// With an island's covered deficit the sum row of its region keeps the error colour and no sum row carries the marker.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC11")]
    public async Task GoodsSearchSumRowsKeepColour()
    {
        // Arrange
        await using var host = await CreateHostAsync(CreateClock());

        // The supplier lies in another session, so the consumer's region sums to its deficit
        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(CoverageScenario.Good, 1f, 2f, -1f, 1, 100f)),
                                                     PageTestHost.Island(OtherSession, 1, Beta, PageTestHost.Entry(CoverageScenario.Good, 5f, 1f, 2f, 1, 100f))));
        await host.StoreRoutesAsync(_profile,
                                    _baseReceiveTime.AddSeconds(5),
                                    new ContractTradeRoute
                                    {
                                        Id = 1,
                                        Name = "Supply",
                                        Folder = "F",
                                        MajorProblems = 0,
                                        MinorProblems = 0,
                                        Ships = 1,
                                        LostShips = 0,
                                        Stations = [
                                                       new ContractTradeRouteStation
                                                       {
                                                           SessionGuid = OtherSession,
                                                           IslandId = 1,
                                                           AreaIndex = 0,
                                                           Loads = [CoverageScenario.Good],
                                                           Unloads = []
                                                       },
                                                       new ContractTradeRouteStation
                                                       {
                                                           SessionGuid = Session,
                                                           IslandId = 1,
                                                           AreaIndex = 0,
                                                           Loads = [],
                                                           Unloads = [CoverageScenario.Good]
                                                       }
                                                   ]
                                    });

        // Act
        var page = Render(host, UiLanguage.English, ProfileText, CoveredText);

        // Assert
        var expected = PageTestHost.Expect($"-1.00|none|{CoverageScenario.Marker}", "-1.00|error|", "+2.00|success|", "+2.00|success|", "+1.00|success|");

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(expected, [.. page.FindAll(RowSelector).Select(DescribeDeltaOf)], "Only the island's row should be marked and the sum rows keep their colours"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An open result follows a new set of trade routes and a new tick that change what is covered.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    public async Task GoodsSearchFollowsTradeRoutesAndTick()
    {
        // Arrange
        await using var host = await CreateHostAsync(CreateClock());

        await host.StoreTicksAsync(CoverageScenario.Tick(_profile, 0, 2f));

        var page = Render(host, UiLanguage.English, ProfileText, CoveredText);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("-1.00|error|", DescribeDeficit(page), "Without routes the deficit should show"), PageTestHost.WaitBound);

        // Act
        await CoverageScenario.StoreRouteAsync(host, _profile);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"-1.00|none|{CoverageScenario.Marker}", DescribeDeficit(page), "The new routes should cover the deficit"), PageTestHost.WaitBound);

        await host.StoreTicksAsync(CoverageScenario.Tick(_profile, 10, 0.5f));

        await page.WaitForAssertionAsync(() => Assert.AreEqual("-1.00|error|", DescribeDeficit(page), "The new tick should end the coverage"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// The result of a good marks an island's sufficient deficit as the island page does, and neither its sum row nor the
    /// total row.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task GoodsSearchSufficientDeficitShowsMarker()
    {
        // Arrange
        await using var host = await CreateHostAsync(CreateClock());

        await host.StoreTicksAsync(PageTestHost.Tick(_profile,
                                                     0,
                                                     PageTestHost.Island(Session, 1, Alpha, PageTestHost.FullOutputEntry(CoverageScenario.Good, 1.27f, 5f, 19.33f, 6f)),
                                                     PageTestHost.Island(OtherSession, 1, Beta, PageTestHost.Entry(CoverageScenario.Good, 5f, 1f, 2f, 1, 100f))));

        // Act
        var page = Render(host, UiLanguage.English, ProfileText, CoveredText);

        // Assert
        var expected = PageTestHost.Expect($"-3.73|none|{CoverageScenario.SufficientMarker}", "-3.73|error|", "+2.00|success|", "+2.00|success|", "-1.73|error|");

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(expected, [.. page.FindAll(RowSelector).Select(DescribeDeltaOf)], "Only the island's row should be marked and the sum rows keep their colours"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An open result follows a new set of trade routes and a new tick that change the marker.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task GoodsSearchMarkerFollowsTradeRoutesAndTick()
    {
        // Arrange
        await using var host = await CreateHostAsync(CreateClock());

        await host.StoreTicksAsync(CoverageScenario.FullOutputTick(_profile, 0, 2f, 3f));

        var page = Render(host, UiLanguage.English, ProfileText, CoveredText);

        await page.WaitForAssertionAsync(() => Assert.AreEqual($"-1.00|none|{CoverageScenario.SufficientMarker}", DescribeDeficit(page), "Without routes the deficit should be marked as sufficient"), PageTestHost.WaitBound);

        // Act
        await CoverageScenario.StoreRouteAsync(host, _profile);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual($"-1.00|none|{CoverageScenario.Marker}", DescribeDeficit(page), "The new routes should cover the deficit"), PageTestHost.WaitBound);

        await host.StoreTicksAsync(CoverageScenario.FullOutputTick(_profile, 10, 0.5f, 1.5f));

        await page.WaitForAssertionAsync(() => Assert.AreEqual("-1.00|error|", DescribeDeficit(page), "The new tick should end both markers"), PageTestHost.WaitBound);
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
    /// Typing into the field narrows the list, with the clear button as the only button, to the goods whose English or German
    /// name contains the trimmed text with letter case ignored, fallback names included.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="typed">The text typed</param>
    /// <param name="expected">The shown goods, joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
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

        Assert.AreSequenceEqual(PageTestHost.Expect(UiTexts.For(language).ClearSearch), [.. page.FindAll("button").Select(button => button.GetAttribute("aria-label") ?? string.Empty)], "The clear button should be the only button of the search");
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The search should not navigate or reload");
    }

    /// <summary>
    /// With more than 500 goods to list, 500 show and the line of the count follows the list.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The line of E9</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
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
    [TestCategory("AC1")]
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
        Assert.IsTrue(page.Find("h2").ClassList.Contains("censio-icon-label"), "The result heading should use the shared style of an icon before text");
        Assert.MatchesRegex(@"\.censio-icon-label\s*\{\s*display:\s*flex;\s*align-items:\s*center;\s*gap:\s*8px;\s*\}", RepositoryDocument.Read("src/Censio.Server/wwwroot/css/censio.css"), "The shared style should centre the icon with the text, 8 pixels apart");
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
    [TestCategory("AC3")]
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
    [TestCategory("AC5")]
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
    [TestCategory("AC9")]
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
    [TestCategory("AC11")]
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
    /// Clearing the field by its button shows what an empty field shows: all goods, or the result when a good is addressed.
    /// </summary>
    /// <param name="good">The good segment of the address, or <see langword="null" /> for the list</param>
    /// <param name="expected">The goods or result rows shown after the field is cleared, joined by <c>;</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(null, "Clay;Wood", DisplayName = "List")]
    [DataRow(WoodText, "Alpha|1.00|1.00|+1.00|1;Sum|1.00|1.00|+1.00|1", DisplayName = "Result")]
    public async Task GoodsSearchClearShowsListOrResult(string? good, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, good);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(FieldSelector), "The page should show the field"), PageTestHost.WaitBound);
        await TypeAsync(page, clock, "LEH");
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Clay"), ListNames(page), "The typed text should narrow the list first"), PageTestHost.WaitBound);

        // Act
        await page.Find(ClearSelector).ClickAsync(new MouseEventArgs());

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(expected, Shown(page), "Clearing the field should show all goods, or the result of the addressed good"), PageTestHost.WaitBound);

        Assert.AreEqual(string.Empty, FieldText(page), "The field should be empty");
    }

    /// <summary>
    /// Using the clear button before a typed text took effect empties the field, and the typed text never takes effect, also
    /// when the input loses the focus before the click, as a mouse press does.
    /// </summary>
    /// <param name="blur">Whether the input loses the focus before the click</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(false, DisplayName = "Without a blur")]
    [DataRow(true, DisplayName = "After a blur")]
    public async Task GoodsSearchClearDropsPendingText(bool blur)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await WaitForListAsync(page, 2);
        await InputPendingAsync(page, clock, "zzz");
        await BlurFieldAsync(page, blur);

        // Act
        await page.Find(ClearSelector).ClickAsync(new MouseEventArgs());

        // Assert
        await PassDebounceAsync(page, clock);

        Assert.AreSequenceEqual(PageTestHost.Expect("Clay", "Wood"), ListNames(page), "The list should show all goods once the delay has passed");
        Assert.AreEqual(string.Empty, FieldText(page), "The field should be empty");
    }

    /// <summary>
    /// A field holding only white space shows what an empty one shows, with and without a good addressed, and offers the
    /// clear button.
    /// </summary>
    /// <param name="good">The good segment of the address, or <see langword="null" /> for the list</param>
    /// <param name="expected">The shown goods or result rows, joined by <c>;</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(null, "Clay;Wood", DisplayName = "List")]
    [DataRow(WoodText, "Alpha|1.00|1.00|+1.00|1;Sum|1.00|1.00|+1.00|1", DisplayName = "Result")]
    public async Task GoodsSearchBlankTextShowsListOrResult(string? good, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, good);

        await page.WaitForAssertionAsync(() => Assert.AreEqual(expected, Shown(page), "The page should show its figures first"), PageTestHost.WaitBound);

        // Act
        await TypeAsync(page, clock, "   ");

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(ClearSelector), "White space should offer the clear button"), PageTestHost.WaitBound);

        Assert.AreEqual(expected, Shown(page), "White space should show what an empty field shows");
    }

    /// <summary>
    /// Each good is one tile of one list: a single link to the good's result address that holds the icon, when there is one,
    /// and the shown name.
    /// </summary>
    /// <param name="withIcon">Whether the good has an icon</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(true, DisplayName = "With icon")]
    [DataRow(false, DisplayName = "Without icon")]
    public async Task GoodsSearchTileIsSingleLinkWithIconAndName(bool withIcon)
    {
        // Arrange
        var clock = CreateClock();
        var icon = withIcon ? IconReference(Wood) : null;

        await using var host = await CreateHostAsync(clock);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Wood, "Wood", "Holz", icon));
        await host.StoreIconAsync(IconReference(Wood));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f))));

        // Act
        var page = Render(host, UiLanguage.English, ProfileText, null);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll("ul.censio-tiles > li"), "The good should be the one item of the list of tiles"), PageTestHost.WaitBound);

        var item = page.Find("ul.censio-tiles > li");
        var link = page.Find(TileSelector);

        Assert.HasCount(1, page.FindAll("ul"), "The tiles should be the items of one list");
        Assert.AreEqual("A", string.Join('|', item.Children.Select(child => child.TagName)), "The whole tile should be a single link");
        Assert.AreEqual(PageAddress.GoodsResultLink(_profile, Wood), link.GetAttribute("href"), "The tile should link to the good's result address");
        Assert.IsTrue(link.ClassList.Contains("mud-paper"), "The tile should be a paper");
        Assert.AreEqual("Wood", link.QuerySelector("span.censio-tile-name")?.TextContent.Trim(), "The tile should show the good's name");
        Assert.AreEqual(withIcon ? $"/icons/{IconReference(Wood)}" : string.Empty, link.QuerySelector("img")?.GetAttribute("src") ?? string.Empty, "The tile should show the good's icon when there is one");
        Assert.AreEqual(withIcon ? "IMG|SPAN" : "SPAN", string.Join('|', link.Children.Select(child => child.TagName)), "A good without an icon should need no element for its place");
    }

    /// <summary>
    /// A mouse press on a tile drops a typed text that has not taken effect: the list stays as it was through the blur the
    /// press causes, and after the click the pressed good's result shows with an empty field and stays.
    /// </summary>
    /// <param name="applied">The text that took effect before, empty for none</param>
    /// <param name="shownGoods">The goods listed under the applied text, joined by <c>;</c></param>
    /// <param name="count">The count under the applied text</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow("", "Clay;Wood", "2 goods", DisplayName = "No applied text")]
    [DataRow("o", "Wood", "1 good", DisplayName = "Applied text")]
    public async Task GoodsSearchPressingTileDropsPendingText(string applied, string shownGoods, string count)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, null);
        var tile = $"{TileSelector}[href='{PageAddress.GoodsResultLink(_profile, Wood)}']";

        await WaitForListAsync(page, 2);
        await ApplyAsync(page, clock, applied);
        await page.WaitForAssertionAsync(() => Assert.AreEqual(shownGoods, Shown(page), "The applied text should filter the list first"), PageTestHost.WaitBound);
        await InputPendingAsync(page, clock, "lehm");

        // Act
        await page.Find(tile).MouseDownAsync(new MouseEventArgs());
        await page.Find(FieldSelector).BlurAsync(new FocusEventArgs());

        var listedAfterBlur = Shown(page);
        var countAfterBlur = page.Find(CountSelector).TextContent.Trim();
        var fieldAfterBlur = FieldText(page);

        await page.Find(tile).ClickAsync(new MouseEventArgs());
        page.Render(parameters => parameters.Add(search => search.Good, WoodText));

        // Assert
        await PassDebounceAsync(page, clock);

        Assert.AreEqual(shownGoods, listedAfterBlur, "The list should be unchanged after the press and the blur");
        Assert.AreEqual(count, countAfterBlur, "The count should be unchanged after the press and the blur");
        Assert.AreEqual(applied, fieldAfterBlur, "The field should hold the applied text after the press and the blur");
        Assert.AreEqual("Wood", page.Find("h2").TextContent.Trim(), "The result of the pressed good should show and stay");
        Assert.AreEqual(string.Empty, FieldText(page), "The field should be empty");
        Assert.IsEmpty(page.FindAll(ListSelector), "The typed text should never take effect");
    }

    /// <summary>
    /// Selecting a tile by a click without a press, as assistive technology sends it, drops a typed text that has not taken
    /// effect.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task GoodsSearchSelectingTileDropsPendingText()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await WaitForListAsync(page, 2);
        await InputPendingAsync(page, clock, "lehm");

        // Act
        await page.Find($"{TileSelector}[href='{PageAddress.GoodsResultLink(_profile, Wood)}']").ClickAsync(new MouseEventArgs());
        page.Render(parameters => parameters.Add(search => search.Good, WoodText));

        // Assert
        await PassDebounceAsync(page, clock);

        Assert.AreEqual("Wood", page.Find("h2").TextContent.Trim(), "The result of the selected good should show and stay");
        Assert.AreEqual(string.Empty, FieldText(page), "The field should be empty");
        Assert.IsEmpty(page.FindAll(ListSelector), "The typed text should never take effect");
    }

    /// <summary>
    /// Leaving the field makes a typed text take effect at once.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task GoodsSearchLeavingFieldAppliesText()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await WaitForListAsync(page, 2);
        await InputPendingAsync(page, clock, "lehm");

        // Act
        await page.Find(FieldSelector).BlurAsync(new FocusEventArgs());

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Clay"), ListNames(page), "The typed text should take effect without the clock being advanced"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A change of the good in the address drops a typed text that has not taken effect: the result of the new address stays.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task GoodsSearchAddressChangeDropsPendingText()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await WaitForListAsync(page, 2);
        await InputPendingAsync(page, clock, "lehm");

        // Act
        page.Render(parameters => parameters.Add(search => search.Good, WoodText));

        // Assert
        await PassDebounceAsync(page, clock);

        Assert.AreEqual("Wood", page.Find("h2").TextContent.Trim(), "The result of the new address should show and stay");
        Assert.AreEqual(string.Empty, FieldText(page), "The field should be empty");
        Assert.IsEmpty(page.FindAll(ListSelector), "The typed text should never take effect");
    }

    /// <summary>
    /// The count beside the field gives all matches, in both languages, singular and plural, and not only the shown tiles.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="goods">The number of goods of the latest tick</param>
    /// <param name="typed">The text typed, white space for none</param>
    /// <param name="expected">The expected count</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English, 2, " ", "2 goods")]
    [DataRow(UiLanguage.German, 2, " ", "2 Waren")]
    [DataRow(UiLanguage.English, 2, "good 2", "1 good")]
    [DataRow(UiLanguage.English, 501, " ", "501 goods")]
    [DataRow(UiLanguage.English, 501, "50", "7 goods")]
    public async Task GoodsSearchCountShowsMatches(UiLanguage language, int goods, string typed, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, [.. Enumerable.Range(1, goods).Select(guid => PageTestHost.Entry(guid, 1f, 1f, 1f, 1, 100f))])));

        var page = Render(host, language, ProfileText, null);

        await page.WaitForAssertionAsync(() => Assert.IsNotEmpty(page.FindAll(ListSelector), "The page should list the goods first"), PageTestHost.WaitBound);

        // Act
        await TypeAsync(page, clock, typed);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(expected, CountText(page), "The count should give all matching goods"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// No count stands beside the field without a tile: without a match, without goods and over a result.
    /// </summary>
    /// <param name="good">The good segment of the address, or <see langword="null" /> for the list</param>
    /// <param name="hasEntries">Whether the latest tick carries goods</param>
    /// <param name="typed">The text typed, white space for none</param>
    /// <param name="shown">A text the page shows in that state</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(null, true, "zzz", NoMatchText, DisplayName = "No match")]
    [DataRow(null, false, " ", NoGoodsText, DisplayName = "No goods")]
    [DataRow(WoodText, true, " ", Alpha, DisplayName = "Result")]
    public async Task GoodsSearchCountAbsentWithoutTiles(string? good, bool hasEntries, string typed, string shown)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(StateTick(hasEntries));

        var page = Render(host, UiLanguage.English, ProfileText, good);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(FieldSelector), "The page should show the field"), PageTestHost.WaitBound);

        // Act
        await TypeAsync(page, clock, typed);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(shown, PageTestHost.Text(page), "The page should show the state"), PageTestHost.WaitBound);

        Assert.HasCount(1, page.FindAll(SearchBlockSelector), "The page should show the search block");
        Assert.IsEmpty(page.FindAll(CountSelector), "No count should show without a tile");
    }

    /// <summary>
    /// The search block and the element below it each carry MudBlazor's spacing class.
    /// </summary>
    /// <param name="goods">The number of goods of the latest tick</param>
    /// <param name="typed">The text typed, white space for none</param>
    /// <param name="selector">The selector of the elements among which the one below the block is</param>
    /// <param name="text">The text of that element, or <see langword="null" /> for the only element of the selector</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    [DataRow(2, " ", "ul.censio-tiles", null, DisplayName = "List")]
    [DataRow(501, " ", "p", "Showing 500 of 501 goods.", DisplayName = "Line of the cap")]
    [DataRow(2, "zzz", "p", NoMatchText, DisplayName = "No match")]
    [DataRow(0, " ", "p", NoGoodsText, DisplayName = "No goods")]
    public async Task GoodsSearchListElementsCarrySpacingClass(int goods, string typed, string selector, string? text)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, [.. Enumerable.Range(1, goods).Select(guid => PageTestHost.Entry(guid, 1f, 1f, 1f, 1, 100f))])));

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(FieldSelector), "The page should show the field"), PageTestHost.WaitBound);

        // Act
        await TypeAsync(page, clock, typed);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, Matching(page, selector, text), "The element below the search block should show"), PageTestHost.WaitBound);

        Assert.IsTrue(page.Find(SearchBlockSelector).ClassList.Contains(SpacingClass), "The search block should carry the spacing class");
        Assert.IsTrue(Matching(page, selector, text)[0].ClassList.Contains(SpacingClass), "The element below the search block should carry the spacing class");
    }

    /// <summary>
    /// One change of the trimmed text causes one match, the one the list and the count share.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task GoodsSearchTextChangeMatchesOnce()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = host.Render<GoodsSearchProbe>(UiLanguage.English, parameters => parameters.Add(search => search.Profile, ProfileText));

        await page.WaitForAssertionAsync(() => Assert.HasCount(2, page.FindAll(ListSelector), "The page should list the goods first"), PageTestHost.WaitBound);

        var matches = page.Instance.Matches;

        // Act
        await TypeAsync(page, clock, "woo");

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("1 good", page.Find(CountSelector).TextContent.Trim(), "The count should follow the text"), PageTestHost.WaitBound);

        Assert.AreEqual(matches + 1, page.Instance.Matches, "One change of the text should cause one match");
    }

    /// <summary>
    /// One switch of the language causes one match.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task GoodsSearchLanguageSwitchMatchesOnce()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var layout = RenderInFrame(host);
        var page = layout.FindComponent<GoodsSearchProbe>();

        await page.WaitForAssertionAsync(() => Assert.AreEqual("2 goods", page.Find(CountSelector).TextContent.Trim(), "The page should count the goods first"), PageTestHost.WaitBound);

        var matches = page.Instance.Matches;

        // Act
        await layout.Find("button[aria-label='Language']").ClickAsync(new MouseEventArgs());
        await layout.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == "Deutsch").ClickAsync(new MouseEventArgs());

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("2 Waren", page.Find(CountSelector).TextContent.Trim(), "The count should follow the language"), PageTestHost.WaitBound);

        Assert.AreEqual(matches + 1, page.Instance.Matches, "One switch of the language should cause one match");
    }

    /// <summary>
    /// A switch of the theme and a further render match nothing.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task GoodsSearchThemeSwitchAndRenderMatchNothing()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var layout = RenderInFrame(host);
        var page = layout.FindComponent<GoodsSearchProbe>();

        await page.WaitForAssertionAsync(() => Assert.AreEqual("2 goods", page.Find(CountSelector).TextContent.Trim(), "The page should count the goods first"), PageTestHost.WaitBound);

        var matches = page.Instance.Matches;

        // Act
        await layout.Find("button[aria-label='Switch to the dark theme']").ClickAsync(new MouseEventArgs());
        page.Render();

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.HasCount(1, layout.FindAll("button[aria-label='Switch to the light theme']"), "The theme should have switched"), PageTestHost.WaitBound);

        Assert.AreEqual(matches, page.Instance.Matches, "A theme switch and a render should match nothing");
        Assert.AreEqual("2 goods", page.Find(CountSelector).TextContent.Trim(), "The count should stay");
    }

    /// <summary>
    /// A list of 500 goods is rendered completely as plain markup: each tile has at most four elements and none is a link
    /// component.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task GoodsSearchFullListRendersPlainTiles()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await host.StoreCatalogAsync([.. Enumerable.Range(1, 500).Select(guid => PageTestHost.GoodEntry(guid, $"Good {guid}", $"Ware {guid}", IconReference(1)))]);
        await host.StoreIconAsync(IconReference(1));
        await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha, [.. Enumerable.Range(1, 500).Select(guid => PageTestHost.Entry(guid, 1f, 1f, 1f, 1, 100f))])));

        // Act
        var page = Render(host, UiLanguage.English, ProfileText, null);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(500, page.FindAll("ul.censio-tiles > li"), "All 500 tiles should be rendered"), PageTestHost.WaitBound);

        var items = page.FindAll("ul.censio-tiles > li");

        Assert.IsEmpty(items.Where(item => item.QuerySelectorAll("*").Length + 1 > 4).ToList(), "A tile should have at most four elements: the item, the link, the icon and the name");
        Assert.IsEmpty(items.Where(item => item.QuerySelector("img") is null).ToList(), "Every tile should show its icon, so the bound covers the icon");
        Assert.IsEmpty(page.FindComponents<MudLink>(), "No tile should be a link component");
    }

    /// <summary>
    /// The status message holds the count with tiles, the no-match text without a match and nothing over a result or without
    /// goods, and it is there before and after the text is typed.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="good">The good segment of the address, or <see langword="null" /> for the list</param>
    /// <param name="hasEntries">Whether the latest tick carries goods</param>
    /// <param name="typed">The text typed, white space for none</param>
    /// <param name="expected">The expected text of the status message</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    [DataRow(UiLanguage.English, null, true, "woo", "1 good", DisplayName = "Count, English")]
    [DataRow(UiLanguage.German, null, true, "hol", "1 Ware", DisplayName = "Count, German")]
    [DataRow(UiLanguage.English, null, true, "zzz", NoMatchText, DisplayName = "No match, English")]
    [DataRow(UiLanguage.German, null, true, "zzz", "Keine Ware passt zur Suche.", DisplayName = "No match, German")]
    [DataRow(UiLanguage.English, WoodText, true, " ", "", DisplayName = "Result")]
    [DataRow(UiLanguage.English, null, false, " ", "", DisplayName = "No goods")]
    public async Task GoodsSearchStatusHoldsCountOrNoMatchText(UiLanguage language, string? good, bool hasEntries, string typed, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(StateTick(hasEntries));

        var page = Render(host, language, ProfileText, good);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll(StatusSelector), "The status message should be there before typing"), PageTestHost.WaitBound);

        // Act
        await TypeAsync(page, clock, typed);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(expected, page.Find(StatusSelector).TextContent.Trim(), "The status message should hold the count, the no-match text or nothing"), PageTestHost.WaitBound);

        Assert.HasCount(1, page.FindAll("[role='status']"), "The page should have one status message");
        Assert.IsTrue(page.Find(StatusSelector).ClassList.Contains("censio-visually-hidden"), "The status message should be hidden from sight only");
        Assert.IsNull(page.Find(StatusSelector).GetAttribute("aria-hidden"), "The status message should reach assistive technology");
    }

    /// <summary>
    /// The visible count and the visible no-match text are hidden from assistive technology, which hears them in the status
    /// message.
    /// </summary>
    /// <param name="typed">The text typed, white space for none</param>
    /// <param name="selector">The selector of the elements among which the visible one is</param>
    /// <param name="text">The text of the visible element</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    [DataRow(" ", CountSelector, "2 goods", DisplayName = "Count")]
    [DataRow("zzz", "p", NoMatchText, DisplayName = "No match")]
    public async Task GoodsSearchVisibleCountAndNoMatchHiddenFromAssistiveTechnology(string typed, string selector, string text)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreGoodsCatalogAsync(host);
        await host.StoreTicksAsync(WoodAndClayTick(_profile, 0));

        var page = Render(host, UiLanguage.English, ProfileText, null);

        await WaitForListAsync(page, 2);

        // Act
        await TypeAsync(page, clock, typed);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, Matching(page, selector, text), "The visible text should show"), PageTestHost.WaitBound);

        Assert.AreEqual("true", Matching(page, selector, text)[0].GetAttribute("aria-hidden"), "The visible text should be hidden from assistive technology");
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
    /// Describes the delta cell of the first island row of a result as the delta, its colour and the marker, empty for none.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The description, empty while there is no row</returns>
    private static string DescribeDeficit(IRenderedComponent<GoodsSearch> page)
    {
        var rows = page.FindAll(RowSelector);

        return rows.Count > 0 ? DescribeDeltaOf(rows[0]) : string.Empty;
    }

    /// <summary>
    /// Describes the delta cell of a body row as the delta, its colour and the marker, empty for none.
    /// </summary>
    /// <param name="row">The row</param>
    /// <returns>The description</returns>
    private static string DescribeDeltaOf(IElement row)
    {
        var cell = row.QuerySelectorAll("td")[DeltaCell];

        return $"{cell.QuerySelector("span")?.TextContent.Trim()}|{PageTestHost.Colour(cell)}|{cell.QuerySelector("span + div.censio-covered")?.TextContent.Trim()}";
    }

    /// <summary>
    /// Creates the tick of a state of the list: with <c>Wood</c> and <c>Clay</c>, or with an island without goods.
    /// </summary>
    /// <param name="hasEntries">Whether the island carries goods</param>
    /// <returns>The tick</returns>
    private static ContractTick StateTick(bool hasEntries)
    {
        return hasEntries ? WoodAndClayTick(_profile, 0) : PageTestHost.Tick(_profile, 0, PageTestHost.Island(Session, 1, Alpha));
    }

    /// <summary>
    /// Gives the elements of a selector whose trimmed text is a text.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="selector">The selector</param>
    /// <param name="text">The text, or <see langword="null" /> for every element of the selector</param>
    /// <returns>The elements</returns>
    private static List<IElement> Matching(IRenderedComponent<GoodsSearch> page, string selector, string? text)
    {
        return [.. page.FindAll(selector).Where(element => text is null || Normalize(element.TextContent) == text)];
    }

    /// <summary>
    /// Gives the text of the visible count, empty when there is none.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The text</returns>
    private static string CountText(IRenderedComponent<GoodsSearch> page)
    {
        return string.Join('|', page.FindAll(CountSelector).Select(count => Normalize(count.TextContent)));
    }

    /// <summary>
    /// Takes the focus from the search field when asked to.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="blur">Whether to take the focus</param>
    /// <returns>A task that completes when the field has been handled</returns>
    private static Task BlurFieldAsync(IRenderedComponent<GoodsSearch> page, bool blur)
    {
        return blur ? page.Find(FieldSelector).BlurAsync(new FocusEventArgs()) : Task.CompletedTask;
    }

    /// <summary>
    /// Renders the goods search of the test profile as the body of the frame, in the light theme and English.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>The rendered frame</returns>
    private static IRenderedComponent<MainLayout> RenderInFrame(PageTestHost host)
    {
        return host.Context.Render<MainLayout>(parameters => parameters.AddCascadingValue(UiTheme.Light)
                                                                       .AddCascadingValue(UiLanguage.English)
                                                                       .Add(frame => frame.Body, RenderProbeBody));
    }

    /// <summary>
    /// Renders the goods search probe of the test profile.
    /// </summary>
    /// <param name="builder">The render tree builder</param>
    private static void RenderProbeBody(RenderTreeBuilder builder)
    {
        builder.OpenComponent<GoodsSearchProbe>(0);
        builder.AddComponentParameter(1, nameof(GoodsSearch.Profile), ProfileText);
        builder.CloseComponent();
    }

    /// <summary>
    /// Renders an address of the goods search over a stored state, stores a tick of another profile, with a set of trade
    /// routes of the shown profile before it when asked to, and then a catalog, and checks that only the catalog reads.
    /// </summary>
    /// <param name="good">The good segment of the address, or <see langword="null" /> for the list</param>
    /// <param name="shown">The shown goods or result rows, joined by <c>;</c></param>
    /// <param name="storesRoutes">Whether a set of trade routes is stored</param>
    /// <returns>A task that represents the asynchronous check</returns>
    private async Task AssertNoticeLeavesPageAsync(string? good, string shown, bool storesRoutes)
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
        if (storesRoutes)
        {
            await StoreTradeRoutesAsync(host);
        }

        await host.StoreTicksAsync(PageTestHost.Tick(_otherProfile, 10, PageTestHost.Island(Session, 1, Beta, PageTestHost.Entry(Clay, 1f, 1f, 5f, 1, 100f))));
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Salt, "Salt", "Salz", null));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(2, source.Reads, "The catalog notice should cause one more read"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual([_profile, _profile], source.Reads.ToList(), "Only the first read and the catalog's should read, never for the trade routes or the other profile's tick");
        Assert.AreEqual(shown, Shown(page), "The shown goods or rows should stay unchanged");
    }

    /// <summary>
    /// Makes a text take effect, or nothing for an empty one.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="clock">The clock of the field</param>
    /// <param name="text">The text</param>
    /// <returns>A task that completes when the text has taken effect</returns>
    private Task ApplyAsync(IRenderedComponent<GoodsSearch> page, RecordingTimeProvider clock, string text)
    {
        return text.Length == 0 ? Task.CompletedTask : TypeAsync(page, clock, text);
    }

    /// <summary>
    /// Types a text into the search field and waits until the field's timer runs, without advancing the clock.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="page">The rendered page</param>
    /// <param name="clock">The clock of the field</param>
    /// <param name="text">The text, the field's whole value</param>
    /// <returns>A task that completes when the timer runs</returns>
    private async Task InputPendingAsync<TPage>(IRenderedComponent<TPage> page, RecordingTimeProvider clock, string text)
        where TPage : IComponent
    {
        var timers = clock.Delays.Count(delay => delay == _debounce);

        await page.Find(FieldSelector).InputAsync(new ChangeEventArgs
                                                  {
                                                      Value = text
                                                  });
        await clock.WaitForDelaysAsync(_debounce, timers + 1, TestContext.CancellationToken).WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
    }

    /// <summary>
    /// Advances the clock past the debounce interval and waits long enough that a text still pending would have taken effect.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="clock">The clock of the field</param>
    /// <returns>A task that completes after the wait</returns>
    private async Task PassDebounceAsync(IRenderedComponent<GoodsSearch> page, RecordingTimeProvider clock)
    {
        clock.Advance(_pastDebounce);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);
        await page.InvokeAsync(() => Task.CompletedTask);
    }

    /// <summary>
    /// Types a text into the search field and advances the clock past the debounce interval once the field's timer runs.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="page">The rendered page</param>
    /// <param name="clock">The clock of the field</param>
    /// <param name="text">The text, the field's whole value</param>
    /// <returns>A task that completes when the debounce interval has passed</returns>
    private async Task TypeAsync<TPage>(IRenderedComponent<TPage> page, RecordingTimeProvider clock, string text)
        where TPage : IComponent
    {
        await InputPendingAsync(page, clock, text);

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