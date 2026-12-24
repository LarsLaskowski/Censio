using System.Globalization;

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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using MudBlazor;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the filters of the trade routes page <see cref="TradeRoutes" />.
/// </summary>
[TestClass]
public sealed class TradeRoutesFilterTests
{
    #region Constants

    /// <summary>
    /// The session GUID of the islands.
    /// </summary>
    private const int Session = 3245;

    /// <summary>
    /// The product GUID of the good <c>Wood</c> / <c>Holz</c>.
    /// </summary>
    private const int Wood = 7;

    /// <summary>
    /// The product GUID of the good <c>Clay</c> / <c>Lehm</c>.
    /// </summary>
    private const int Clay = 9;

    /// <summary>
    /// The ID of the folder field's input.
    /// </summary>
    private const string FolderInput = "folder-filter";

    /// <summary>
    /// The ID of the station field's input.
    /// </summary>
    private const string StationInput = "station-filter";

    /// <summary>
    /// The ID of the good field's input.
    /// </summary>
    private const string GoodInput = "good-filter";

    /// <summary>
    /// The selector of the options of the open list.
    /// </summary>
    private const string OptionSelector = "[role='option']";

    /// <summary>
    /// The text of the reset button in English.
    /// </summary>
    private const string ResetText = "Reset filters";

    /// <summary>
    /// The text of no matching route in English.
    /// </summary>
    private const string NoMatchText = "No trade route matches the filters.";

    /// <summary>
    /// The text of an empty set in English.
    /// </summary>
    private const string EmptySetText = "No trade routes in the latest data.";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The delay after the last keystroke, after which a typed text takes effect.
    /// </summary>
    private static readonly TimeSpan _debounce = TimeSpan.FromMilliseconds(300);

    /// <summary>
    /// The receive time at second 0.
    /// </summary>
    private static readonly DateTimeOffset _baseReceiveTime = new(2026, 11, 13, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// The first profile of the tests.
    /// </summary>
    private static readonly Guid _firstProfile = new("11111111-1111-4111-8111-111111111111");

    /// <summary>
    /// The second profile of the tests.
    /// </summary>
    private static readonly Guid _secondProfile = new("22222222-2222-4222-8222-222222222222");

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TradeRoutesFilterTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public TradeRoutesFilterTests(TestContext testContext)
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
    /// A set without any good shows the folder and station fields, no goods field and no error.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task TradeRoutesWithoutGoodsShowsNoGoodsField()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, Route(1, "R1", "Albion", 0, Station(1)));

        // Act
        var page = Render(host, _firstProfile, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        Assert.HasCount(1, page.FindAll($"#{FolderInput}"), "The folder field should be shown");
        Assert.HasCount(1, page.FindAll($"#{StationInput}"), "The stations field should be shown");
        Assert.IsEmpty(page.FindAll($"#{GoodInput}"), "No goods field should be shown without a good");
    }

    /// <summary>
    /// A good chosen from an earlier set keeps the goods field, so that it can be removed, when the set holds no good.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task TradeRoutesChosenGoodKeepsGoodsField()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");
        await ChooseAsync(page, popovers, GoodInput, "Wood");

        // Act
        await StoreRoutesAsync(host, _firstProfile, 10, Route(1, "R1", "Albion", 0, Station(1)));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(NoMatchText, PageTestHost.Text(page), "The chosen good should still filter"), PageTestHost.WaitBound);

        Assert.HasCount(1, page.FindAll($"#{GoodInput}"), "The goods field should stay while a good is chosen");
        Assert.HasCount(1, page.FindAll("button[aria-label='Remove Wood']"), "The chosen good should be removable");
    }

    /// <summary>
    /// With a chosen good a listed route's cell holds every good of the route, not only the chosen one.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task TradeRoutesChosenGoodKeepsAllGoodsOfRoute()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");

        // Act
        await ChooseAsync(page, popovers, GoodInput, "Wood");

        // Assert
        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4");

        Assert.AreSequenceEqual(PageTestHost.Expect("Clay, Wood", "Wood", "Wood", "Wood"), [.. page.FindAll("tbody td:nth-child(8)").Select(cell => cell.TextContent.Trim())], "Each listed route should show all its goods");
    }

    /// <summary>
    /// The page drops the good links with the view they were built for, also when no table is rendered afterwards.
    /// </summary>
    /// <param name="unknownProfile">Whether the address changes to an unknown profile, or a new message arrives under a filter no route meets</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task TradeRoutesReleasesGoodLinksWithTheirView(bool unknownProfile)
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");
        await ChooseAsync(page, popovers, FolderInput, "Albion");

        var held = page.Instance.HeldLinks;

        Assert.IsNotNull(held, "The shown table should have held good links, or the test would prove less");

        // Act
        if (unknownProfile)
        {
            page.Render(parameters => parameters.Add(routes => routes.Profile, "3f2504e0-4f89-41d3-9a0c-0305e82c3301"));
        }
        else
        {
            await StoreRoutesAsync(host, _firstProfile, 10, Route(3, "R3", "Latium", 0, Station(1, Wood)));
        }

        // Assert
        await page.WaitForAssertionAsync(() => Assert.IsEmpty(page.FindAll("table"), "No table should be shown afterwards"), PageTestHost.WaitBound);
        await page.WaitForAssertionAsync(() => Assert.IsNull(page.Instance.HeldLinks, "The links should go with their view"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Choosing a filter renders the table again and keeps the good links of the shown view.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    public async Task TradeRoutesFilterChoiceKeepsGoodLinks()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");

        var held = page.Instance.HeldLinks;

        Assert.IsNotNull(held, "The shown table should have held good links, or the test would prove less");

        // Act
        await ChooseAsync(page, popovers, GoodInput, "Wood");

        // Assert
        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4");

        Assert.AreSame(held, page.Instance.HeldLinks, "The links should stay while the view and the language stay");
    }

    /// <summary>
    /// Filters of different fields combine with and, and the listed rows keep the cells, colours and relative order of the
    /// unfiltered table.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task TradeRoutesFiltersCombineAndKeepOrder()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");

        var unfiltered = DescribeRows(page).Where(row => row.StartsWith("R2|", StringComparison.Ordinal) || row.StartsWith("R1|", StringComparison.Ordinal)).ToList();

        // Act
        await ChooseAsync(page, popovers, FolderInput, "Albion");
        await ChooseAsync(page, popovers, StationInput, "Cinis");
        await ChooseAsync(page, popovers, GoodInput, "Wood");

        // Assert
        await WaitForRowsAsync(page, "R2", "R1");

        Assert.AreSequenceEqual(unfiltered, DescribeRows(page), "The listed rows should be those of the unfiltered table, in its order");
    }

    /// <summary>
    /// While a filter is set, the summary gives the listed of all routes and counts the problems of the listed ones only.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="figures">The texts of the figures, joined by <c>|</c></param>
    /// <param name="sentence">The hidden sentence</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    [DataRow(UiLanguage.English, "4 of 5|Trade routes|1|with problems or lost ships", "4 of 5 trade routes, 1 with problems or lost ships.")]
    [DataRow(UiLanguage.German, "4 von 5|Handelsrouten|1|mit Problemen oder verlorenen Schiffen", "4 von 5 Handelsrouten, 1 mit Problemen oder verlorenen Schiffen.")]
    public async Task TradeRoutesFilteredSummaryFollowsFilter(UiLanguage language, string figures, string sentence)
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, language);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");

        // Act
        await ChooseAsync(page, popovers, FolderInput, "Albion");

        // Assert
        await WaitForRowsAsync(page, "R2", "R1", "R4", "R5");

        Assert.AreEqual(figures, Figures(page), "The figures should count the listed routes against all");
        Assert.AreEqual(sentence, page.Find(".censio-route-summary .censio-visually-hidden").TextContent.Trim(), "The hidden sentence should name both numbers");
    }

    /// <summary>
    /// Without a filter the summary is the one of all routes and the table is the one of all routes rendered alone.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(UiLanguage.English)]
    [DataRow(UiLanguage.German)]
    public async Task TradeRoutesWithoutFilterRendersSummaryAndTableUnchanged(UiLanguage language)
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var read = await host.Context.Services.GetRequiredService<PageReader>().ReadAsync(_firstProfile, null, true, TestContext.CancellationToken);
        var routes = read.View!.TradeRoutes!.Routes;
        var summary = PageNames.TradeRoutesSummary(routes, language);
        var table = host.Context.Render<TradeRoutesTable>(parameters => parameters.Add(alone => alone.Routes, routes)
                                                                                  .Add(alone => alone.Addresses, new IslandAddresses(_firstProfile, null))
                                                                                  .Add(alone => alone.GoodLinks, new RouteGoodLinks(_firstProfile, read.View.TradeRoutes, language))
                                                                                  .Add(alone => alone.Language, language)
                                                                                  .Add(alone => alone.Texts, UiTexts.For(language)));

        // Act
        var page = Render(host, _firstProfile, language);

        // Assert
        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");

        Assert.AreEqual(summary.Sentence, page.Find(".censio-route-summary .censio-visually-hidden").TextContent.Trim(), "The hidden sentence should be the one of all routes");
        Assert.AreEqual($"{summary.RouteCount}|{summary.RouteLabel}|{summary.ProblemCount}|{summary.ProblemLabel}", Figures(page), "The figures should be those of all routes");
        Assert.HasCount(2, page.FindAll(".censio-route-summary .mud-error-text"), "The problem figure should keep its error colour");
        Assert.AreEqual(table.Find(".mud-simple-table").OuterHtml, page.Find(".mud-simple-table").OuterHtml, "The table should be the one of all routes rendered alone");
    }

    /// <summary>
    /// A filter result without a route shows its text in place of the table; the reset button clears every filter and typed
    /// text, restores the list and puts the focus into the folder field.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task TradeRoutesNoMatchShowsTextAndResetRestoresList()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");
        await ChooseAsync(page, popovers, FolderInput, "Latium");
        await ChooseAsync(page, popovers, StationInput, "Nilopolis");
        await TypeAsync(page, clock, StationInput, "Cin");

        var tables = page.FindAll(".mud-simple-table").Count;
        var message = string.Concat(page.FindAll("p[aria-hidden='true']").Select(element => element.TextContent.Trim()));
        var figures = Figures(page);

        // Act
        await ResetButtons(page).Single().ClickAsync(new MouseEventArgs());

        // Assert
        Assert.AreEqual(0, tables, "No table should be shown without a matching route");
        Assert.AreEqual(NoMatchText, message, "The text should stand in place of the table, hidden from assistive technology");
        Assert.AreEqual("0 of 5|Trade routes|0|with problems or lost ships", figures, "The summary should count no route");
        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");
        Assert.IsEmpty(ResetButtons(page), "The reset button should be gone without a filter");
        Assert.IsEmpty(page.FindAll("button[aria-label^='Remove ']"), "No value should stay chosen");
        Assert.AreEqual(string.Empty, page.Find($"#{StationInput}").GetAttribute("value") ?? string.Empty, "The typed text should be emptied");
        Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.focusField"], "The focus should be moved once");
        Assert.AreEqual(FolderInput, host.Context.JSInterop.Invocations["censio.focusField"][0].Arguments[0], "The focus should be moved to the folder field");
    }

    /// <summary>
    /// A newer set updates options, counts, rows and summary and keeps the filters.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC11")]
    public async Task TradeRoutesNewMessageUpdatesOptionsAndKeepsFilters()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");
        await ChooseAsync(page, popovers, FolderInput, "Albion");

        // Act
        await StoreRoutesAsync(host, _firstProfile, 10, [.. SampleRoutes(), Route(6, "R6", "Albion", 0, Station(2)), Route(7, "R7", "Gaul", 0, Station(1))]);

        // Assert
        await WaitForRowsAsync(page, "R2", "R1", "R4", "R5", "R6");
        Assert.AreEqual("5 of 7|Trade routes|1|with problems or lost ships", Figures(page), "The summary should follow the newer set");
        Assert.HasCount(1, page.FindAll("button[aria-label='Remove Albion']"), "The folder should stay chosen");

        await OpenAsync(page, popovers, FolderInput);

        Assert.AreSequenceEqual(PageTestHost.Expect("Albion5", "Gaul1", "Latium1"), OptionTexts(popovers), "The options and their counts should follow the newer set");
    }

    /// <summary>
    /// A chosen value the newer set lacks stays chosen, raises no error and applies again when it returns, also after a set
    /// without routes.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC11")]
    public async Task TradeRoutesVanishedValueStaysChosenAndAppliesAgain()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");
        await ChooseAsync(page, popovers, FolderInput, "Albion");

        // Act
        await StoreRoutesAsync(host, _firstProfile, 10, Route(3, "R3", "Latium", 0, Station(1)));
        await page.WaitForAssertionAsync(() => Assert.Contains(NoMatchText, PageTestHost.Text(page), "The vanished folder should still filter"), PageTestHost.WaitBound);

        var stillChosen = page.FindAll("button[aria-label='Remove Albion']").Count;

        await StoreRoutesAsync(host, _firstProfile, 20);
        await page.WaitForAssertionAsync(() => Assert.Contains(EmptySetText, PageTestHost.Text(page), "The empty set should show its text"), PageTestHost.WaitBound);

        var filterRows = page.FindAll(".censio-route-filters").Count;

        await StoreRoutesAsync(host, _firstProfile, 30, SampleRoutes());

        // Assert
        await WaitForRowsAsync(page, "R2", "R1", "R4", "R5");
        Assert.AreEqual(1, stillChosen, "The vanished folder should stay chosen and removable");
        Assert.AreEqual(0, filterRows, "A set without routes should show no filter row");
        Assert.HasCount(1, page.FindAll("button[aria-label='Remove Albion']"), "The folder should still be chosen");
    }

    /// <summary>
    /// The filters and typed texts are cleared when the page shows another profile, by another address or by following the
    /// newest profile.
    /// </summary>
    /// <param name="follows">Whether the page follows the newest profile</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task TradeRoutesOtherProfileClearsFilters(bool follows)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());
        await StoreRoutesAsync(host, _secondProfile, 1, Route(1, "Other", "Albion", 0, Station(1)), Route(2, "Third", "Latium", 0, Station(1)));

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = follows ? RenderNewest(host) : Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");
        await ChooseAsync(page, popovers, FolderInput, "Albion");
        await TypeAsync(page, clock, StationInput, "Cin");

        // Act
        if (follows)
        {
            await host.StoreTicksAsync(Tick(_secondProfile, 10));
        }
        else
        {
            await host.StoreTicksAsync(Tick(_secondProfile, 0));
            page.Render(parameters => parameters.Add(routes => routes.Profile, _secondProfile.ToString()));
        }

        // Assert
        await WaitForRowsAsync(page, "Other", "Third");
        Assert.IsEmpty(page.FindAll("button[aria-label^='Remove ']"), "No value should stay chosen");
        Assert.IsEmpty(ResetButtons(page), "No filter should be set");
        Assert.AreEqual(string.Empty, page.Find($"#{StationInput}").GetAttribute("value") ?? string.Empty, "The typed text should go with the profile");
    }

    /// <summary>
    /// Choosing values and typing changes no address.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    public async Task TradeRoutesFilterLeavesAddressUnchanged()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(clock);

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);
        var navigation = host.Context.Services.GetRequiredService<BunitNavigationManager>();

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");

        var address = navigation.Uri;

        // Act
        await ChooseAsync(page, popovers, FolderInput, "Albion");
        await ChooseAsync(page, popovers, StationInput, "Cinis");
        await ChooseAsync(page, popovers, GoodInput, "Wood");
        await TypeAsync(page, clock, StationInput, "Nilo");

        // Assert
        await WaitForRowsAsync(page, "R2", "R1");
        Assert.AreEqual(address, navigation.Uri, "The address should stay as it was");
        Assert.IsEmpty(navigation.History, "No filter should navigate");
    }

    /// <summary>
    /// No filter and no typed text reaches a log line at the levels of the server's settings.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    public async Task TradeRoutesFilterAndTypedTextAreNotLogged()
    {
        // Arrange
        var clock = CreateClock();
        var logs = new RecordingLoggerProvider();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken,
                                                              configureServices: services =>
                                                                                 {
                                                                                     services.AddSingleton<TimeProvider>(clock);
                                                                                     services.AddLogging(logging => logging.AddProvider(logs)
                                                                                                                           .SetMinimumLevel(LogLevel.Information)
                                                                                                                           .AddFilter("Microsoft.AspNetCore", LogLevel.Warning)
                                                                                                                           .AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning));
                                                                                 });

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Wood, "PrivateGoodQ", "PrivateGoodQ", null));
        await host.StoreTicksAsync(PageTestHost.Tick(_firstProfile, 0, PageTestHost.Island(Session, 1, "PrivateIsleQ", PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f))));
        await StoreRoutesAsync(host, _firstProfile, 1, Route(1, "R1", "PrivateFolderQ", 0, Station(1, Wood)));

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R1");

        // Act
        await ChooseAsync(page, popovers, FolderInput, "PrivateFolderQ");
        await ChooseAsync(page, popovers, StationInput, "PrivateIsleQ");
        await ChooseAsync(page, popovers, GoodInput, "PrivateGoodQ");
        await TypeAsync(page, clock, StationInput, "TypedTextQ");

        // Assert
        var lines = logs.Logger.Entries.Select(entry => $"{entry.Message} {entry.Exception}").ToList();

        Assert.IsEmpty(lines.Where(line => line.Contains("PrivateFolderQ", StringComparison.Ordinal)).ToList(), "No log line should carry a chosen folder");
        Assert.IsEmpty(lines.Where(line => line.Contains("PrivateIsleQ", StringComparison.Ordinal)).ToList(), "No log line should carry a chosen island");
        Assert.IsEmpty(lines.Where(line => line.Contains("PrivateGoodQ", StringComparison.Ordinal)).ToList(), "No log line should carry a chosen good");
        Assert.IsEmpty(lines.Where(line => line.Contains("TypedTextQ", StringComparison.Ordinal)).ToList(), "No log line should carry a typed text");
    }

    /// <summary>
    /// Folder, island and good names that look like markup show their characters in the chosen values and the table when
    /// filtered.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC14")]
    public async Task TradeRoutesMarkupNamesShownAsTextWhenFiltered()
    {
        // Arrange
        const string folder = "<i>Folder</i>";
        const string island = "<b>Isle</b>";
        const string good = "<u>Wood</u>";

        await using var host = await CreateHostAsync();

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Wood, good, good, null));
        await host.StoreTicksAsync(PageTestHost.Tick(_firstProfile, 0, PageTestHost.Island(Session, 1, island, PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f))));
        await StoreRoutesAsync(host, _firstProfile, 1, Route(1, "R1", folder, 0, Station(1, Wood)));

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R1");

        // Act
        await ChooseAsync(page, popovers, FolderInput, folder);
        await ChooseAsync(page, popovers, StationInput, island);
        await ChooseAsync(page, popovers, GoodInput, good);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(3, page.FindAll("button[aria-label^='Remove ']"), "Each chosen value should be shown"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect($"Remove {folder}", $"Remove {island}", $"Remove {good}"), [.. page.FindAll("button[aria-label^='Remove ']").Select(button => button.GetAttribute("aria-label") ?? string.Empty)], "The remove buttons should carry the names' characters");
        Assert.Contains(folder, page.Find("tbody").TextContent, "The folder should show its characters in the table");
        Assert.Contains(island, page.Find("tbody").TextContent, "The island should show its characters in the table");
        Assert.IsEmpty(page.FindAll("tbody b, tbody i, .censio-route-filters b, .censio-route-filters i, .censio-route-filters u"), "No name should be rendered as markup");
    }

    /// <summary>
    /// A switch of the language changes the texts of the filters at once and keeps them.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC15")]
    public async Task TradeRoutesLanguageSwitchKeepsFilters()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());

        var layout = RenderInFrame(host);
        var page = layout.FindComponent<TradeRoutesProbe>();

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");
        await ChooseAsync(page, layout, FolderInput, "Albion");
        await ChooseAsync(page, layout, GoodInput, "Wood");

        // Act
        await PageTestHost.SwitchToGermanAsync(layout);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll("button[aria-label='Holz entfernen']"), "The chosen good should be renamed"), PageTestHost.WaitBound);

        Assert.HasCount(1, page.FindAll("button[aria-label='Albion entfernen']"), "The folder should stay chosen");
        Assert.AreSequenceEqual(PageTestHost.Expect("R2", "R1", "R4"), RouteNames(page), "The filters should stay applied");
        Assert.AreEqual("Ordner|Stationen|Waren", string.Join('|', new[] { FolderInput, StationInput, GoodInput }.Select(id => page.Find($"label[for='{id}']").TextContent.Trim())), "The fields should be named in German");
        Assert.HasCount(1, page.FindAll("button").Where(button => button.TextContent.Trim() == "Filter zurücksetzen").ToList(), "The reset button should be German");
    }

    /// <summary>
    /// The status message holds the number of listed routes, or the text of no match, while a filter is set and is empty
    /// otherwise; the visible text of no match is hidden from assistive technology.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="oneRoute">Whether the set holds one route only</param>
    /// <param name="folder">The folder to choose</param>
    /// <param name="station">The station to choose, or <see langword="null" /> for none</param>
    /// <param name="expected">The text of the status message</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC15")]
    [DataRow(UiLanguage.English, false, "Albion", null, "4 of 5 trade routes")]
    [DataRow(UiLanguage.German, false, "Albion", null, "4 von 5 Handelsrouten")]
    [DataRow(UiLanguage.English, false, "Latium", "Nilopolis", NoMatchText)]
    [DataRow(UiLanguage.German, false, "Latium", "Nilopolis", "Keine Handelsroute passt zu den Filtern.")]
    [DataRow(UiLanguage.English, true, "Albion", null, "1 of 1 trade route")]
    [DataRow(UiLanguage.German, true, "Albion", null, "1 von 1 Handelsroute")]
    public async Task TradeRoutesStatusMessageFollowsFilter(UiLanguage language, bool oneRoute, string folder, string? station, string expected)
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, oneRoute ? [Route(1, "R1", "Albion", 0, Station(1))] : SampleRoutes());

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, language);

        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == (oneRoute ? 1 : 5), PageTestHost.WaitBound);

        var initial = Status(page);

        // Act
        await ChooseAsync(page, popovers, FolderInput, folder);
        await ChooseStationAsync(page, popovers, station);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(expected, Status(page), "The status message should follow the filters"), PageTestHost.WaitBound);
        Assert.AreEqual(string.Empty, initial, "The status message should be empty without a filter");
        Assert.IsEmpty(page.FindAll("p").Where(element => element.TextContent.Trim() == NoMatchText && element.GetAttribute("role") != "status" && element.GetAttribute("aria-hidden") != "true").ToList(), "The visible text should be hidden from assistive technology");
    }

    /// <summary>
    /// A filter change reads nothing and derives no options again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC16")]
    public async Task TradeRoutesFilterChangeReadsNothingAndKeepsOptions()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        await using var host = await CreateHostAsync(null, source);

        StoreSample(source);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");

        var reads = source.Reads.Count;

        // Act
        await ChooseAsync(page, popovers, FolderInput, "Albion");

        // Assert
        await WaitForRowsAsync(page, "R2", "R1", "R4", "R5");
        Assert.HasCount(reads, source.Reads, "A filter change should read nothing");
        Assert.AreEqual(1, page.Instance.Builds, "The options should be derived once per view and language");
    }

    /// <summary>
    /// Typing and a render without a new view read nothing and derive no options again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC16")]
    public async Task TradeRoutesTypingAndRenderReadNothingAndKeepOptions()
    {
        // Arrange
        var clock = CreateClock();
        using var source = new FakeProfileStateSource(false);

        await using var host = await CreateHostAsync(clock, source);

        StoreSample(source);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");

        var reads = source.Reads.Count;

        // Act
        await TypeAsync(page, clock, StationInput, "Nilo");
        await popovers.WaitForStateAsync(() => popovers.FindAll(OptionSelector).Count == 1, PageTestHost.WaitBound);
        page.Render();

        // Assert
        Assert.HasCount(reads, source.Reads, "Typing should read nothing");
        Assert.AreEqual(1, page.Instance.Builds, "The options should be derived once per view and language");
    }

    /// <summary>
    /// A switch of the language reads nothing and derives the options once again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC16")]
    public async Task TradeRoutesLanguageSwitchReadsNothingAndRebuildsOptions()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        await using var host = await CreateHostAsync(null, source);

        StoreSample(source);

        var layout = RenderInFrame(host);
        var page = layout.FindComponent<TradeRoutesProbe>();

        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");

        var reads = source.Reads.Count;
        var builds = page.Instance.Builds;

        // Act
        await PageTestHost.SwitchToGermanAsync(layout);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, page.FindAll("label").Where(label => label.TextContent.Trim() == "Ordner").ToList(), "The page should show the German texts"), PageTestHost.WaitBound);

        Assert.AreEqual(1, builds, "The options should have been derived once for the view");
        Assert.AreEqual(builds + 1, page.Instance.Builds, "A language switch should derive the options once again");
        Assert.HasCount(reads, source.Reads, "A language switch should read nothing");
    }

    /// <summary>
    /// A highlighted route that the filters hide is not listed and is highlighted again once listed; setting, removing and
    /// resetting a filter never scrolls again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC17")]
    public async Task TradeRoutesHiddenHighlightReturnsWithoutScroll()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());
        NavigateToRoute(host, 3);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var page = Render(host, _firstProfile, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.scrollToElement"], "The page should scroll once"), PageTestHost.WaitBound);

        // Act
        await ChooseAsync(page, popovers, FolderInput, "Albion");
        await WaitForRowsAsync(page, "R2", "R1", "R4", "R5");

        var highlightedWhileHidden = page.FindAll("tbody tr.censio-route-highlight").Count;

        await ChooseAsync(page, popovers, StationInput, "Nilopolis");
        await page.Find("button[aria-label='Remove Albion']").ClickAsync(new MouseEventArgs());
        await ChooseAsync(page, popovers, FolderInput, "Latium");
        await page.WaitForAssertionAsync(() => Assert.Contains(NoMatchText, PageTestHost.Text(page), "No route should match"), PageTestHost.WaitBound);
        await ResetButtons(page).Single().ClickAsync(new MouseEventArgs());

        // Assert
        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");
        Assert.AreEqual(0, highlightedWhileHidden, "No row should be highlighted while the route is hidden");
        Assert.HasCount(1, page.FindAll("tbody tr.censio-route-highlight"), "The route should be highlighted again");
        Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.scrollToElement"], "Filtering should not scroll");
    }

    /// <summary>
    /// Routes that return after a set without routes are not scrolled to again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC17")]
    public async Task TradeRoutesReturningAfterEmptySetDoNotScrollAgain()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreSetAsync(host, _firstProfile, 0, SampleRoutes());
        NavigateToRoute(host, 3);

        var page = Render(host, _firstProfile, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.scrollToElement"], "The page should scroll once"), PageTestHost.WaitBound);
        await StoreRoutesAsync(host, _firstProfile, 10);
        await page.WaitForAssertionAsync(() => Assert.Contains(EmptySetText, PageTestHost.Text(page), "The empty set should show its text"), PageTestHost.WaitBound);

        // Act
        await StoreRoutesAsync(host, _firstProfile, 20, SampleRoutes());

        // Assert
        await WaitForRowsAsync(page, "R2", "R3", "R1", "R4", "R5");
        await Task.Delay(400, TestContext.CancellationToken);

        Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.scrollToElement"], "The returning routes should not be scrolled to again");
    }

    /// <summary>
    /// Creates the fake clock.
    /// </summary>
    /// <returns>The clock</returns>
    private static RecordingTimeProvider CreateClock()
    {
        return new RecordingTimeProvider(_baseReceiveTime);
    }

    /// <summary>
    /// Gives the routes of most tests: R2 and R3 have a lost ship; R1, R2, R4 and R5 are in folder <c>Albion</c>, R3 in
    /// <c>Latium</c>; R1, R2, R3 and R5 stop at island 1, R1 and R4 at island 2; R1, R2, R3 and R4 carry wood, R2 and R5 clay.
    /// </summary>
    /// <returns>The routes</returns>
    private static ContractTradeRoute[] SampleRoutes()
    {
        return [
                   Route(1, "R1", "Albion", 0, Station(1, Wood), Station(2)),
                   Route(2, "R2", "Albion", 1, Station(1, Wood, Clay)),
                   Route(3, "R3", "Latium", 1, Station(1, Wood)),
                   Route(4, "R4", "Albion", 0, Station(2, Wood)),
                   Route(5, "R5", "Albion", 0, Station(1, Clay))
               ];
    }

    /// <summary>
    /// Creates a route.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="name">The name</param>
    /// <param name="folder">The folder</param>
    /// <param name="lostShips">The lost ships</param>
    /// <param name="stations">The stations</param>
    /// <returns>The route</returns>
    private static ContractTradeRoute Route(int id, string name, string folder, int lostShips, params ContractTradeRouteStation[] stations)
    {
        return new ContractTradeRoute
               {
                   Id = id,
                   Name = name,
                   Folder = folder,
                   MajorProblems = 0,
                   MinorProblems = 0,
                   Ships = 1,
                   LostShips = lostShips,
                   Stations = stations
               };
    }

    /// <summary>
    /// Creates a station that loads goods.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <param name="loads">The products loaded</param>
    /// <returns>The station</returns>
    private static ContractTradeRouteStation Station(byte islandId, params int[] loads)
    {
        return new ContractTradeRouteStation
               {
                   SessionGuid = Session,
                   IslandId = islandId,
                   AreaIndex = 0,
                   Loads = loads,
                   Unloads = []
               };
    }

    /// <summary>
    /// Creates a tick of the two islands <c>Cinis</c> and <c>Nilopolis</c>.
    /// </summary>
    /// <param name="profileId">The profile</param>
    /// <param name="receiveSeconds">The receive time in seconds</param>
    /// <returns>The tick</returns>
    private static ContractTick Tick(Guid profileId, long receiveSeconds)
    {
        return PageTestHost.Tick(profileId,
                                 receiveSeconds,
                                 PageTestHost.Island(Session, 1, "Cinis", PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f)),
                                 PageTestHost.Island(Session, 2, "Nilopolis", PageTestHost.Entry(Wood, 1f, 1f, 1f, 1, 100f)));
    }

    /// <summary>
    /// Renders the page of a profile.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="profileId">The profile</param>
    /// <param name="language">The language</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<TradeRoutesProbe> Render(PageTestHost host, Guid profileId, UiLanguage language)
    {
        return host.Render<TradeRoutesProbe>(language, parameters => parameters.Add(routes => routes.Profile, profileId.ToString()));
    }

    /// <summary>
    /// Renders the page without a profile in its address.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<TradeRoutesProbe> RenderNewest(PageTestHost host)
    {
        return host.Render<TradeRoutesProbe>(UiLanguage.English,
                                             _ =>
                                             {
                                             });
    }

    /// <summary>
    /// Renders the page of the first profile as the body of the frame, in the light theme and English.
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
    /// Renders the probe of the first profile.
    /// </summary>
    /// <param name="builder">The render tree builder</param>
    private static void RenderProbeBody(RenderTreeBuilder builder)
    {
        builder.OpenComponent<TradeRoutesProbe>(0);
        builder.AddComponentParameter(1, nameof(TradeRoutes.Profile), _firstProfile.ToString());
        builder.CloseComponent();
    }

    /// <summary>
    /// Gives the shown route names in row order.
    /// </summary>
    /// <param name="page">The page</param>
    /// <returns>The names</returns>
    private static List<string> RouteNames(IRenderedComponent<TradeRoutesProbe> page)
    {
        return [.. page.FindAll("tbody tr").Select(row => row.QuerySelector("td")!.TextContent.Trim())];
    }

    /// <summary>
    /// Describes each row by its cells and the colours of its counts.
    /// </summary>
    /// <param name="page">The page</param>
    /// <returns>The rows</returns>
    private static List<string> DescribeRows(IRenderedComponent<TradeRoutesProbe> page)
    {
        return [.. page.FindAll("tbody tr").Select(row => $"{string.Join('|', row.QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()))}|{string.Join(',', row.QuerySelectorAll("td").Select(PageTestHost.Colour))}")];
    }

    /// <summary>
    /// Gives the texts of the two summary figures.
    /// </summary>
    /// <param name="page">The page</param>
    /// <returns>Number and label of each figure, joined by <c>|</c></returns>
    private static string Figures(IRenderedComponent<TradeRoutesProbe> page)
    {
        return string.Join('|', page.FindAll(".censio-route-summary .censio-summary-figure span").Select(element => element.TextContent.Trim()));
    }

    /// <summary>
    /// Gives the text of the status message of the filter row.
    /// </summary>
    /// <param name="page">The page</param>
    /// <returns>The text</returns>
    private static string Status(IRenderedComponent<TradeRoutesProbe> page)
    {
        return page.Find(".censio-route-filters [role='status']").TextContent.Trim();
    }

    /// <summary>
    /// Gives the reset buttons of the page.
    /// </summary>
    /// <param name="page">The page</param>
    /// <returns>The buttons</returns>
    private static List<AngleSharp.Dom.IElement> ResetButtons(IRenderedComponent<TradeRoutesProbe> page)
    {
        return [.. page.FindAll("button").Where(button => button.TextContent.Trim() == ResetText)];
    }

    /// <summary>
    /// Gives the texts of the options of the open list, without white space.
    /// </summary>
    /// <typeparam name="TPopovers">The type of the component that holds the popovers</typeparam>
    /// <param name="popovers">The component that holds the popovers</param>
    /// <returns>The texts</returns>
    private static List<string> OptionTexts<TPopovers>(IRenderedComponent<TPopovers> popovers)
        where TPopovers : IComponent
    {
        return [.. popovers.FindAll(OptionSelector).Select(option => string.Concat(option.TextContent.Where(character => char.IsWhiteSpace(character) == false)))];
    }

    /// <summary>
    /// Opens the list of a field with the keyboard.
    /// </summary>
    /// <typeparam name="TPopovers">The type of the component that holds the popovers</typeparam>
    /// <param name="page">The page</param>
    /// <param name="popovers">The component that holds the popovers</param>
    /// <param name="inputId">The ID of the field's input</param>
    /// <returns>A task that completes when the list is open</returns>
    private static async Task OpenAsync<TPopovers>(IRenderedComponent<TradeRoutesProbe> page, IRenderedComponent<TPopovers> popovers, string inputId)
        where TPopovers : IComponent
    {
        await page.Find($"#{inputId}")
                  .KeyDownAsync(new KeyboardEventArgs
                                {
                                    Key = "Enter"
                                })
                  .ConfigureAwait(false);
        await page.Find($"#{inputId}")
                  .KeyUpAsync(new KeyboardEventArgs
                              {
                                  Key = "Enter"
                              })
                  .ConfigureAwait(false);
        await popovers.WaitForStateAsync(() => popovers.FindAll(OptionSelector).Count > 0, PageTestHost.WaitBound).ConfigureAwait(false);
    }

    /// <summary>
    /// Chooses the option of a field whose text starts with a name.
    /// </summary>
    /// <typeparam name="TPopovers">The type of the component that holds the popovers</typeparam>
    /// <param name="page">The page</param>
    /// <param name="popovers">The component that holds the popovers</param>
    /// <param name="inputId">The ID of the field's input</param>
    /// <param name="name">The name of the option</param>
    /// <returns>A task that completes when the list is closed again</returns>
    private static async Task ChooseAsync<TPopovers>(IRenderedComponent<TradeRoutesProbe> page, IRenderedComponent<TPopovers> popovers, string inputId, string name)
        where TPopovers : IComponent
    {
        await OpenAsync(page, popovers, inputId).ConfigureAwait(false);
        await popovers.FindAll(OptionSelector).Single(option => option.TextContent.Trim().StartsWith(name, StringComparison.Ordinal)).ClickAsync(new MouseEventArgs()).ConfigureAwait(false);
        await popovers.WaitForStateAsync(() => popovers.FindAll(OptionSelector).Count == 0, PageTestHost.WaitBound).ConfigureAwait(false);
    }

    /// <summary>
    /// Chooses a station when one is given.
    /// </summary>
    /// <param name="page">The page</param>
    /// <param name="popovers">The popovers</param>
    /// <param name="station">The station, or <see langword="null" /> for none</param>
    /// <returns>A task that completes when the station is chosen, or at once</returns>
    private static Task ChooseStationAsync(IRenderedComponent<TradeRoutesProbe> page, IRenderedComponent<MudPopoverProvider> popovers, string? station)
    {
        return station is null ? Task.CompletedTask : ChooseAsync(page, popovers, StationInput, station);
    }

    /// <summary>
    /// Opens the address of the first profile's page at a route.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="routeId">The route ID</param>
    private static void NavigateToRoute(PageTestHost host, int routeId)
    {
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo(string.Create(CultureInfo.InvariantCulture, $"profiles/{_firstProfile}/trade-routes#route-{routeId}"));
    }

    /// <summary>
    /// Waits until the table lists exactly the routes of the names, in order.
    /// </summary>
    /// <param name="page">The page</param>
    /// <param name="names">The route names</param>
    /// <returns>A task that completes when the rows are shown</returns>
    private static Task WaitForRowsAsync(IRenderedComponent<TradeRoutesProbe> page, params string[] names)
    {
        return page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(names, RouteNames(page), "The table should list the expected routes in order"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Gives a fake source the state of the first profile with the sample routes.
    /// </summary>
    /// <param name="source">The source</param>
    private static void StoreSample(FakeProfileStateSource source)
    {
        var tick = Tick(_firstProfile, 0);

        source.Store(_firstProfile,
                     new ProfileStateRead
                     {
                         State = new StoredProfileState
                                 {
                                     Profile = new StoredProfile
                                               {
                                                   Id = _firstProfile,
                                                   Name = "Rome"
                                               },
                                     LatestTick = tick,
                                     Islands = [
                                                   .. tick.Islands.Select(island => new StoredIsland
                                                                                    {
                                                                                        SessionGuid = island.SessionGuid,
                                                                                        IslandId = island.IslandId,
                                                                                        AreaIndex = island.AreaIndex,
                                                                                        Name = island.Name
                                                                                    })
                                               ],
                                     LatestTradeRoutes = new ContractTradeRoutes
                                                         {
                                                             Id = Guid.NewGuid(),
                                                             ProfileId = _firstProfile,
                                                             ReceiveTime = _baseReceiveTime,
                                                             Routes = SampleRoutes()
                                                         }
                                 },
                         Failure = null
                     });
    }

    /// <summary>
    /// Types a text into a field and advances the clock past the debounce delay once the field's timer runs.
    /// </summary>
    /// <param name="page">The page</param>
    /// <param name="clock">The clock</param>
    /// <param name="inputId">The ID of the field's input</param>
    /// <param name="text">The text</param>
    /// <returns>A task that completes when the delay has passed</returns>
    private async Task TypeAsync(IRenderedComponent<TradeRoutesProbe> page, RecordingTimeProvider clock, string inputId, string text)
    {
        var delays = clock.Delays.Count(delay => delay == _debounce);

        await page.Find($"#{inputId}").FocusAsync(new FocusEventArgs());
        await page.Find($"#{inputId}").InputAsync(text);
        await clock.WaitForDelaysAsync(_debounce, delays + 1, TestContext.CancellationToken).WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        clock.Advance(_debounce);
    }

    /// <summary>
    /// Creates a host with the fake clock and the catalog of the goods wood and clay.
    /// </summary>
    /// <param name="clock">The clock, or <see langword="null" /> for a new one</param>
    /// <param name="source">The fake source the page reader reads, or <see langword="null" /> for the state</param>
    /// <returns>The host</returns>
    private async Task<PageTestHost> CreateHostAsync(RecordingTimeProvider? clock = null, FakeProfileStateSource? source = null)
    {
        var time = clock ?? CreateClock();
        var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source, configureServices: services => services.AddSingleton<TimeProvider>(time)).ConfigureAwait(false);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(Wood, "Wood", "Holz", null), PageTestHost.GoodEntry(Clay, "Clay", "Lehm", null)).ConfigureAwait(false);

        return host;
    }

    /// <summary>
    /// Stores the tick of the islands and a set of routes of a profile.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="profileId">The profile</param>
    /// <param name="receiveSeconds">The receive time in seconds</param>
    /// <param name="routes">The routes</param>
    /// <returns>A task that completes when both are stored</returns>
    private async Task StoreSetAsync(PageTestHost host, Guid profileId, long receiveSeconds, params ContractTradeRoute[] routes)
    {
        await host.StoreTicksAsync(Tick(profileId, receiveSeconds)).ConfigureAwait(false);
        await StoreRoutesAsync(host, profileId, receiveSeconds, routes).ConfigureAwait(false);
    }

    /// <summary>
    /// Stores a set of routes of a profile and fails when it was not stored.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="profileId">The profile</param>
    /// <param name="receiveSeconds">The receive time in seconds</param>
    /// <param name="routes">The routes</param>
    /// <returns>A task that completes when the set is stored</returns>
    private async Task StoreRoutesAsync(PageTestHost host, Guid profileId, long receiveSeconds, params ContractTradeRoute[] routes)
    {
        var result = await host.State.StoreTradeRoutesAsync(new ContractTradeRoutes
                                                            {
                                                                Id = Guid.NewGuid(),
                                                                ProfileId = profileId,
                                                                ReceiveTime = _baseReceiveTime.AddSeconds(receiveSeconds),
                                                                Routes = routes
                                                            },
                                                            TestContext.CancellationToken)
                                     .ConfigureAwait(false);

        Assert.AreEqual(ServerStoreOutcome.Stored, result.Outcome, "The test trade routes should be stored");
    }

    #endregion // Methods
}