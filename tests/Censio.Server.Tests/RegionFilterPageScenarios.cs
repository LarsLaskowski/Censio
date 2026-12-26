using System.Globalization;

using Bunit;

using Censio.Contracts;
using Censio.Pipe.Tests;
using Censio.Server.Components.Layout;
using Censio.Server.Components.Pages;
using Censio.Server.Data;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

using MudBlazor;

using static Censio.Server.Tests.RegionFilterTestData;

namespace Censio.Server.Tests;

/// <summary>
/// The profiles, hosts, ticks and renderings that the tests of the filters of the region pages share.
/// </summary>
internal static class RegionFilterPageScenarios
{
    #region Constants

    /// <summary>
    /// The session GUID of the region of the tests.
    /// </summary>
    public const int Session = 10;

    /// <summary>
    /// The session GUID of another region.
    /// </summary>
    public const int OtherSession = 20;

    /// <summary>
    /// The product GUID of the good <c>Wood</c> / <c>Holz</c>.
    /// </summary>
    public const int Wood = 1;

    /// <summary>
    /// The product GUID of the good <c>Clay</c> / <c>Lehm</c>.
    /// </summary>
    public const int Clay = 2;

    /// <summary>
    /// The ID of the good field's input.
    /// </summary>
    public const string GoodInput = "good-filter";

    /// <summary>
    /// The ID of the island field's input.
    /// </summary>
    public const string IslandInput = "island-filter";

    /// <summary>
    /// The text of no matching row in English.
    /// </summary>
    public const string NoMatchText = "No row matches the filters.";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The profile of the tests.
    /// </summary>
    public static readonly Guid Profile = new("11111111-1111-4111-8111-111111111111");

    /// <summary>
    /// Another profile.
    /// </summary>
    public static readonly Guid OtherProfile = new("22222222-2222-4222-8222-222222222222");

    #endregion // Fields

    #region Methods

    /// <summary>
    /// Creates the fake clock.
    /// </summary>
    /// <returns>The clock</returns>
    public static RecordingTimeProvider CreateClock()
    {
        return new RecordingTimeProvider(new DateTimeOffset(2026, 11, 13, 12, 0, 0, TimeSpan.Zero));
    }

    /// <summary>
    /// Creates a host that registers the clock.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token of the test</param>
    /// <param name="clock">The clock, or <see langword="null" /> for a new one</param>
    /// <param name="source">The fake source the page reader reads, or <see langword="null" /> for the state</param>
    /// <returns>The host</returns>
    public static Task<PageTestHost> CreateHostAsync(CancellationToken cancellationToken, RecordingTimeProvider? clock = null, FakeProfileStateSource? source = null)
    {
        var time = clock ?? CreateClock();

        return PageTestHost.CreateAsync(cancellationToken, source, configureServices: services => services.AddSingleton<TimeProvider>(time));
    }

    /// <summary>
    /// Creates three islands: goods 1 and 2 on the first, goods 1 and 3 on the second, good 2 on the third.
    /// </summary>
    /// <returns>The islands</returns>
    public static ContractTickIsland[] ThreeIslands()
    {
        return [Island(1, Entry(1), Entry(2)), Island(2, Entry(1), Entry(3)), Island(3, Entry(2))];
    }

    /// <summary>
    /// Creates two islands with 501 and 100 goods, so that both pages cut the rows.
    /// </summary>
    /// <returns>The islands</returns>
    public static ContractTickIsland[] ManyRows()
    {
        return [Island(1, Entries(1, 501)), Island(2, Entries(1000, 100, 0.5f, -100))];
    }

    /// <summary>
    /// Stores a tick of the profile of the tests.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="receiveSeconds">The receive time in seconds</param>
    /// <param name="islands">The islands</param>
    /// <returns>A task that completes when the tick is stored</returns>
    public static Task StoreAsync(PageTestHost host, long receiveSeconds, params ContractTickIsland[] islands)
    {
        return host.StoreTicksAsync(PageTestHost.Tick(Profile, receiveSeconds, islands));
    }

    /// <summary>
    /// Stores the catalog that names goods 1 and 2.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="english">The English name of good 1</param>
    /// <param name="german">The German name of good 1</param>
    /// <returns>A task that completes when the catalog is stored</returns>
    public static Task StoreGoodsAsync(PageTestHost host, string english = "Wood", string german = "Holz")
    {
        return host.StoreCatalogAsync(PageTestHost.GoodEntry(Wood, english, german, null), PageTestHost.GoodEntry(Clay, "Clay", "Lehm", null));
    }

    /// <summary>
    /// Creates the state of the profile of the tests with a tick of the islands.
    /// </summary>
    /// <param name="islands">The islands</param>
    /// <returns>The state</returns>
    public static StoredProfileState State(params ContractTickIsland[] islands)
    {
        var tick = PageTestHost.Tick(Profile, 0, islands);

        return new StoredProfileState
               {
                   Profile = new StoredProfile
                             {
                                 Id = Profile,
                                 Name = "Rome"
                             },
                   LatestTick = tick,
                   Islands = [
                                 .. islands.Select(island => new StoredIsland
                                                             {
                                                                 SessionGuid = island.SessionGuid,
                                                                 IslandId = island.IslandId,
                                                                 AreaIndex = island.AreaIndex,
                                                                 Name = island.Name
                                                             })
                             ],
                   LatestTradeRoutes = null
               };
    }

    /// <summary>
    /// Creates the result of a read that gives a state.
    /// </summary>
    /// <param name="state">The state</param>
    /// <returns>The result</returns>
    public static ProfileStateRead Read(StoredProfileState state)
    {
        return new ProfileStateRead
               {
                   State = state,
                   Failure = null
               };
    }

    /// <summary>
    /// Creates the result of a failed read.
    /// </summary>
    /// <returns>The result</returns>
    public static ProfileStateRead FailedRead()
    {
        return new ProfileStateRead
               {
                   State = null,
                   Failure = new SqliteException("test read failure", 1)
               };
    }

    /// <summary>
    /// Renders a region page of the profile of the tests.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <returns>The rendered page</returns>
    public static IRenderedComponent<TPage> Render<TPage>(PageTestHost host, UiLanguage language = UiLanguage.English)
        where TPage : RegionPageBase
    {
        return host.Render<TPage>(language,
                                  parameters => parameters.Add(page => page.Profile, Profile.ToString())
                                                          .Add(page => page.Session, Session.ToString(CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Renders a region page of the profile of the tests as the body of the frame, in English.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="host">The host</param>
    /// <returns>The rendered frame</returns>
    public static IRenderedComponent<MainLayout> RenderInFrame<TPage>(PageTestHost host)
        where TPage : RegionPageBase
    {
        return host.Context.Render<MainLayout>(parameters => parameters.AddCascadingValue(UiTheme.Light)
                                                                       .AddCascadingValue(UiLanguage.English)
                                                                       .Add(frame => frame.Body,
                                                                            builder =>
                                                                            {
                                                                                builder.OpenComponent<TPage>(0);
                                                                                builder.AddComponentParameter(1, nameof(RegionPageBase.Profile), Profile.ToString());
                                                                                builder.AddComponentParameter(2, nameof(RegionPageBase.Session), Session.ToString(CultureInfo.InvariantCulture));
                                                                                builder.CloseComponent();
                                                                            }));
    }

    /// <summary>
    /// Gives every row of the three islands, each as <c>good@island</c>.
    /// </summary>
    /// <returns>The rows</returns>
    public static string[] AllThreeIslandRows()
    {
        return ["Good 1@Isle 1", "Good 1@Isle 2", "Good 2@Isle 1", "Good 2@Isle 3", "Good 3@Isle 2"];
    }

    /// <summary>
    /// Stores the three islands, renders the page and waits for all its rows.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="host">The host</param>
    /// <returns>The component that holds the popovers and the page</returns>
    public static async Task<(IRenderedComponent<MudPopoverProvider> Popovers, IRenderedComponent<TPage> Page)> ShowThreeIslandsAsync<TPage>(PageTestHost host)
        where TPage : RegionPageBase
    {
        await StoreAsync(host, 0, ThreeIslands()).ConfigureAwait(false);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<TPage>(host);

        await WaitForRowsAsync(page, AllThreeIslandRows()).ConfigureAwait(false);

        return (popovers, page);
    }

    /// <summary>
    /// Renders the page in the frame with the catalog goods, chooses <c>Wood</c> on the first island and waits for its row.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="host">The host</param>
    /// <returns>The frame and the page</returns>
    public static async Task<(IRenderedComponent<MainLayout> Layout, IRenderedComponent<TPage> Page)> ShowFilteredInFrameAsync<TPage>(PageTestHost host)
        where TPage : RegionPageBase
    {
        await StoreGoodsAsync(host).ConfigureAwait(false);
        await StoreAsync(host, 0, Island(1, Entry(Wood), Entry(Clay)), Island(2, Entry(Wood))).ConfigureAwait(false);

        var layout = RenderInFrame<TPage>(host);
        var page = layout.FindComponent<TPage>();

        await WaitForRowsAsync(page, "Clay@Isle 1", "Wood@Isle 1", "Wood@Isle 2").ConfigureAwait(false);
        await PageTestHost.ChooseFilterAsync(page, layout, GoodInput, "Wood").ConfigureAwait(false);
        await PageTestHost.ChooseFilterAsync(page, layout, IslandInput, "Isle 1").ConfigureAwait(false);
        await WaitForRowsAsync(page, "Wood@Isle 1").ConfigureAwait(false);

        return (layout, page);
    }

    /// <summary>
    /// Waits until the table of goods lists exactly the rows, each as <c>good@island</c>, in any order.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="page">The page</param>
    /// <param name="rows">The rows, ordered ordinally</param>
    /// <returns>A task that completes when the rows are shown</returns>
    public static Task WaitForRowsAsync<TPage>(IRenderedComponent<TPage> page, params string[] rows)
        where TPage : RegionPageBase
    {
        return page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(rows, [.. PageTestHost.TableRows(page, true).Select(cells => $"{cells[1]}@{cells[2]}").Order(StringComparer.Ordinal)], "The table of goods should list the expected rows"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Gives the rows of the table of islands as their cells joined by <c>|</c>.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="page">The page</param>
    /// <returns>The rows</returns>
    public static List<string> IslandRows<TPage>(IRenderedComponent<TPage> page)
        where TPage : RegionPageBase
    {
        return [.. PageTestHost.TableRows(page, false).Select(cells => string.Join('|', cells))];
    }

    /// <summary>
    /// Gives the paragraphs of the page that start with a text.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="page">The page</param>
    /// <param name="start">The start</param>
    /// <returns>The paragraphs</returns>
    public static List<string> Lines<TPage>(IRenderedComponent<TPage> page, string start)
        where TPage : RegionPageBase
    {
        return [.. PageTestHost.ParagraphTexts(page).Where(text => text.StartsWith(start, StringComparison.Ordinal))];
    }

    /// <summary>
    /// Asserts that no value is chosen, no filter is set and the typed text of the island field is gone.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="page">The page</param>
    public static void AssertCleared<TPage>(IRenderedComponent<TPage> page)
        where TPage : RegionPageBase
    {
        Assert.IsEmpty(PageTestHost.ChosenButtons(page), "No value should stay chosen");
        Assert.IsEmpty(PageTestHost.ResetButtons(page), "No filter should be set");
        Assert.AreEqual(string.Empty, page.Find($"#{IslandInput}").GetAttribute("value") ?? string.Empty, "The typed text should be gone");
    }

    /// <summary>
    /// Waits until a paragraph of the page holds a text.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="page">The page</param>
    /// <param name="text">The text</param>
    /// <returns>A task that completes when the paragraph is shown</returns>
    public static Task WaitForParagraphAsync<TPage>(IRenderedComponent<TPage> page, string text)
        where TPage : RegionPageBase
    {
        return page.WaitForAssertionAsync(() => Assert.Contains(text, PageTestHost.ParagraphTexts(page), "The page should show the paragraph"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Stores the islands with many rows, renders the page and waits for the line of the cut unfiltered list.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="host">The host</param>
    /// <returns>The component that holds the popovers and the page</returns>
    public static async Task<(IRenderedComponent<MudPopoverProvider> Popovers, IRenderedComponent<TPage> Page)> ShowManyRowsAsync<TPage>(PageTestHost host)
        where TPage : RegionPageBase
    {
        await StoreAsync(host, 0, ManyRows()).ConfigureAwait(false);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render<TPage>(host);

        await WaitForParagraphAsync(page, "Showing 500 of 601 rows.").ConfigureAwait(false);

        return (popovers, page);
    }

    /// <summary>
    /// Asserts that the page shows the text of no match in place of the table of goods and keeps the chosen island, the line
    /// of the region and both fields.
    /// </summary>
    /// <typeparam name="TPage">The type of the page</typeparam>
    /// <param name="page">The page</param>
    /// <param name="island">The row of the chosen island without a filter</param>
    /// <param name="lines">The line of the region without a filter</param>
    /// <param name="start">The start of the line of the region</param>
    /// <returns>A task that completes when the assertions hold</returns>
    public static async Task AssertNoMatchKeepsIslandAsync<TPage>(IRenderedComponent<TPage> page, string island, List<string> lines, string start)
        where TPage : RegionPageBase
    {
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(NoMatchText), [.. page.FindAll("p[aria-hidden='true']").Select(element => element.TextContent.Trim())], "The text should stand hidden from assistive technology"), PageTestHost.WaitBound).ConfigureAwait(false);
        Assert.IsEmpty(PageTestHost.TableRows(page, true), "No table of goods should be shown");
        Assert.AreSequenceEqual(PageTestHost.Expect(island), [.. IslandRows(page)], "The chosen island should stay in the table of islands");
        Assert.AreSequenceEqual(lines, [.. Lines(page, start)], "The line of the region should stay");
        Assert.HasCount(2, page.FindAll($"#{GoodInput}, #{IslandInput}"), "Both fields should stay");
    }

    #endregion // Methods
}