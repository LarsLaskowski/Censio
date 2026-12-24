using System.Globalization;

using AngleSharp.Dom;

using Bunit;
using Bunit.TestDoubles;

using Censio.Companion.Core;
using Censio.Contracts;
using Censio.Pipe;
using Censio.Server.Components;
using Censio.Server.Components.Layout;
using Censio.Server.Components.Pages;
using Censio.Server.Data;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the trade-routes page <see cref="TradeRoutes" />.
/// </summary>
[TestClass]
public sealed class TradeRoutesTests
{
    #region Constants

    /// <summary>
    /// The text of an empty folder and of a route without stations.
    /// </summary>
    private const string Dash = "–";

    /// <summary>
    /// How long a test waits to see that nothing changes, in milliseconds.
    /// </summary>
    private const int NegativeWaitMilliseconds = 400;

    /// <summary>
    /// The session GUID of the listed island of the tests.
    /// </summary>
    private const int FirstSession = 3245;

    /// <summary>
    /// The session GUID of an island no island list names.
    /// </summary>
    private const int UnlistedSession = 9999;

    /// <summary>
    /// The name of the listed island of the tests.
    /// </summary>
    private const string FirstIslandName = "Isle A";

    /// <summary>
    /// The English no-data text of the data pages.
    /// </summary>
    private const string NoDataText = "No data yet. The pages fill once the Companion sends data.";

    /// <summary>
    /// The separator between two stations of a route (plan, *Approach*).
    /// </summary>
    private const string Arrow = " → ";

    /// <summary>
    /// The name of the protocol-3 fixture with decoded trade routes.
    /// </summary>
    private const string TradeRoutesFixture = "protocol-3-trade-routes.jsonl";

    /// <summary>
    /// The selector of the links of the stations cells.
    /// </summary>
    private const string StationLinkSelector = "tbody td:last-child a";

    /// <summary>
    /// The selector of the links of the goods cells, the cells after the stations.
    /// </summary>
    private const string GoodLinkSelector = "tbody td:nth-child(8) a";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The receive time at second 0, as <see cref="PageTestHost.BaseReceiveTimeText" /> gives it.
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
    /// Initializes a new instance of the <see cref="TradeRoutesTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public TradeRoutesTests(TestContext testContext)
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
    /// A replay of the protocol-3 fixture makes the profile's page, headed and titled <c>Trade routes</c>, list the 57
    /// routes of the last trade-routes frame (the repeated name as two rows) with name, folder, ships, lost ships, major
    /// and minor problems, the stations' island names in route order and the goods, under the as-of time of that frame, with the
    /// Companion banner and without <c>Delete history</c>.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task TradeRoutesFixtureReplayListsLastFrameRoutes()
    {
        // Arrange
        var messages = await ReplayFixtureAsync();
        var last = messages.OfType<ContractTradeRoutes>().Last();
        var lastTick = messages.OfType<ContractTick>().Last();
        var expected = ExpectedFixtureRows(messages, last);

        Assert.Contains(route => route.Stations.Any(station => station.Loads.Count > 0), last.Routes, "The last frame should hold goods, or the test would prove less");

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreAsync(host, messages);

        Assert.HasCount(57, last.Routes, "The last trade-routes frame should hold 57 routes, or the test would prove less");
        Assert.HasCount(56, last.Routes.Select(route => route.Name).Distinct(StringComparer.Ordinal).ToList(), "The last frame should repeat one route name, or the test would prove less");
        Assert.AreNotEqual(lastTick.ReceiveTime, last.ReceiveTime, "The last tick and the last trade routes should differ in time, or the test would prove less");

        // Act
        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 57, PageTestHost.WaitBound);

        Assert.AreEqual("Trade routes", page.Find("h1").TextContent.Trim(), "The heading should name the trade routes");
        Assert.AreEqual("Censio – Trade routes", TabTitle(host, page), "The tab title should name the trade routes");
        Assert.AreSequenceEqual(PageTestHost.Expect("Route", "Folder", "Ships", "Lost ships", "Major problems", "Minor problems", "Stations", "Goods"), PageTestHost.Headers(page), "The table should have the columns of the plan in order");
        Assert.AreSequenceEqual(expected, [.. Describe(page).Order(StringComparer.Ordinal)], "Every route of the last frame should be one row with its values and its stations' island names in route order");
        Assert.AreEqual(last.ReceiveTime, page.FindComponent<DataStatus>().Instance.AsOf, "The as-of time should be the receive time of the last trade routes, not the latest tick's");
        Assert.AreEqual("The Companion is not connected.", page.Find(".mud-alert").TextContent.Trim(), "The page should show the Companion banner");
        Assert.IsEmpty(page.FindAll("button").Where(button => button.TextContent.Trim() == "Delete history").ToList(), "The page should offer no Delete history button");
    }

    /// <summary>
    /// On a message with counts above 0, the routes with problems or lost ships come first, the summary sentence counts them,
    /// and each count above 0 of lost ships, major and minor problems shows its number in the error colour; ships, a 0
    /// and a negative count show no colour.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="summary">The summary sentence of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English, "4 trade routes, 3 with problems or lost ships.")]
    [DataRow(UiLanguage.German, "4 Handelsrouten, 3 mit Problemen oder verlorenen Schiffen.")]
    public async Task TradeRoutesCountsAboveZeroShowErrorColour(UiLanguage language, string summary)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host,
                               Message(_firstProfile,
                                       10,
                                       Route(1, "Calm", "F", (0, 0, 5, -1), Station(FirstSession, 1)),
                                       Route(2, "Lost", "F", (0, 0, 2, 1), Station(FirstSession, 1)),
                                       Route(3, "Minor", "F", (0, 3, 1, 0), Station(FirstSession, 1)),
                                       Route(4, "Major", "F", (2, 0, 1, 0), Station(FirstSession, 1))));

        // Act
        var page = RenderPicked(host, _firstProfile, language);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 4, PageTestHost.WaitBound);

        string[] expected = [
                                "Major|F|1|0|2|0|Isle A",
                                "Minor|F|1|0|0|3|Isle A",
                                "Lost|F|2|1|0|0|Isle A",
                                "Calm|F|5|-1|0|0|Isle A"
                            ];
        string[] colours = [
                               "none|none|error|none",
                               "none|none|none|error",
                               "none|error|none|none",
                               "none|none|none|none"
                           ];

        Assert.AreSequenceEqual(expected, Describe(page), "The routes with problems or lost ships should come first, each count shown as its number");
        Assert.AreSequenceEqual(colours, CountColours(page), "Each count above 0 of lost ships, major or minor problems should show in the error colour, nothing else");
        Assert.AreEqual(summary, page.Find(".censio-route-summary .censio-visually-hidden").TextContent.Trim(), "The summary sentence of the spec should stand on the visually hidden element");
    }

    /// <summary>
    /// With routes, the summary block stands directly below the as-of paragraph, the filter row directly below the block
    /// and the table directly below the filter row, each with the 16-pixel <c>mt-4</c> class, the block and the table
    /// without a <c>style</c> attribute, and the block draws no paper, chip or filled element of its own.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC6")]
    public async Task TradeRoutesSummaryAndTableSpacedBelowAsOfLine()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 10, CreateRoutes(4, 3)));

        // Act
        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 4, PageTestHost.WaitBound);

        var block = page.Find(".censio-route-summary");
        var table = page.Find(".mud-simple-table");

        Assert.AreEqual("p", block.PreviousElementSibling?.LocalName, "The summary block should follow the as-of paragraph directly");
        Assert.IsTrue(block.ClassList.Contains("mt-4"), "The summary block should carry the 16-pixel mt-4 class");

        var filters = block.NextElementSibling!;

        Assert.IsTrue(filters.ClassList.Contains("censio-route-filters"), "The filter row should follow the summary block directly");
        Assert.IsTrue(filters.ClassList.Contains("mt-4"), "The filter row should carry the 16-pixel mt-4 class");
        Assert.IsTrue(filters.NextElementSibling!.ClassList.Contains("mud-simple-table"), "The table should follow the filter row directly");
        Assert.IsTrue(table.ClassList.Contains("mt-4"), "The table should carry the 16-pixel mt-4 class");
        Assert.IsEmpty(block.QuerySelectorAll("[style]").Concat(block.HasAttribute("style") ? [block] : []).ToList(), "The summary block should have no inline style");
        Assert.IsFalse(table.HasAttribute("style"), "The table should have no inline style");
        Assert.IsEmpty(block.QuerySelectorAll(".mud-paper, .mud-chip, [class*=\"-filled\"]").ToList(), "The summary block should draw no paper, chip or fill of its own");
    }

    /// <summary>
    /// The page shows the route count and the problem count as two figures, each read from its own element: the number
    /// in the large-text span and the label in the body-text span, counted and labelled as the sentence does, singular
    /// for one route, in both languages.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="routeCount">The number of routes</param>
    /// <param name="problemCount">The number of routes with problems</param>
    /// <param name="expected">The number and label of the route figure, then of the problem figure, joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(UiLanguage.English, 4, 3, "4|Trade routes|3|with problems or lost ships")]
    [DataRow(UiLanguage.German, 4, 3, "4|Handelsrouten|3|mit Problemen oder verlorenen Schiffen")]
    [DataRow(UiLanguage.English, 1, 0, "1|Trade route|0|with problems or lost ships")]
    [DataRow(UiLanguage.German, 1, 1, "1|Handelsroute|1|mit Problemen oder verlorenen Schiffen")]
    public async Task TradeRoutesSummaryShowsFiguresWithLabels(UiLanguage language, int routeCount, int problemCount, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 10, CreateRoutes(routeCount, problemCount)));

        // Act
        var page = RenderPicked(host, _firstProfile, language);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == routeCount, PageTestHost.WaitBound);

        Assert.HasCount(2, page.FindAll(".censio-route-summary .censio-summary-figure"), "The block should hold the route figure and the problem figure");
        Assert.AreEqual(expected, string.Join('|', FigureTexts(page)), "Each figure should show its number and its label from its own elements");
    }

    /// <summary>
    /// The problem figure, number and label, takes the error colour only with a problem count above 0 and the route
    /// figure never does; with every route in trouble both numbers are equal.
    /// </summary>
    /// <param name="routeCount">The number of routes</param>
    /// <param name="problemCount">The number of routes with problems</param>
    /// <param name="numbers">The expected route and problem numbers, joined by <c>|</c></param>
    /// <param name="colours">The expected colours of the route number, route label, problem number and problem label</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(4, 0, "4|0", "none|none|none|none")]
    [DataRow(4, 3, "4|3", "none|none|error|error")]
    [DataRow(5, 5, "5|5", "none|none|error|error")]
    public async Task TradeRoutesSummaryProblemFigureColouredOnlyAboveZero(int routeCount, int problemCount, string numbers, string colours)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 10, CreateRoutes(routeCount, problemCount)));

        // Act
        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == routeCount, PageTestHost.WaitBound);

        var shown = FigureElements(page);

        Assert.AreEqual(numbers, $"{shown[0].TextContent.Trim()}|{shown[2].TextContent.Trim()}", "The figures should show the counted numbers");
        Assert.AreEqual(colours, string.Join('|', shown.Select(PageTestHost.Colour)), "Only the problem figure above 0 should take the error colour");
    }

    /// <summary>
    /// A newer set in which a route now has a problem changes the figures, the sentence and the colour of the problem
    /// figure without a new render.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task TradeRoutesSummaryFollowsNewerMessage()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 10, CreateRoutes(2, 0)));

        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("2|0", string.Join('|', FigureNumbers(page)), "The page should first show the set without problems"), PageTestHost.WaitBound);

        Assert.AreEqual("none|none|none|none", string.Join('|', FigureElements(page).Select(PageTestHost.Colour)), "No figure should take the error colour without problems");

        // Act
        await StoreRoutesAsync(host, Message(_firstProfile, 20, CreateRoutes(3, 1)));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("3|1", string.Join('|', FigureNumbers(page)), "The figures should follow the newer set"), PageTestHost.WaitBound);

        Assert.AreEqual("3 trade routes, 1 with problems or lost ships.", page.Find(".censio-route-summary .censio-visually-hidden").TextContent.Trim(), "The sentence should follow the newer set");
        Assert.AreEqual("none|none|error|error", string.Join('|', FigureElements(page).Select(PageTestHost.Colour)), "The problem figure should take the error colour after the update");
    }

    /// <summary>
    /// The summary sentence is present once, on a visually hidden element that is not hidden from assistive technology,
    /// and the two visible figures are hidden from it; the block's direct children are those three elements and no other
    /// text.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="routeCount">The number of routes</param>
    /// <param name="problemCount">The number of routes with problems</param>
    /// <param name="sentence">The sentence of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English, 4, 3, "4 trade routes, 3 with problems or lost ships.")]
    [DataRow(UiLanguage.German, 4, 3, "4 Handelsrouten, 3 mit Problemen oder verlorenen Schiffen.")]
    [DataRow(UiLanguage.English, 1, 0, "1 trade route, 0 with problems or lost ships.")]
    public async Task TradeRoutesSummarySentenceIsOnlyAssistiveText(UiLanguage language, int routeCount, int problemCount, string sentence)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 10, CreateRoutes(routeCount, problemCount)));

        // Act
        var page = RenderPicked(host, _firstProfile, language);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == routeCount, PageTestHost.WaitBound);

        var block = page.Find(".censio-route-summary");
        var hidden = block.QuerySelectorAll(".censio-visually-hidden").ToList();
        var figures = block.QuerySelectorAll(".censio-summary-figure").ToList();

        Assert.HasCount(1, hidden, "The block should hold exactly one visually hidden element");
        Assert.AreEqual(sentence, hidden[0].TextContent.Trim(), "The visually hidden element should hold the summary sentence");
        Assert.IsFalse(hidden[0].HasAttribute("aria-hidden"), "The sentence should not be hidden from assistive technology");
        Assert.HasCount(2, figures, "The block should hold the two visible figures");
        Assert.IsTrue(figures.All(figure => figure.GetAttribute("aria-hidden") == "true"), "Each visible figure should be hidden from assistive technology");
        Assert.AreEqual(3, block.Children.Length, "The block's direct children should be the sentence and the two figures");
        Assert.IsTrue(ReferenceEquals(hidden[0], block.Children[0]) && ReferenceEquals(figures[0], block.Children[1]) && ReferenceEquals(figures[1], block.Children[2]), "The block should hold the sentence, then the route figure, then the problem figure");
        Assert.IsEmpty(block.ChildNodes.Where(node => node.NodeType == NodeType.Text && string.IsNullOrWhiteSpace(node.TextContent) == false).ToList(), "The block should hold no text of its own besides its elements");
    }

    /// <summary>
    /// The page without a profile in its address shows the trade routes of the profile with the newest tick and follows a
    /// newer one.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task TradeRoutesNewestAddressFollowsNewestProfile()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "First route", "F", (0, 0, 1, 0), Station(FirstSession, 1))));
        await StoreRoutesAsync(host, Message(_secondProfile, 6, Route(1, "Second route", "F", (0, 0, 1, 0), Station(FirstSession, 1))));

        var page = RenderUnpicked(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("First route"), RouteNames(page), "The page should show the routes of the only profile with a tick"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(FirstSessionTick(_secondProfile, 10));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Second route"), RouteNames(page), "The page should follow the profile with the newest tick"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An unknown or malformed profile in the address shows the not-found text, without a table and without echoing the
    /// address.
    /// </summary>
    /// <param name="segment">The repeated part of the address segment</param>
    /// <param name="repeat">The number of repetitions</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow("3f2504e0-4f89-41d3-9a0c-0305e82c3301", 1)]
    [DataRow("x", 1)]
    [DataRow("a", 2000)]
    [DataRow("%3Cb%3E", 1)]
    public async Task TradeRoutesUnknownOrMalformedProfileShowsNotFound(string segment, int repeat)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "First route", "F", (0, 0, 1, 0), Station(FirstSession, 1))));

        var address = string.Concat(Enumerable.Repeat(segment, repeat));

        // Act
        var page = host.Render<TradeRoutes>(UiLanguage.English, parameters => parameters.Add(tradeRoutes => tradeRoutes.Profile, address));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("Not found.", PageTestHost.Text(page), "An unknown or malformed address should show the not-found text"), PageTestHost.WaitBound);
        Assert.IsEmpty(page.FindAll("table"), "An unknown or malformed address should show no table");
        Assert.DoesNotContain(address, PageTestHost.Text(page), "The page should not echo the address");
    }

    /// <summary>
    /// A newer trade-routes message of the shown profile replaces the shown routes without a navigation.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task TradeRoutesNewerMessageUpdatesOpenPage()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 10, Route(1, "Old route", "F", (0, 0, 1, 0), Station(FirstSession, 1))));

        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("Old route"), RouteNames(page), "The page should show the stored routes"), PageTestHost.WaitBound);

        // Act
        await StoreRoutesAsync(host, Message(_firstProfile, 20, Route(2, "New route", "F", (0, 0, 1, 0), Station(FirstSession, 1)), Route(3, "Other route", "F", (0, 0, 1, 0))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("New route", "Other route"), RouteNames(page), "The page should show the routes of the newer message"), PageTestHost.WaitBound);
        Assert.AreEqual(_baseReceiveTime.AddSeconds(20), page.FindComponent<DataStatus>().Instance.AsOf, "The as-of time should follow the newer message");
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// A profile that has never received trade routes shows the spec's text for none, and one whose latest message holds
    /// no route the text for an empty set, without a table.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="routesStored">Whether an empty trade-routes message is stored</param>
    /// <param name="expected">The text of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, false, "No trade routes received yet.")]
    [DataRow(UiLanguage.German, false, "Noch keine Handelsrouten empfangen.")]
    [DataRow(UiLanguage.English, true, "No trade routes in the latest data.")]
    [DataRow(UiLanguage.German, true, "Keine Handelsrouten in den letzten Daten.")]
    public async Task TradeRoutesWithoutOrEmptyTradeRoutesShowsSpecTexts(UiLanguage language, bool routesStored, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreEmptyRoutesAsync(host, routesStored);

        // Act
        var page = RenderPicked(host, _firstProfile, language);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "The page should show the spec's text instead of a table"), PageTestHost.WaitBound);
        Assert.IsEmpty(page.FindAll("table"), "The page should show no table");
    }

    /// <summary>
    /// In every state without a table (no trade routes received, an empty set, an unknown profile, no profile with a tick)
    /// the page shows its status text and no summary block and no figure.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="state">The state: never, empty, unknown or notick</param>
    /// <param name="expected">The status text of the state in the language</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "never", "No trade routes received yet.")]
    [DataRow(UiLanguage.German, "never", "Noch keine Handelsrouten empfangen.")]
    [DataRow(UiLanguage.English, "empty", "No trade routes in the latest data.")]
    [DataRow(UiLanguage.German, "empty", "Keine Handelsrouten in den letzten Daten.")]
    [DataRow(UiLanguage.English, "unknown", "Not found.")]
    [DataRow(UiLanguage.German, "unknown", "Nicht gefunden.")]
    [DataRow(UiLanguage.English, "notick", "No data yet. The pages fill once the Companion sends data.")]
    [DataRow(UiLanguage.German, "notick", "Noch keine Daten. Die Seiten füllen sich, sobald der Companion Daten sendet.")]
    public async Task TradeRoutesWithoutTableShowsNoSummary(UiLanguage language, string state, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        if (state is "never" or "empty")
        {
            await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
            await StoreEmptyRoutesAsync(host, state == "empty");
        }

        // Act
        var page = state switch
                   {
                       "unknown" => host.Render<TradeRoutes>(language, parameters => parameters.Add(tradeRoutes => tradeRoutes.Profile, "3f2504e0-4f89-41d3-9a0c-0305e82c3301")),
                       "notick" => RenderUnpicked(host, language),
                       _ => RenderPicked(host, _firstProfile, language)
                   };

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "The page should show the status text of the state"), PageTestHost.WaitBound);
        Assert.IsEmpty(page.FindAll("table, .mud-simple-table"), "The page should show no table");
        Assert.IsEmpty(page.FindAll(".censio-route-summary"), "The page should show no summary block without a table");
    }

    /// <summary>
    /// A route, folder and island name that look like markup show their characters in the table, not markup.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task TradeRoutesMarkupNameShownAsText()
    {
        // Arrange
        const string routeName = "<b>Ostia</b> & <i>co</i>";
        const string folderName = "<i>Folder</i>";
        const string islandName = "<b>Isle</b>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_firstProfile, 0, PageTestHost.Island(FirstSession, 1, islandName, PageTestHost.Entry(1, 1f, 1f, 0.5f, 3, 100f))));
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, routeName, folderName, (0, 0, 1, 0), Station(FirstSession, 1))));

        // Act
        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        Assert.AreSequenceEqual([$"{routeName}|{folderName}|1|0|0|0|{islandName}"], Describe(page), "The names should show their characters");
        Assert.IsEmpty(page.FindAll("tbody b, tbody i"), "No name should be rendered as markup");
    }

    /// <summary>
    /// The page without a profile in its address shows the no-data text of the data pages while no profile has a tick,
    /// even when trade routes are stored.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The text of the spec</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, NoDataText)]
    [DataRow(UiLanguage.German, "Noch keine Daten. Die Seiten füllen sich, sobald der Companion Daten sendet.")]
    public async Task TradeRoutesNewestWithoutProfileShowsNoData(UiLanguage language, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "First route", "F", (0, 0, 1, 0), Station(FirstSession, 1))));

        // Act
        var page = RenderUnpicked(host, language);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(expected, PageTestHost.Text(page), "The page should show the no-data text"), PageTestHost.WaitBound);
        Assert.IsEmpty(page.FindAll("table"), "The page should show no table without a profile with a tick");
    }

    /// <summary>
    /// A message with a repeated route ID, lost ships above ships, a negative count, a station no island list names and a
    /// route without stations is shown row for row as received: nothing merged, every count as it came, the fallback name
    /// for the unnamed island, the unnamed-route text, a dash for the empty folder and for the route without stations.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="first">The expected first row</param>
    /// <param name="second">The expected second row</param>
    /// <param name="third">The expected third row</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "Ostia|F|1|3|0|0|Isle A → Island 9999/2/0", "Ostia|F|2|0|0|0|–", "Unnamed route|–|0|0|-1|0|Isle A")]
    [DataRow(UiLanguage.German, "Ostia|F|1|3|0|0|Isle A → Insel 9999/2/0", "Ostia|F|2|0|0|0|–", "Unbenannte Route|–|0|0|-1|0|Isle A")]
    public async Task TradeRoutesRepeatedIdAndRouteWithoutStationsShownAsReceived(UiLanguage language, string first, string second, string third)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host,
                               Message(_firstProfile,
                                       5,
                                       Route(6, string.Empty, string.Empty, (-1, 0, 0, 0), Station(FirstSession, 1)),
                                       Route(5, "Ostia", "F", (0, 0, 2, 0)),
                                       Route(5, "Ostia", "F", (0, 0, 1, 3), Station(FirstSession, 1), Station(UnlistedSession, 2))));

        // Act
        var page = RenderPicked(host, _firstProfile, language);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 3, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect(first, second, third), Describe(page), "Every route should be one row as received, the repeated ID included");
        Assert.AreEqual(Dash, Rows(page)[1][6], "The route without stations should show a dash in its stations cell");
    }

    /// <summary>
    /// Every row of the route the address names is highlighted and marked current, the first carries the fragment's ID, and
    /// the page scrolls to it once.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task TradeRoutesAddressedRouteIsHighlighted()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 10, Route(7, "Alpha", "F", (0, 0, 1, 0)), Route(8, "Beta", "F", (0, 0, 1, 0)), Route(7, "Gamma", "F", (0, 0, 1, 0))));
        NavigateToRoute(host, 7);

        // Act
        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 3, PageTestHost.WaitBound);
        await page.WaitForAssertionAsync(() => Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.scrollToElement"], "The page should scroll once"), PageTestHost.WaitBound);

        var rows = page.FindAll("tbody tr");

        Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|highlighted|true|route-7", "Beta|||", "Gamma|highlighted|true|"), DescribeHighlight(rows), "Both rows of the ID should be highlighted and the first should carry the ID");
        Assert.AreEqual("route-7", host.Context.JSInterop.Invocations["censio.scrollToElement"][0].Arguments[0], "The page should scroll to the first highlighted row");
    }

    /// <summary>
    /// An address of a route that the latest set does not hold shows the page as usual, without highlight or scroll.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task TradeRoutesUnknownRouteShowsNoHighlight()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 10, Route(7, "Alpha", "F", (0, 0, 1, 0))));
        NavigateToRoute(host, 99);

        // Act
        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|||"), DescribeHighlight(page.FindAll("tbody tr")), "No row should be highlighted");
        Assert.IsEmpty(host.Context.JSInterop.Invocations["censio.scrollToElement"], "The page should not scroll");
    }

    /// <summary>
    /// A later set keeps the highlight and does not scroll again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task TradeRoutesUpdateDoesNotScrollAgain()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 10, Route(7, "Beta", "F", (0, 0, 1, 0))));
        NavigateToRoute(host, 7);

        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.scrollToElement"], "The page should scroll once"), PageTestHost.WaitBound);

        // Act
        await StoreRoutesAsync(host, Message(_firstProfile, 20, Route(8, "Alpha", "F", (0, 0, 1, 0)), Route(7, "Beta", "F", (0, 0, 1, 0))));

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 2, PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.AreSequenceEqual(PageTestHost.Expect("Alpha|||", "Beta|highlighted|true|route-7"), DescribeHighlight(page.FindAll("tbody tr")), "The highlight should follow the route");
        Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.scrollToElement"], "An update should not scroll");
    }

    /// <summary>
    /// Each station of a known island is a link to that island's page of the profile shown, at every occurrence, an
    /// unnamed island and one only an earlier tick holds included; the route names are plain text.
    /// </summary>
    /// <param name="picked">Whether the address names the profile</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task TradeRoutesStationsLinkToIslands(bool picked)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var entry = PageTestHost.Entry(1, 1f, 1f, 0.5f, 3, 100f);

        await host.StoreTicksAsync(PageTestHost.Tick(_firstProfile,
                                                     0,
                                                     PageTestHost.Island(FirstSession, 1, FirstIslandName, entry),
                                                     PageTestHost.Island(FirstSession, 2, string.Empty, entry),
                                                     PageTestHost.Island(FirstSession, 3, "Isle C", entry)),
                                   PageTestHost.Tick(_firstProfile,
                                                     1,
                                                     PageTestHost.Island(FirstSession, 1, FirstIslandName, entry),
                                                     PageTestHost.Island(FirstSession, 2, string.Empty, entry)));
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "Round", "F", (0, 0, 1, 0), Station(FirstSession, 1), Station(FirstSession, 2), Station(FirstSession, 3), Station(FirstSession, 1))));

        var first = $"{FirstIslandName}|{PageTestHost.IslandAddress(_firstProfile, FirstSession, 1)}";

        // Act
        var page = picked ? RenderPicked(host, _firstProfile, UiLanguage.English) : RenderUnpicked(host, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect(first, $"Unnamed island|{PageTestHost.IslandAddress(_firstProfile, FirstSession, 2)}", $"Isle C|{PageTestHost.IslandAddress(_firstProfile, FirstSession, 3)}", first), PageTestHost.Links(page.FindAll(StationLinkSelector)), "Every station should link to its island's page");
        Assert.IsEmpty(page.FindAll("tbody td:first-child a"), "The route names of this page should stay plain text");
    }

    /// <summary>
    /// An island name that looks like markup is the text of its station's link.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task TradeRoutesMarkupStationNameLinksAsText()
    {
        // Arrange
        const string islandName = "<b>Isle</b>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(PageTestHost.Tick(_firstProfile, 0, PageTestHost.Island(FirstSession, 1, islandName, PageTestHost.Entry(1, 1f, 1f, 0.5f, 3, 100f))));
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "Round", "F", (0, 0, 1, 0), Station(FirstSession, 1))));

        // Act
        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect($"{islandName}|{PageTestHost.IslandAddress(_firstProfile, FirstSession, 1)}"), PageTestHost.Links(page.FindAll(StationLinkSelector)), "The link should show the characters of the name");
        Assert.IsEmpty(page.FindAll("tbody b"), "No name should be rendered as markup");
    }

    /// <summary>
    /// A station of an unknown island is plain text and becomes a link when a tick makes the island known, without a
    /// reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task TradeRoutesUnknownStationBecomesLinkWithTick()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "Round", "F", (0, 0, 1, 0), Station(FirstSession, 1), Station(FirstSession, 2))));

        var first = $"{FirstIslandName}|{PageTestHost.IslandAddress(_firstProfile, FirstSession, 1)}";
        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(first), PageTestHost.Links(page.FindAll(StationLinkSelector)), "Only the known station should be a link"), PageTestHost.WaitBound);

        Assert.AreEqual($"{FirstIslandName}{Arrow}Island {FirstSession}/2/0", Rows(page)[0][6], "The unknown station should show its fallback name");

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_firstProfile,
                                                     10,
                                                     PageTestHost.Island(FirstSession, 1, FirstIslandName, PageTestHost.Entry(1, 1f, 1f, 0.5f, 3, 100f)),
                                                     PageTestHost.Island(FirstSession, 2, "Isle B", PageTestHost.Entry(1, 1f, 1f, 0.5f, 3, 100f))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(first, $"Isle B|{PageTestHost.IslandAddress(_firstProfile, FirstSession, 2)}"), PageTestHost.Links(page.FindAll(StationLinkSelector)), "The station should become a link with the tick"), PageTestHost.WaitBound);
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// Each good is a link to its result in the goods search of the shown profile, also when the latest tick lacks it and
    /// when the profile has no tick.
    /// </summary>
    /// <param name="hasTick">Whether the profile has a tick</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task TradeRoutesGoodsLinkToGoodsResult(bool hasTick)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(hasTick ? [FirstSessionTick(_firstProfile, 0)] : []);
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "A", "F", (0, 0, 1, 0), GoodsStation([1001], [1002]))));

        // Act
        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect($"Good 1001|{PageTestHost.GoodAddress(_firstProfile, 1001)}", $"Good 1002|{PageTestHost.GoodAddress(_firstProfile, 1002)}"), PageTestHost.Links(page.FindAll(GoodLinkSelector)), "Each good should link to its result of the profile");
    }

    /// <summary>
    /// A language switch renames and reorders the goods.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task TradeRoutesLanguageSwitchRenamesAndReordersGoods()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1001, "Apple", "Zimt", null), PageTestHost.GoodEntry(1002, "Bread", "Brot", null));
        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "A", "F", (0, 0, 1, 0), GoodsStation([1001, 1002], []))));

        var layout = host.Context.Render<MainLayout>(parameters => parameters.AddCascadingValue(UiTheme.Light)
                                                                             .AddCascadingValue(UiLanguage.English)
                                                                             .Add(frame => frame.Body, RenderPageBody));

        await layout.WaitForAssertionAsync(() => Assert.AreEqual("Apple, Bread", layout.Find("tbody td:nth-child(8)").TextContent.Trim(), "The English goods should be shown first"), PageTestHost.WaitBound);

        // Act
        await PageTestHost.SwitchToGermanAsync(layout);

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreEqual("Brot, Zimt", layout.Find("tbody td:nth-child(8)").TextContent.Trim(), "The goods should be renamed and reordered"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An open page shows the goods of a new trade-routes message and the names of a new catalog without a reload.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task TradeRoutesMessageAndCatalogUpdateGoods()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1001, "Wood", "Holz", null));
        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "A", "F", (0, 0, 1, 0), GoodsStation([1001], []))));

        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.AreEqual("Wood", page.Find("tbody td:nth-child(8)").TextContent.Trim(), "The page should first show the good"), PageTestHost.WaitBound);

        // Act
        await StoreRoutesAsync(host, Message(_firstProfile, 10, Route(1, "A", "F", (0, 0, 1, 0), GoodsStation([1001, 1002], []))));
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Good 1002, Wood", page.Find("tbody td:nth-child(8)").TextContent.Trim(), "The page should show the goods of the new message"), PageTestHost.WaitBound);
        await host.StoreCatalogAsync(PageTestHost.GoodEntry(1001, "Timber", "Holz", null), PageTestHost.GoodEntry(1002, "Clay", "Lehm", null));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Clay, Timber", page.Find("tbody td:nth-child(8)").TextContent.Trim(), "The page should show the names of the new catalog"), PageTestHost.WaitBound);
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// The column is absent while no route of the set has a good other than GUID 0 and appears with the first message that
    /// has one.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task TradeRoutesGoodsColumnAppearsWithFirstGood()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "A", "F", (0, 0, 1, 0), GoodsStation([0], []))));

        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        var before = PageTestHost.Headers(page).Count;

        // Act
        await StoreRoutesAsync(host, Message(_firstProfile, 10, Route(1, "A", "F", (0, 0, 1, 0), GoodsStation([1001], []))));

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual("Goods", PageTestHost.Headers(page)[^1], "The column should appear with the first good"), PageTestHost.WaitBound);
        Assert.AreEqual(7, before, "The column should be absent while the set has no good other than GUID 0");
    }

    /// <summary>
    /// GUID 0 is never listed, and a route that has nothing else shows a dash.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task TradeRoutesZeroGoodIsNotListed()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "A", "F", (0, 0, 1, 0), GoodsStation([0, 1001], [0])), Route(2, "B", "F", (0, 0, 1, 0), GoodsStation([0], []))));

        // Act
        var page = RenderPicked(host, _firstProfile, UiLanguage.English);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 2, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect("Good 1001", Dash), [.. page.FindAll("tbody td:nth-child(8)").Select(cell => cell.TextContent.Trim())], "GUID 0 should not be listed");
    }

    /// <summary>
    /// A good without a catalog name is linked with its fallback name.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="name">The fallback name</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(UiLanguage.English, "Good 1001")]
    [DataRow(UiLanguage.German, "Ware 1001")]
    public async Task TradeRoutesGoodWithoutCatalogShowsFallbackName(UiLanguage language, string name)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreTicksAsync(FirstSessionTick(_firstProfile, 0));
        await StoreRoutesAsync(host, Message(_firstProfile, 5, Route(1, "A", "F", (0, 0, 1, 0), GoodsStation([1001], []))));

        // Act
        var page = RenderPicked(host, _firstProfile, language);

        // Assert
        await page.WaitForStateAsync(() => page.FindAll("tbody tr").Count == 1, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect($"{name}|{PageTestHost.GoodAddress(_firstProfile, 1001)}"), PageTestHost.Links(page.FindAll(GoodLinkSelector)), "The good should be linked with its fallback name");
    }

    /// <summary>
    /// Adds the contract message of an item of the assembler, if it is a tick or a set of trade routes.
    /// </summary>
    /// <param name="messages">The messages</param>
    /// <param name="result">The item</param>
    /// <param name="stamp">The stamp of the last read</param>
    private static void AddConverted(List<ContractMessage> messages, PipeTickResult result, DateTimeOffset stamp)
    {
        if (result.Tick is { } tick)
        {
            messages.Add(ContractMessageConverter.ToTick(tick, _firstProfile));
        }

        if (result.TradeRoutes is { } routes)
        {
            messages.Add(ContractMessageConverter.ToTradeRoutes(routes, _firstProfile, stamp));
        }
    }

    /// <summary>
    /// Describes the rows a page should show for the last trade routes of the fixture, ordered ordinally: each route's
    /// name, folder, counts, its stations named by the island names of the ticks and its goods, without a catalog.
    /// </summary>
    /// <param name="messages">The messages of the replay</param>
    /// <param name="last">The last trade routes</param>
    /// <returns>The rows</returns>
    private static List<string> ExpectedFixtureRows(List<ContractMessage> messages, ContractTradeRoutes last)
    {
        var names = new Dictionary<(int, byte, byte), string>();

        foreach (var island in messages.OfType<ContractTick>().SelectMany(tick => tick.Islands))
        {
            names[(island.SessionGuid, island.IslandId, island.AreaIndex)] = island.Name;
        }

        return [
                   .. last.Routes.Select(route => $"{route.Name}|{(route.Folder.Length == 0 ? Dash : route.Folder)}|{route.Ships}|{route.LostShips}|{route.MajorProblems}|{route.MinorProblems}|{string.Join(Arrow, route.Stations.Select(station => names[(station.SessionGuid, station.IslandId, station.AreaIndex)]))}|{ExpectedGoods(route)}")
                                 .Select(Normalize)
                                 .Order(StringComparer.Ordinal)
               ];
    }

    /// <summary>
    /// Gives the text of the goods cell of a route without a catalog: its distinct goods without GUID 0, ordered by name,
    /// letter case ignored, then by GUID.
    /// </summary>
    /// <param name="route">The route</param>
    /// <returns>The text</returns>
    private static string ExpectedGoods(ContractTradeRoute route)
    {
        var goods = route.Stations.SelectMany(station => station.Loads.Concat(station.Unloads))
                                  .Where(product => product != 0)
                                  .Distinct()
                                  .Select(product => (Product: product, Name: $"Good {product}"))
                                  .OrderBy(good => good.Name, StringComparer.OrdinalIgnoreCase)
                                  .ThenBy(good => good.Product)
                                  .Select(good => good.Name)
                                  .ToList();

        return goods.Count == 0 ? Dash : string.Join(", ", goods);
    }

    /// <summary>
    /// Creates routes of which the first ones have a lost ship and so a problem.
    /// </summary>
    /// <param name="routeCount">The number of routes</param>
    /// <param name="problemCount">The number of routes with a problem</param>
    /// <returns>The routes</returns>
    private static ContractTradeRoute[] CreateRoutes(int routeCount, int problemCount)
    {
        return [.. Enumerable.Range(0, routeCount).Select(index => Route(index + 1, $"Route {index + 1}", "F", (0, 0, 1, index < problemCount ? 1 : 0), Station(FirstSession, 1)))];
    }

    /// <summary>
    /// Gives the number and label elements of the two summary figures: the route number, the route label, the problem
    /// number and the problem label.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The four elements, each from its own span</returns>
    private static List<IElement> FigureElements(IRenderedComponent<TradeRoutes> page)
    {
        return [.. page.FindAll(".censio-route-summary .censio-summary-figure").SelectMany(figure => new[] { figure.QuerySelector("span.mud-typography-h5"), figure.QuerySelector("span.mud-typography-body1") }).Select(element => element ?? throw new AssertFailedException("A figure should hold a number span and a label span"))];
    }

    /// <summary>
    /// Gives the texts of the number and label elements of the two summary figures.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The route number, route label, problem number and problem label</returns>
    private static List<string> FigureTexts(IRenderedComponent<TradeRoutes> page)
    {
        return [.. FigureElements(page).Select(element => element.TextContent.Trim())];
    }

    /// <summary>
    /// Gives the texts of the two figures' number elements.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The route number and the problem number</returns>
    private static List<string> FigureNumbers(IRenderedComponent<TradeRoutes> page)
    {
        return [.. page.FindAll(".censio-route-summary .censio-summary-figure span.mud-typography-h5").Select(element => element.TextContent.Trim())];
    }

    /// <summary>
    /// Creates a set of trade routes.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="receiveSeconds">The receive time in seconds after the base time</param>
    /// <param name="routes">The routes</param>
    /// <returns>The set</returns>
    private static ContractTradeRoutes Message(Guid profileId, long receiveSeconds, params ContractTradeRoute[] routes)
    {
        return new ContractTradeRoutes
               {
                   Id = Guid.NewGuid(),
                   ProfileId = profileId,
                   ReceiveTime = _baseReceiveTime.AddSeconds(receiveSeconds),
                   Routes = routes
               };
    }

    /// <summary>
    /// Creates a route.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="name">The name</param>
    /// <param name="folder">The folder</param>
    /// <param name="counts">The major problems, minor problems, ships and lost ships</param>
    /// <param name="stations">The stations</param>
    /// <returns>The route</returns>
    private static ContractTradeRoute Route(int id, string name, string folder, (int Major, int Minor, int Ships, int Lost) counts, params ContractTradeRouteStation[] stations)
    {
        return new ContractTradeRoute
               {
                   Id = id,
                   Name = name,
                   Folder = folder,
                   MajorProblems = counts.Major,
                   MinorProblems = counts.Minor,
                   Ships = counts.Ships,
                   LostShips = counts.Lost,
                   Stations = stations
               };
    }

    /// <summary>
    /// Creates a station in area 0.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="islandId">The island ID</param>
    /// <returns>The station</returns>
    private static ContractTradeRouteStation Station(int sessionGuid, byte islandId)
    {
        return new ContractTradeRouteStation
               {
                   SessionGuid = sessionGuid,
                   IslandId = islandId,
                   AreaIndex = 0,
                   Loads = [],
                   Unloads = []
               };
    }

    /// <summary>
    /// Creates a station of the first island that loads and unloads goods.
    /// </summary>
    /// <param name="loads">The products loaded</param>
    /// <param name="unloads">The products unloaded</param>
    /// <returns>The station</returns>
    private static ContractTradeRouteStation GoodsStation(IReadOnlyList<int> loads, IReadOnlyList<int> unloads)
    {
        return new ContractTradeRouteStation
               {
                   SessionGuid = FirstSession,
                   IslandId = 1,
                   AreaIndex = 0,
                   Loads = loads,
                   Unloads = unloads
               };
    }

    /// <summary>
    /// Renders the page of the first profile as the body of the frame.
    /// </summary>
    /// <param name="builder">The render tree builder</param>
    private static void RenderPageBody(RenderTreeBuilder builder)
    {
        builder.OpenComponent<TradeRoutes>(0);
        builder.AddComponentParameter(1, nameof(TradeRoutes.Profile), _firstProfile.ToString());
        builder.CloseComponent();
    }

    /// <summary>
    /// Creates a tick with the listed island of the tests.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="receiveSeconds">The receive time in seconds</param>
    /// <returns>The tick</returns>
    private static ContractTick FirstSessionTick(Guid profileId, long receiveSeconds)
    {
        return PageTestHost.Tick(profileId, receiveSeconds, PageTestHost.Island(FirstSession, 1, FirstIslandName, PageTestHost.Entry(1, 1f, 1f, 0.5f, 3, 100f)));
    }

    /// <summary>
    /// Renders the page of a profile.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="profileId">The profile</param>
    /// <param name="language">The language shown</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<TradeRoutes> RenderPicked(PageTestHost host, Guid profileId, UiLanguage language)
    {
        return host.Render<TradeRoutes>(language, parameters => parameters.Add(tradeRoutes => tradeRoutes.Profile, profileId.ToString()));
    }

    /// <summary>
    /// Renders the page without a profile in its address.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<TradeRoutes> RenderUnpicked(PageTestHost host, UiLanguage language)
    {
        return host.Render<TradeRoutes>(language,
                                        _ =>
                                        {
                                        });
    }

    /// <summary>
    /// Gives the text of the page's tab title.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="page">The rendered page</param>
    /// <returns>The title</returns>
    private static string TabTitle(PageTestHost host, IRenderedComponent<TradeRoutes> page)
    {
        var content = page.FindComponent<PageTitle>().Instance.ChildContent ?? throw new AssertFailedException("The page title should have content");

        return PageTestHost.Text(host.Context.Render(content)).Trim();
    }

    /// <summary>
    /// Gives the cell texts of each body row, each with its runs of white space made one space.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The rows</returns>
    private static List<List<string>> Rows(IRenderedComponent<TradeRoutes> page)
    {
        return [.. page.FindAll("tbody tr").Select(row => row.QuerySelectorAll("td").Select(cell => Normalize(cell.TextContent)).ToList())];
    }

    /// <summary>
    /// Describes each body row as its cell texts joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The rows</returns>
    private static List<string> Describe(IRenderedComponent<TradeRoutes> page)
    {
        return [.. Rows(page).Select(cells => string.Join('|', cells))];
    }

    /// <summary>
    /// Gives the shown route names in row order.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The names</returns>
    private static List<string> RouteNames(IRenderedComponent<TradeRoutes> page)
    {
        return [.. Rows(page).Select(cells => cells[0])];
    }

    /// <summary>
    /// Describes the colours of the ships, lost ships, major and minor problems cells of each body row.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The colours joined by <c>|</c>, one line per row</returns>
    private static List<string> CountColours(IRenderedComponent<TradeRoutes> page)
    {
        return [.. page.FindAll("tbody tr").Select(row => string.Join('|', row.QuerySelectorAll("td").Skip(2).Take(4).Select(PageTestHost.Colour)))];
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
    /// Opens the address of the first profile's trade routes page at a route.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="routeId">The route ID</param>
    private static void NavigateToRoute(PageTestHost host, int routeId)
    {
        host.Context.Services.GetRequiredService<NavigationManager>().NavigateTo(string.Create(CultureInfo.InvariantCulture, $"profiles/{_firstProfile}/trade-routes#route-{routeId}"));
    }

    /// <summary>
    /// Describes each row by its route name, whether it is highlighted, its current mark and its ID.
    /// </summary>
    /// <param name="rows">The rows</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeHighlight(IReadOnlyList<IElement> rows)
    {
        return [.. rows.Select(row => $"{row.QuerySelector("td")!.TextContent.Trim()}|{(row.ClassList.Contains("censio-route-highlight") ? "highlighted" : string.Empty)}|{row.GetAttribute("aria-current")}|{row.GetAttribute("id")}")];
    }

    /// <summary>
    /// Replays the fixture through the message reader and the tick assembler and converts each tick and each set of trade
    /// routes as the Companion does, the trade routes with the stamp of their read.
    /// </summary>
    /// <returns>The contract messages in replay order</returns>
    private async Task<List<ContractMessage>> ReplayFixtureAsync()
    {
        var clock = new PipeReplayClock(DateTimeOffset.UnixEpoch);
        var stamp = DateTimeOffset.UnixEpoch;

        using var replay = new PipeReplayStream(File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Pipe", TradeRoutesFixture)), PipeReplaySpeed.Maximum, clock, TimeProvider.System);
        using var assembler = new PipeTickAssembler(new PipeMessageReader(replay), clock, (_, readStamp) => stamp = readStamp);

        var messages = new List<ContractMessage>();
        var result = await assembler.ReadAsync(TestContext.CancellationToken);

        while (result.Kind != PipeTickResultKind.EndOfStream)
        {
            AddConverted(messages, result, stamp);

            result = await assembler.ReadAsync(TestContext.CancellationToken);
        }

        return messages;
    }

    /// <summary>
    /// Stores ticks and trade routes in order.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="messages">The messages</param>
    /// <returns>A task that completes when every message is stored</returns>
    private async Task StoreAsync(PageTestHost host, List<ContractMessage> messages)
    {
        foreach (var message in messages)
        {
            await (message is ContractTick tick
                       ? host.StoreTicksAsync(tick)
                       : StoreRoutesAsync(host, (ContractTradeRoutes)message));
        }
    }

    /// <summary>
    /// Stores a set of trade routes and fails when it was not stored.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="routes">The set</param>
    /// <returns>A task that completes when the set is stored</returns>
    private async Task StoreRoutesAsync(PageTestHost host, ContractTradeRoutes routes)
    {
        var result = await host.State.StoreTradeRoutesAsync(routes, TestContext.CancellationToken);

        Assert.AreEqual(ServerStoreOutcome.Stored, result.Outcome, "The test trade routes should be stored");
    }

    /// <summary>
    /// Stores a set without routes of the first profile when asked to.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="store">Whether to store it</param>
    /// <returns>A task that completes when the set is stored, or at once</returns>
    private Task StoreEmptyRoutesAsync(PageTestHost host, bool store)
    {
        return store
                   ? StoreRoutesAsync(host, Message(_firstProfile, 5))
                   : Task.CompletedTask;
    }

    #endregion // Methods
}