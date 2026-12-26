using System.Globalization;

using Bunit;

using Censio.Contracts;
using Censio.Server.Components.Pages;

using MudBlazor;

using static Censio.Server.Tests.RegionFilterPageScenarios;
using static Censio.Server.Tests.RegionFilterTestData;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the filters of the goods balance of a region, <see cref="RegionBalance" />.
/// </summary>
[TestClass]
public sealed class RegionBalanceFilterTests
{
    #region Constants

    /// <summary>
    /// The ID of the status field's input.
    /// </summary>
    private const string StatusInput = "status-filter";

    /// <summary>
    /// The text of no matching good in English.
    /// </summary>
    private const string NoMatchText = "No good matches the filters.";

    #endregion // Constants

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RegionBalanceFilterTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public RegionBalanceFilterTests(TestContext testContext)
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
    /// A chosen status lists exactly the goods with it, and the field offers the three statuses in order with their number of
    /// goods.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="status">The status to choose</param>
    /// <param name="options">The options of the status field, joined by <c>;</c></param>
    /// <param name="goods">The listed goods in order of their names, joined by <c>;</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, "Deficit", "Deficit2;Coverable1;Surplus1", "Good 1;Good 4")]
    [DataRow(UiLanguage.English, "Coverable", "Deficit2;Coverable1;Surplus1", "Good 2")]
    [DataRow(UiLanguage.German, "Überschuss", "Defizit2;Ausgleichbar1;Überschuss1", "Ware 3")]
    public async Task RegionBalanceFilterStatusListsGoods(UiLanguage language, string status, string options, string goods)
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        await StoreAsync(host, 0, StatusIslands());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionBalance>(host, language);

        await WaitForGoodsCountAsync(page, 4);
        await PageTestHost.OpenFilterAsync(page, StatusInput);
        await popovers.WaitForStateAsync(() => popovers.FindAll(PageTestHost.FilterOptionSelector).Count == 3, PageTestHost.WaitBound);

        var offered = string.Join(';', PageTestHost.FilterOptionTexts(popovers));

        // Act
        var option = await PageTestHost.FilterOptionAsync(popovers, status);

        await option.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(goods, ListedGoods(page), "Only the goods with the chosen status should be listed"), PageTestHost.WaitBound);
        Assert.AreEqual(options, offered, "The field should offer the three statuses in order with their number of goods");
    }

    /// <summary>
    /// The options of the goods field are the listed goods without a number.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task RegionBalanceFilterGoodOptionsShowNoCount()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        await StoreAsync(host, 0, StatusIslands());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionBalance>(host);

        await WaitForGoodsCountAsync(page, 4);

        // Act
        await PageTestHost.OpenFilterAsync(page, GoodInput);

        // Assert
        await popovers.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Good1", "Good2", "Good3", "Good4"), [.. PageTestHost.FilterOptionTexts(popovers)], "Each good should be offered without a number"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// The line of the row limit counts the matching goods.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionBalanceFilterCutLineCountsMatches()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        await StoreAsync(host, 0, Island(1, [.. Enumerable.Range(1, 520).Select(guid => Entry(guid, -1f)), .. Enumerable.Range(521, 30).Select(guid => Entry(guid))]));

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionBalance>(host);

        await page.WaitForAssertionAsync(() => Assert.Contains("Showing 500 of 550 goods.", PageTestHost.ParagraphTexts(page), "The unfiltered list should be cut"), PageTestHost.WaitBound);

        // Act
        await PageTestHost.ChooseFilterAsync(page, popovers, StatusInput, "Deficit");

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("Showing 500 of 520 goods.", PageTestHost.ParagraphTexts(page), "The line should count the matching goods"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// The filter applies to the figures of a new tick, a new catalog and another language, and the chosen value takes its new
    /// name.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task RegionBalanceFilterStaysAcrossTickCatalogAndLanguage()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        await StoreGoodsAsync(host);
        await StoreAsync(host, 0, Island(1, Entry(Wood, -1f), Entry(Clay, -1f)));

        var layout = RenderInFrame<RegionBalance>(host);
        var page = layout.FindComponent<RegionBalance>();

        await WaitForGoodsCountAsync(page, 2);
        await PageTestHost.ChooseFilterAsync(page, layout, GoodInput, "Wood");
        await WaitForGoodsCountAsync(page, 1);

        // Act
        await StoreAsync(host, 10, Island(1, Entry(Wood, -3f), Entry(Clay, -1f)));
        await StoreGoodsAsync(host, "Oak", "Eiche");
        await PageTestHost.SwitchToGermanAsync(layout);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Eiche entfernen"), [.. PageTestHost.ChosenButtons(page)], "The chosen good should carry its new name"), PageTestHost.WaitBound);
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect($"Eiche|{PageFormat.Delta(-3f, UiLanguage.German)}"), [.. PageTestHost.TableRows(page, true).Select(cells => $"{cells[1]}|{cells[4]}")], "The filter should apply to the new figures"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A chosen good that is even everywhere in a new tick stays chosen, matches nothing and applies again once it is listed.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task RegionBalanceFilterUnlistedGoodStaysChosen()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        await StoreAsync(host, 0, Island(1, Entry(1, -1f), Entry(2, -1f)));

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionBalance>(host);

        await WaitForGoodsCountAsync(page, 2);
        await PageTestHost.ChooseFilterAsync(page, popovers, GoodInput, "Good 1");
        await WaitForGoodsCountAsync(page, 1);

        // Act
        await StoreAsync(host, 10, Island(1, Entry(1, 0f), Entry(2, -1f)));
        await page.WaitForAssertionAsync(() => Assert.Contains(NoMatchText, PageTestHost.Text(page), "The unlisted good should still filter"), PageTestHost.WaitBound);

        var whileUnlisted = PageTestHost.ChosenButtons(page);

        await StoreAsync(host, 20, Island(1, Entry(1, -2f), Entry(2, -1f)));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Good 1", ListedGoods(page), "The filter should apply again"), PageTestHost.WaitBound);
        Assert.AreSequenceEqual(PageTestHost.Expect("Remove Good 1"), [.. whileUnlisted], "The good should stay chosen while unlisted");
    }

    /// <summary>
    /// Without a matching good the page shows the text in place of the table and keeps its filter fields.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="status">The status without goods</param>
    /// <param name="text">The text of no match</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    [DataRow(UiLanguage.English, "Surplus", NoMatchText)]
    [DataRow(UiLanguage.German, "Überschuss", "Keine Ware passt zu den Filtern.")]
    public async Task RegionBalanceFilterWithoutMatchShowsText(UiLanguage language, string status, string text)
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        await StoreAsync(host, 0, Island(1, Entry(1, -1f)));

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionBalance>(host, language);

        await WaitForGoodsCountAsync(page, 1);

        // Act
        await PageTestHost.ChooseFilterAsync(page, popovers, StatusInput, status);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(text), [.. page.FindAll("p[aria-hidden='true']").Select(element => element.TextContent.Trim())], "The text should stand hidden from assistive technology"), PageTestHost.WaitBound);
        Assert.IsEmpty(page.FindAll("table"), "No table should stand beside the text");
        Assert.HasCount(1, page.FindAll($"#{StatusInput}"), "The status field should stay");
        Assert.HasCount(1, page.FindAll($"#{GoodInput}"), "The goods field should stay");
    }

    /// <summary>
    /// A page that shows its text for a region without deficits or surpluses has no filter fields.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task RegionBalanceFilterAbsentWithoutListedGoods()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        await StoreAsync(host, 0, Island(1, Entry(1, -1f)));

        var page = Render<RegionBalance>(host);

        await WaitForGoodsCountAsync(page, 1);

        var fieldsBefore = page.FindAll($"#{StatusInput}, #{GoodInput}").Count;

        // Act
        await StoreAsync(host, 10, Island(1, Entry(1, 0f)));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("No deficits or surpluses in this region.", PageTestHost.Text(page), "The text should replace the table"), PageTestHost.WaitBound);
        Assert.AreEqual(2, fieldsBefore, "The fields should be shown with listed goods");
        Assert.IsEmpty(page.FindAll($"#{StatusInput}, #{GoodInput}"), "No field should be shown without listed goods");
    }

    /// <summary>
    /// The status message gives the listed of all goods only while a filter is set.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="status">The status to choose</param>
    /// <param name="expected">The text of the status message</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC14")]
    [DataRow(UiLanguage.English, "Deficit", "2 of 4 goods")]
    [DataRow(UiLanguage.German, "Defizit", "2 von 4 Waren")]
    public async Task RegionBalanceFilterStatusMessageOnlyWhileSet(UiLanguage language, string status, string expected)
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        await StoreAsync(host, 0, StatusIslands());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionBalance>(host, language);

        await WaitForGoodsCountAsync(page, 4);

        var initial = PageTestHost.FilterStatus(page);

        // Act
        await PageTestHost.ChooseFilterAsync(page, popovers, StatusInput, status);
        await page.WaitForAssertionAsync(() => Assert.AreEqual(expected, PageTestHost.FilterStatus(page), "The message should count the listed goods"), PageTestHost.WaitBound);
        await PageTestHost.ResetButtons(page).Single().ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(string.Empty, PageTestHost.FilterStatus(page), "The message should be empty without a filter"), PageTestHost.WaitBound);
        Assert.AreEqual(string.Empty, initial, "The message should be empty before a filter");
    }

    /// <summary>
    /// Creates two islands whose goods 1 and 4 are in deficit, good 2 coverable, good 3 in surplus and good 5 even.
    /// </summary>
    /// <returns>The islands</returns>
    private static ContractTickIsland[] StatusIslands()
    {
        return [Island(1, Entry(1, -1f), Entry(2, -1f), Entry(3), Entry(4, -3f), Entry(5, 0f)), Island(2, Entry(2, 2f))];
    }

    /// <summary>
    /// Gives the listed goods of the table in order of their names, joined by <c>;</c>.
    /// </summary>
    /// <param name="page">The page</param>
    /// <returns>The goods</returns>
    private static string ListedGoods(IRenderedComponent<RegionBalance> page)
    {
        return string.Join(';', PageTestHost.TableRows(page, true).Select(cells => cells[1]).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Waits until the table lists a number of goods.
    /// </summary>
    /// <param name="page">The page</param>
    /// <param name="count">The number</param>
    /// <returns>A task that completes when the rows are shown</returns>
    private static Task WaitForGoodsCountAsync(IRenderedComponent<RegionBalance> page, int count)
    {
        return page.WaitForAssertionAsync(() => Assert.HasCount(count, PageTestHost.TableRows(page, true), string.Create(CultureInfo.InvariantCulture, $"The table should list {count} goods")), PageTestHost.WaitBound);
    }

    #endregion // Methods
}