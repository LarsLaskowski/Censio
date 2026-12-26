using System.Globalization;

using Bunit;
using Bunit.TestDoubles;

using Censio.Server.Components.Pages;

using Microsoft.Extensions.DependencyInjection;

using MudBlazor;

using static Censio.Server.Tests.RegionFilterPageScenarios;
using static Censio.Server.Tests.RegionFilterTestData;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the filters of the economics of a region, <see cref="RegionEconomics" />.
/// </summary>
[TestClass]
public sealed class RegionEconomicsFilterTests
{
    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RegionEconomicsFilterTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public RegionEconomicsFilterTests(TestContext testContext)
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
    /// A chosen island lists its rows only and leaves only it in the table of islands, with the same figures and line.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task RegionEconomicsFilterIslandShowsItsRows()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var (popovers, page) = await ShowThreeIslandsAsync<RegionEconomics>(host);

        var island = IslandRows(page).Single(row => row.StartsWith("Isle 2|", StringComparison.Ordinal));
        var lines = Lines(page, "Region total");

        // Act
        await PageTestHost.ChooseFilterAsync(page, popovers, IslandInput, "Isle 2");

        // Assert
        await WaitForRowsAsync(page, "Good 1@Isle 2", "Good 3@Isle 2");
        Assert.AreSequenceEqual(PageTestHost.Expect(island), [.. IslandRows(page)], "The table of islands should show only the chosen island, unchanged");
        Assert.AreSequenceEqual(lines, [.. Lines(page, "Region total")], "The line of the region should stay");
    }

    /// <summary>
    /// The line of the row limit counts the matching rows.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionEconomicsFilterCutLineCountsMatches()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var (popovers, page) = await ShowManyRowsAsync<RegionEconomics>(host);

        // Act
        await PageTestHost.ChooseFilterAsync(page, popovers, IslandInput, "Isle 1");

        // Assert
        await WaitForParagraphAsync(page, "Showing 500 of 501 rows.");
    }

    /// <summary>
    /// The filters apply to the figures of a new tick, a new catalog and another language, and the chosen values take their new
    /// names.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task RegionEconomicsFilterStaysAcrossTickCatalogAndLanguage()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var (layout, page) = await ShowFilteredInFrameAsync<RegionEconomics>(host);

        // Act
        await StoreAsync(host, 10, Island(1, Entry(Wood, profit: -20), Entry(Clay)), Island(2, Entry(Wood)));
        await StoreGoodsAsync(host, "Oak", "Eiche");
        await PageTestHost.SwitchToGermanAsync(layout);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Eiche entfernen", "Isle 1 entfernen"), [.. PageTestHost.ChosenButtons(page)], "The chosen values should carry their new names"), PageTestHost.WaitBound);
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect($"Eiche@Isle 1|{PageFormat.Number(-20, UiLanguage.German)}"), [.. PageTestHost.TableRows(page, true).Select(cells => $"{cells[1]}@{cells[2]}|{cells[5]}")], "The filters should apply to the new figures"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A chosen good stays chosen over a tick without values for the region and applies again with the next values.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task RegionEconomicsFilterStaysAcrossTickWithoutValues()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var (popovers, page) = await ShowThreeIslandsAsync<RegionEconomics>(host);
        await PageTestHost.ChooseFilterAsync(page, popovers, GoodInput, "Good 1");
        await WaitForRowsAsync(page, "Good 1@Isle 1", "Good 1@Isle 2");

        // Act
        await StoreAsync(host, 10, Island(1), Island(2), Island(3));
        await page.WaitForAssertionAsync(() => Assert.Contains("No values for this region in the latest tick.", PageTestHost.Text(page), "The text should replace the tables"), PageTestHost.WaitBound);

        var fieldsWithoutValues = page.FindAll($"#{GoodInput}, #{IslandInput}").Count;

        await StoreAsync(host, 20, ThreeIslands());

        // Assert
        await WaitForRowsAsync(page, "Good 1@Isle 1", "Good 1@Isle 2");
        Assert.AreEqual(0, fieldsWithoutValues, "No field should be shown without values");
        Assert.AreSequenceEqual(PageTestHost.Expect("Remove Good 1"), [.. PageTestHost.ChosenButtons(page)], "The good should still be chosen");
    }

    /// <summary>
    /// Without a matching row the page shows the text in place of the table of goods and keeps the line, the chosen islands and
    /// the fields.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task RegionEconomicsFilterWithoutMatchKeepsIslands()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var (popovers, page) = await ShowThreeIslandsAsync<RegionEconomics>(host);

        var island = IslandRows(page).Single(row => row.StartsWith("Isle 3|", StringComparison.Ordinal));
        var lines = Lines(page, "Region total");

        await PageTestHost.ChooseFilterAsync(page, popovers, IslandInput, "Isle 3");

        // Act
        await PageTestHost.ChooseFilterAsync(page, popovers, GoodInput, "Good 1");

        // Assert
        await AssertNoMatchKeepsIslandAsync(page, island, lines, "Region total");
    }

    /// <summary>
    /// Opening the page of another region clears every filter and typed text.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC13")]
    public async Task RegionEconomicsFilterOtherRegionClears()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(TestContext.CancellationToken, clock);

        await StoreAsync(host, 0, [.. ThreeIslands(), PageTestHost.Island(OtherSession, 1, "Far", Entry(1), Entry(2))]);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionEconomics>(host);

        await WaitForRowsAsync(page, AllThreeIslandRows());
        await PageTestHost.ChooseFilterAsync(page, popovers, GoodInput, "Good 1");
        await WaitForRowsAsync(page, "Good 1@Isle 1", "Good 1@Isle 2");
        await PageTestHost.TypeFilterAsync(page, clock, IslandInput, "Isle", TestContext.CancellationToken);

        // Act
        page.Render(parameters => parameters.Add(economics => economics.Session, OtherSession.ToString(CultureInfo.InvariantCulture)));

        // Assert
        await WaitForRowsAsync(page, "Good 1@Far", "Good 2@Far");
        AssertCleared(page);
    }

    /// <summary>
    /// Opening the page of another profile clears every filter and typed text.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC13")]
    public async Task RegionEconomicsFilterOtherProfileClears()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(TestContext.CancellationToken, clock);

        await StoreAsync(host, 0, ThreeIslands());
        await host.StoreTicksAsync(PageTestHost.Tick(OtherProfile, 1, Island(1, Entry(1), Entry(2))));

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionEconomics>(host);

        await WaitForRowsAsync(page, AllThreeIslandRows());
        await PageTestHost.ChooseFilterAsync(page, popovers, GoodInput, "Good 1");
        await WaitForRowsAsync(page, "Good 1@Isle 1", "Good 1@Isle 2");
        await PageTestHost.TypeFilterAsync(page, clock, IslandInput, "Isle", TestContext.CancellationToken);

        // Act
        page.Render(parameters => parameters.Add(economics => economics.Profile, OtherProfile.ToString()));

        // Assert
        await WaitForRowsAsync(page, "Good 1@Isle 1", "Good 2@Isle 1");
        AssertCleared(page);
    }

    /// <summary>
    /// Choosing a filter leaves the address unchanged.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC13")]
    public async Task RegionEconomicsFilterLeavesAddress()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        await StoreAsync(host, 0, ThreeIslands());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionEconomics>(host);
        var navigation = host.Context.Services.GetRequiredService<BunitNavigationManager>();

        await WaitForRowsAsync(page, AllThreeIslandRows());

        var address = navigation.Uri;

        // Act
        await PageTestHost.ChooseFilterAsync(page, popovers, GoodInput, "Good 1");

        // Assert
        await WaitForRowsAsync(page, "Good 1@Isle 1", "Good 1@Isle 2");
        Assert.AreEqual(address, navigation.Uri, "The address should stay as it was");
        Assert.IsEmpty(navigation.History, "No filter should navigate");
    }

    #endregion // Methods
}