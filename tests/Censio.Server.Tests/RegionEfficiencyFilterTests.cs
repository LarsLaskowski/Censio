using System.Globalization;
using System.Runtime.CompilerServices;

using Bunit;

using Censio.Contracts;
using Censio.Server.Components;
using Censio.Server.Components.Pages;

using Microsoft.AspNetCore.Components.Web;

using MudBlazor;

using static Censio.Server.Tests.RegionFilterPageScenarios;
using static Censio.Server.Tests.RegionFilterTestData;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the filters of the efficiency of a region, <see cref="RegionEfficiency" />.
/// </summary>
[TestClass]
public sealed class RegionEfficiencyFilterTests
{
    #region Constants

    /// <summary>
    /// The text of a failed read in English.
    /// </summary>
    private const string ReadFailedText = "The data cannot be read right now. Reload the page to try again.";

    #endregion // Constants

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RegionEfficiencyFilterTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public RegionEfficiencyFilterTests(TestContext testContext)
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
    public async Task RegionEfficiencyFilterIslandShowsItsRows()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var (popovers, page) = await ShowThreeIslandsAsync<RegionEfficiency>(host);

        var island = IslandRows(page).Single(row => row.StartsWith("Isle 2|", StringComparison.Ordinal));
        var lines = Lines(page, "Productivity of the region");

        // Act
        await PageTestHost.ChooseFilterAsync(page, popovers, IslandInput, "Isle 2");

        // Assert
        await WaitForRowsAsync(page, "Good 1@Isle 2", "Good 3@Isle 2");
        Assert.AreSequenceEqual(PageTestHost.Expect(island), [.. IslandRows(page)], "The table of islands should show only the chosen island, unchanged");
        Assert.AreSequenceEqual(lines, [.. Lines(page, "Productivity of the region")], "The line of the region should stay");
    }

    /// <summary>
    /// The line of the row limit counts the matching rows.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionEfficiencyFilterCutLineCountsMatches()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var (popovers, page) = await ShowManyRowsAsync<RegionEfficiency>(host);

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
    public async Task RegionEfficiencyFilterStaysAcrossTickCatalogAndLanguage()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var (layout, page) = await ShowFilteredInFrameAsync<RegionEfficiency>(host);

        // Act
        await StoreAsync(host, 10, Island(1, Entry(Wood, 1f, 2f), Entry(Clay)), Island(2, Entry(Wood)));
        await StoreGoodsAsync(host, "Oak", "Eiche");
        await PageTestHost.SwitchToGermanAsync(layout);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Eiche entfernen", "Isle 1 entfernen"), [.. PageTestHost.ChosenButtons(page)], "The chosen values should carry their new names"), PageTestHost.WaitBound);
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect($"Eiche@Isle 1|{PageFormat.Percent(100.0, UiLanguage.German)}"), [.. PageTestHost.TableRows(page, true).Select(cells => $"{cells[1]}@{cells[2]}|{cells[5]}")], "The filters should apply to the new figures"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A chosen island without entries in a new tick stays chosen, leaves no table of islands and applies again once it has
    /// rows.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task RegionEfficiencyFilterMissingIslandStaysChosen()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        await StoreAsync(host, 0, Island(1, Entry(1)), Island(2, Entry(2)));

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionEfficiency>(host);

        await WaitForRowsAsync(page, "Good 1@Isle 1", "Good 2@Isle 2");
        await PageTestHost.ChooseFilterAsync(page, popovers, IslandInput, "Isle 2");
        await WaitForRowsAsync(page, "Good 2@Isle 2");

        // Act
        await StoreAsync(host, 10, Island(1, Entry(1)), Island(2));
        await page.WaitForAssertionAsync(() => Assert.Contains(NoMatchText, PageTestHost.Text(page), "The missing island should still filter"), PageTestHost.WaitBound);

        var tablesWhileMissing = page.FindAll("table").Count;
        var chosenWhileMissing = PageTestHost.ChosenButtons(page);

        await StoreAsync(host, 20, Island(1, Entry(1)), Island(2, Entry(2)));

        // Assert
        await WaitForRowsAsync(page, "Good 2@Isle 2");
        Assert.AreEqual(0, tablesWhileMissing, "Neither table should be shown without the chosen island");
        Assert.AreSequenceEqual(PageTestHost.Expect("Remove Isle 2"), [.. chosenWhileMissing], "The island should stay chosen while missing");
    }

    /// <summary>
    /// Without a matching row the page shows the text in place of the table of goods and keeps the line, the chosen islands and
    /// the fields.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task RegionEfficiencyFilterWithoutMatchKeepsIslands()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var (popovers, page) = await ShowThreeIslandsAsync<RegionEfficiency>(host);

        var island = IslandRows(page).Single(row => row.StartsWith("Isle 3|", StringComparison.Ordinal));
        var lines = Lines(page, "Productivity of the region");

        await PageTestHost.ChooseFilterAsync(page, popovers, IslandInput, "Isle 3");

        // Act
        await PageTestHost.ChooseFilterAsync(page, popovers, GoodInput, "Good 1");

        // Assert
        await AssertNoMatchKeepsIslandAsync(page, island, lines, "Productivity of the region");
    }

    /// <summary>
    /// A page that shows a text instead of its tables has no filter fields.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task RegionEfficiencyFilterAbsentWithoutValues()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        await StoreAsync(host, 0, Island(1, Entry(1)));

        var page = Render<RegionEfficiency>(host);

        await WaitForRowsAsync(page, "Good 1@Isle 1");

        var fieldsBefore = page.FindAll($"#{GoodInput}, #{IslandInput}").Count;

        // Act
        await StoreAsync(host, 10, Island(1));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("No values for this region in the latest tick.", PageTestHost.Text(page), "The text should replace the tables"), PageTestHost.WaitBound);
        Assert.AreEqual(2, fieldsBefore, "The fields should be shown with values");
        Assert.IsEmpty(page.FindAll($"#{GoodInput}, #{IslandInput}"), "No field should be shown without values");
    }

    /// <summary>
    /// While a filter change waits for a read that blocks its thread, the page shows the choice and an empty field and keeps
    /// every part of the earlier result; the parts change together when the read is answered.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    public async Task RegionEfficiencyFilterBlockingReadShowsChoiceAndEarlierResult()
    {
        // Arrange
        var clock = CreateClock();
        using var source = new FakeProfileStateSource(true)
                           {
                               BlocksCaller = true
                           };
        var state = State(ManyRows());

        source.Hold(state);
        source.Store(Profile, Read(state));

        await using var host = await CreateHostAsync(TestContext.CancellationToken, clock, source);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionEfficiency>(host);

        await page.WaitForAssertionAsync(() => Assert.Contains("Showing 500 of 601 rows.", PageTestHost.ParagraphTexts(page), "The page should be shown"), PageTestHost.WaitBound);
        await PageTestHost.ChooseFilterAsync(page, popovers, IslandInput, "Isle 1");
        await page.WaitForAssertionAsync(() => Assert.AreEqual("501 of 601 rows", PageTestHost.FilterStatus(page), "The first choice should be answered"), PageTestHost.WaitBound);
        await PageTestHost.TypeFilterAsync(page, clock, GoodInput, "Good 1000", TestContext.CancellationToken);

        var option = await PageTestHost.FilterOptionAsync(popovers, "Good 1000");

        source.EvictOnCheck(Profile);

        Task? click = null;

        try
        {
            // Act
            click = Task.Run(() => option.ClickAsync(new MouseEventArgs()), TestContext.CancellationToken);

            await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Remove Good 1000", "Remove Isle 1"), [.. PageTestHost.ChosenButtons(page)], "The new choice should be shown while the read waits"), PageTestHost.WaitBound);
            await page.WaitForAssertionAsync(() => Assert.AreEqual(string.Empty, page.Find($"#{GoodInput}").GetAttribute("value") ?? string.Empty, "The field should be empty while the read waits"), PageTestHost.WaitBound);
            Assert.HasCount(500, PageTestHost.TableRows(page, true), "The rows of the earlier choice should stay");
            Assert.Contains("Showing 500 of 501 rows.", PageTestHost.ParagraphTexts(page), "The line of the earlier choice should stay");
            Assert.DoesNotContain(NoMatchText, PageTestHost.Text(page), "No text of no match should show for the earlier choice");
            Assert.AreEqual("501 of 601 rows", PageTestHost.FilterStatus(page), "The message of the earlier choice should stay");
        }
        finally
        {
            source.ReleaseReads();
        }

        await click.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await page.WaitForAssertionAsync(() => Assert.AreEqual(NoMatchText, PageTestHost.FilterStatus(page), "The message should follow the answered choice"), PageTestHost.WaitBound);
        Assert.Contains(NoMatchText, PageTestHost.ParagraphTexts(page), "The text of no match should follow the answered choice");
        Assert.IsEmpty(PageTestHost.TableRows(page, true), "The rows should follow the answered choice");
        Assert.IsEmpty(PageTestHost.ParagraphTexts(page).Where(text => text.StartsWith("Showing", StringComparison.Ordinal)).ToList(), "The cut line should follow the answered choice");
    }

    /// <summary>
    /// A second choice made while the read of the first blocks its thread is the one shown in the end.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    public async Task RegionEfficiencyFilterChangedDuringBlockingReadShowsLastChoice()
    {
        // Arrange
        using var source = new FakeProfileStateSource(true)
                           {
                               BlocksCaller = true
                           };
        var state = State(ThreeIslands());

        source.Hold(state);
        source.Store(Profile, Read(state));

        await using var host = await CreateHostAsync(TestContext.CancellationToken, source: source);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionEfficiency>(host);

        await WaitForRowsAsync(page, AllThreeIslandRows());
        await PageTestHost.OpenFilterAsync(page, GoodInput);

        var first = await PageTestHost.FilterOptionAsync(popovers, "Good 1");

        source.EvictOnCheck(Profile);

        var clicks = new List<Task>();

        try
        {
            clicks.Add(Task.Run(() => first.ClickAsync(new MouseEventArgs()), TestContext.CancellationToken));
            await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
            await PageTestHost.OpenFilterAsync(page, IslandInput);

            var second = await PageTestHost.FilterOptionAsync(popovers, "Isle 2");

            // Act
            clicks.Add(Task.Run(() => second.ClickAsync(new MouseEventArgs()), TestContext.CancellationToken));
            await page.WaitForAssertionAsync(() => Assert.HasCount(2, PageTestHost.ChosenButtons(page), "Both choices should be shown while the read waits"), PageTestHost.WaitBound);
        }
        finally
        {
            source.ReleaseReads();
        }

        // Assert
        await Task.WhenAll(clicks).WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await WaitForRowsAsync(page, "Good 1@Isle 2");
        Assert.AreEqual("1 of 5 rows", PageTestHost.FilterStatus(page), "The message should be that of the last choice");
    }

    /// <summary>
    /// A filter change whose read fails shows the reload text in place of tables and fields.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC17")]
    public async Task RegionEfficiencyFilterFailedReadShowsReloadText()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Hold(State(ThreeIslands()));

        await using var host = await CreateHostAsync(TestContext.CancellationToken, source: source);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionEfficiency>(host);

        await WaitForRowsAsync(page, AllThreeIslandRows());
        source.EvictOnCheck(Profile);
        source.Store(Profile, FailedRead());

        // Act
        await PageTestHost.ChooseFilterAsync(page, popovers, GoodInput, "Good 1");

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(ReadFailedText, PageTestHost.ParagraphTexts(page), "The reload text should be shown"), PageTestHost.WaitBound);
        Assert.IsEmpty(page.FindAll("table"), "No table should be shown");
        Assert.IsEmpty(page.FindAll($"#{GoodInput}, #{IslandInput}"), "No field should be shown");
    }

    /// <summary>
    /// A filter change reads the profile at most once, from the database only when the server does not hold it.
    /// </summary>
    /// <param name="isHeld">Whether the server holds the profile</param>
    /// <param name="expected">The number of further reads of the database</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC18")]
    [DataRow(false, 1)]
    [DataRow(true, 0)]
    public async Task RegionEfficiencyFilterChangeReadsOnce(bool isHeld, int expected)
    {
        // Arrange
        using var source = CreateSource(isHeld);

        await using var host = await CreateHostAsync(TestContext.CancellationToken, source: source);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionEfficiency>(host);

        await WaitForRowsAsync(page, AllThreeIslandRows());

        var reads = source.Reads.Count;

        // Act
        await PageTestHost.ChooseFilterAsync(page, popovers, IslandInput, "Isle 2");

        // Assert
        await WaitForRowsAsync(page, "Good 1@Isle 2", "Good 3@Isle 2");
        Assert.HasCount(reads + expected, source.Reads, "A filter change should read the profile at most once");
    }

    /// <summary>
    /// Typing into a filter field reads nothing.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC18")]
    public async Task RegionEfficiencyFilterTypingReadsNothing()
    {
        // Arrange
        var clock = CreateClock();
        using var source = CreateSource(false);

        await using var host = await CreateHostAsync(TestContext.CancellationToken, clock, source);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<RegionEfficiency>(host);

        await WaitForRowsAsync(page, AllThreeIslandRows());

        var reads = source.Reads.Count;

        // Act
        await PageTestHost.TypeFilterAsync(page, clock, IslandInput, "Isle 2", TestContext.CancellationToken);

        // Assert
        await popovers.WaitForAssertionAsync(() => Assert.HasCount(1, popovers.FindAll(PageTestHost.FilterOptionSelector), "The typed text should narrow the options"), PageTestHost.WaitBound);
        Assert.HasCount(reads, source.Reads, "Typing should read nothing");
    }

    /// <summary>
    /// Once a live update replaced the view, the options of the earlier view and their arranged copies are collected: an open
    /// page keeps the offered values of the shown view only (N4).
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC15")]
    public async Task RegionEfficiencyFilterAfterUpdateKeepsNoEarlierOptions()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var (popovers, page) = await ShowThreeIslandsAsync<RegionEfficiencyProbe>(host);

        await PageTestHost.ChooseFilterAsync(page, popovers, IslandInput, "Isle 1");
        await WaitForRowsAsync(page, "Good 1@Isle 1", "Good 2@Isle 1");

        var (options, arranged) = WeakShownOptions(page);

        // Act
        await StoreAsync(host, 10, Island(1, Entry(1)), Island(2, Entry(1)));
        await WaitForRowsAsync(page, "Good 1@Isle 1");

        // One more render of the same view, so that the renderer's previous render tree, which still holds the frames of the
        // earlier view, is replaced as well: only what the page itself keeps can hold the earlier options then
        page.Render();

        await WaitForRowsAsync(page, "Good 1@Isle 1");
#pragma warning disable S1215 // The test checks that the page leaves earlier options collectable, which only a collection shows
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
#pragma warning restore S1215

        // Assert
        Assert.IsFalse(options.IsAlive, "The page should keep no options of an earlier view (N4)");
        Assert.IsFalse(arranged.IsAlive, "The page should keep no arranged options of an earlier view (N4)");
    }

    /// <summary>
    /// Gives weak references to the options of the shown view and to the arranged goods of the good field, so that no local of
    /// the test keeps either alive.
    /// </summary>
    /// <param name="page">The page</param>
    /// <returns>The weak references</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Options, WeakReference Arranged) WeakShownOptions(IRenderedComponent<RegionEfficiencyProbe> page)
    {
        var options = page.Instance.ShownOptions;
        var arranged = page.FindComponent<RouteFilterField<int>>().Instance.Options;

        Assert.IsNotNull(options, "The page should show options, or the test would prove less");
        Assert.HasCount(3, arranged, "The good field should offer the goods, or the test would prove less");

        return (new WeakReference(options), new WeakReference(arranged));
    }

    /// <summary>
    /// Creates a source of the three islands, held or only stored.
    /// </summary>
    /// <param name="isHeld">Whether the profile is held</param>
    /// <returns>The source</returns>
    private static FakeProfileStateSource CreateSource(bool isHeld)
    {
        var source = new FakeProfileStateSource(false);
        var state = State(ThreeIslands());

        source.Store(Profile, Read(state));

        if (isHeld)
        {
            source.Hold(state);
        }

        return source;
    }

    #endregion // Methods
}