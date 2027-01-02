using AngleSharp.Dom;

using Bunit;

using Censio.Contracts;
using Censio.Server.Components.Layout;
using Censio.Server.Components.Pages;
using Censio.Server.Data;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

using MudBlazor;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the start page <see cref="Home" />.
/// </summary>
[TestClass]
public sealed class HomeTests
{
    #region Constants

    /// <summary>
    /// The text of a figure without a value.
    /// </summary>
    private const string Dash = "–";

    /// <summary>
    /// The first session GUID of the tests.
    /// </summary>
    private const int FirstSession = 3245;

    /// <summary>
    /// The second session GUID of the tests.
    /// </summary>
    private const int SecondSession = 6627;

    /// <summary>
    /// The browser function that gives the UTC offset of an instant.
    /// </summary>
    private const string UtcOffsetMinutes = "censio.utcOffsetMinutes";

    /// <summary>
    /// The text of no data.
    /// </summary>
    private const string NoDataText = "No data yet. The pages fill once the Companion sends data.";

    /// <summary>
    /// The text of a running read.
    /// </summary>
    private const string LoadingText = "Loading…";

    /// <summary>
    /// The text of a failed read.
    /// </summary>
    private const string ReloadText = "The data cannot be read right now. Reload the page to try again.";

    /// <summary>
    /// The banner while no Companion is connected.
    /// </summary>
    private const string NotConnectedText = "The Companion is not connected.";

    /// <summary>
    /// The English address of the user guide's Companion section.
    /// </summary>
    private const string EnglishGuide = "https://github.com/LarsLaskowski/Censio/blob/main/docs/USER_GUIDE.md#companion";

    /// <summary>
    /// The German address of the user guide's Companion section.
    /// </summary>
    private const string GermanGuide = "https://github.com/LarsLaskowski/Censio/blob/main/docs/USER_GUIDE.md#companion-1";

    /// <summary>
    /// The English welcome sentence.
    /// </summary>
    private const string EnglishWelcome = "Censio shows the live state and the history of your Anno 117 game, sent by the Companion.";

    /// <summary>
    /// The German welcome sentence.
    /// </summary>
    private const string GermanWelcome = "Censio zeigt den aktuellen Stand und den Verlauf Ihres Anno-117-Spiels, gesendet vom Companion.";

    /// <summary>
    /// The English card descriptions, joined by <c>|</c>.
    /// </summary>
    private const string EnglishCardTexts = "Islands, buildings and goods of every region.|Find a good and see which islands produce or consume it.|Routes with their ships, stations and problems.";

    /// <summary>
    /// The German card descriptions, joined by <c>|</c>.
    /// </summary>
    private const string GermanCardTexts = "Inseln, Gebäude und Waren jeder Region.|Eine Ware finden und sehen, welche Inseln sie produzieren oder verbrauchen.|Routen mit ihren Schiffen, Stationen und Problemen.";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The identity of the first profile.
    /// </summary>
    private static readonly Guid _firstProfile = new("11111111-1111-4111-8111-111111111111");

    /// <summary>
    /// The identity of the second profile.
    /// </summary>
    private static readonly Guid _secondProfile = new("22222222-2222-4222-8222-222222222222");

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="HomeTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public HomeTests(TestContext testContext)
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
    /// The page shows the welcome sentence, the section heading and the card texts of the language, in the spec's order.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="welcome">The welcome sentence</param>
    /// <param name="heading">The section heading</param>
    /// <param name="cardTexts">The card descriptions joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(UiLanguage.English, EnglishWelcome, "Latest data", EnglishCardTexts)]
    [DataRow(UiLanguage.German, GermanWelcome, "Neueste Daten", GermanCardTexts)]
    public async Task HomeShowsFixedTextsInLanguage(UiLanguage language, string welcome, string heading, string cardTexts)
    {
        // Arrange
        await using var host = await CreateHostAsync();

        // Act
        var page = RenderHome(host, language);

        // Assert
        Assert.AreEqual(welcome, page.Find("h1 + p").TextContent.Trim(), "The welcome sentence should follow the heading");
        Assert.AreEqual(heading, page.Find("section h2").TextContent.Trim(), "The section should carry its heading");
        Assert.AreEqual(cardTexts, string.Join('|', page.FindAll(".censio-card p").Select(text => text.TextContent.Trim())), "The cards should carry their descriptions");
        Assert.AreEqual("H1|P|SECTION|DIV|P", Outline(page), "Heading, welcome, latest data, cards and version should follow each other");
    }

    /// <summary>
    /// Switching the language of the frame changes the start page's texts without a further read of the profile.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task HomeLanguageSwitchChangesTextsWithoutRead()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_firstProfile, StoredRead(CreateState(_firstProfile)));

        await using var host = await CreateHostAsync(source);

        await host.StoreTicksAsync(SingleTick(_firstProfile, 0, 3));

        var layout = host.Context.Render<MainLayout>(parameters => parameters.AddCascadingValue(UiTheme.Light)
                                                                             .AddCascadingValue(UiLanguage.English)
                                                                             .Add(component => component.Body, RenderHomeBody));

        await layout.WaitForAssertionAsync(() => Assert.HasCount(4, layout.FindAll(".censio-summary-figure"), "The page should show the figures"), PageTestHost.WaitBound);

        // Act
        await layout.Find("button[aria-label='Language']").ClickAsync(new MouseEventArgs());
        await layout.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == "Deutsch").ClickAsync(new MouseEventArgs());

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreEqual(GermanWelcome, layout.Find("h1 + p").TextContent.Trim(), "The welcome sentence should be German"), PageTestHost.WaitBound);
        Assert.AreEqual("Neueste Daten", layout.Find("section h2").TextContent.Trim(), "The section heading should be German");
        Assert.AreEqual(GermanCardTexts, string.Join('|', layout.FindAll(".censio-card p").Select(text => text.TextContent.Trim())), "The card texts should be German");
        Assert.HasCount(1, source.Reads, "The language switch should not read the profile again");
    }

    /// <summary>
    /// Without a profile the page shows the banner, the no-data text and the user guide link of the language, and
    /// neither a name, an as-of line nor a figure.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="noData">The no-data text</param>
    /// <param name="linkText">The text of the link</param>
    /// <param name="address">The address of the link</param>
    /// <param name="asOfPrefix">The start of the as-of line</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, NoDataText, "How to set up the Companion", EnglishGuide, "As of")]
    [DataRow(UiLanguage.German, "Noch keine Daten. Die Seiten füllen sich, sobald der Companion Daten sendet.", "So richten Sie den Companion ein", GermanGuide, "Stand:")]
    public async Task HomeWithoutProfileShowsNoDataTextAndGuideLink(UiLanguage language, string noData, string linkText, string address, string asOfPrefix)
    {
        // Arrange
        await using var host = await CreateHostAsync();

        // Act
        var page = RenderHome(host, language);

        // Assert
        var link = page.Find("section a.censio-guide-link");

        Assert.Contains(noData, page.Find("section").TextContent, "The section should show the no-data text");
        Assert.AreEqual(linkText, link.TextContent.Trim(), "The guide link should carry its text");
        Assert.AreEqual(address, link.GetAttribute("href"), "The guide link should lead to the Companion section");
        Assert.HasCount(1, page.FindAll("section .mud-alert"), "The section should show the Companion banner");
        Assert.IsEmpty(page.FindAll(".censio-start-profile"), "The page should show no profile name");
        Assert.DoesNotContain(asOfPrefix, page.Find("section").TextContent, "The page should show no as-of line");
        Assert.IsEmpty(page.FindAll(".censio-summary-figure"), "The page should show no figure");
    }

    /// <summary>
    /// A profile without a tick counts as no data.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task HomeProfileWithoutTickShowsNoData()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await host.StoreProfileAsync(_firstProfile, "Profile one");

        // Act
        var page = RenderHome(host, UiLanguage.English);

        // Assert
        AssertNoData(page);
    }

    /// <summary>
    /// A profile none of whose ticks carried an island counts as no data.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task HomeTickWithoutIslandShowsNoData()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await host.StoreTicksAsync(PageTestHost.Tick(_firstProfile, 0));

        // Act
        var page = RenderHome(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => AssertNoData(page), PageTestHost.WaitBound);
    }

    /// <summary>
    /// The no-data state keeps the user guide link while a Companion is connected.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task HomeConnectedCompanionWithoutDataKeepsGuideLink()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        host.State.SetCompanionConnected();

        // Act
        var page = RenderHome(host, UiLanguage.English);

        // Assert
        Assert.IsEmpty(page.FindAll(".mud-alert"), "A connected Companion should show no banner");
        AssertNoData(page);
    }

    /// <summary>
    /// With data the page shows the newest profile's name, the as-of line of its latest tick and the totals of the region
    /// overview.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task HomeShowsNewestProfileWithAsOfAndFigures()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await host.StoreProfileAsync(_firstProfile, "Older profile");
        await host.StoreTicksAsync(SingleTick(_firstProfile, 0, 100));
        await host.StoreProfileAsync(_secondProfile, "Newer profile");

        // Buildings 3 + 2 + 4 + 5 = 14; goods in deficit: one in each of the three islands = 3
        await host.StoreTicksAsync(PageTestHost.Tick(_secondProfile,
                                                     10,
                                                     PageTestHost.Island(FirstSession, 1, "Isle A", PageTestHost.Entry(1, 1f, 1f, -1f, 3, 100f), PageTestHost.Entry(2, 1f, 1f, 0.5f, 2, 100f)),
                                                     PageTestHost.Island(FirstSession, 2, "Isle B", PageTestHost.Entry(1, 1f, 1f, -2f, 4, 100f)),
                                                     PageTestHost.Island(SecondSession, 1, "Isle C", PageTestHost.Entry(1, 1f, 1f, -1f, 5, 100f))));

        // Act
        var page = RenderHome(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("2|Regions", "3|Islands", "14|Buildings", "3|Goods in deficit"), Figures(page), "The figures should be the totals of the newest profile"), PageTestHost.WaitBound);
        Assert.AreEqual("Newer profile", page.Find("section .censio-start-profile").TextContent.Trim(), "The name of the newest profile should show");
        await page.WaitForAssertionAsync(() => Assert.Contains("As of 2026-11-13 13:00", page.Find("section").TextContent, "The as-of line of the latest tick should show"), PageTestHost.WaitBound);
        Assert.IsEmpty(page.FindAll("a.censio-guide-link"), "The guide link should not show with data");
    }

    /// <summary>
    /// A profile without a name, or with the name of another, is shown as the profile switch shows it.
    /// </summary>
    /// <param name="name">The name of both profiles, or <see langword="null" /> for unnamed ones</param>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The shown name of the newest profile</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(null, UiLanguage.English, "Unnamed profile (22222222)")]
    [DataRow("Twin", UiLanguage.English, "Twin (22222222)")]
    [DataRow(null, UiLanguage.German, "Unbenanntes Profil (22222222)")]
    public async Task HomeUnnamedProfileShowsNameOfProfileSwitch(string? name, UiLanguage language, string expected)
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreProfileAndTickAsync(host, _firstProfile, name, 0);
        await StoreProfileAndTickAsync(host, _secondProfile, name, 10);

        // Act
        var page = RenderHome(host, language);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreEqual(expected, page.Find("section .censio-start-profile").TextContent.Trim(), "The name should be the profile switch's"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A latest tick with values for no island shows a dash for buildings and goods in deficit and keeps the counts.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task HomeTickWithoutValuesShowsDashNotZero()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await host.StoreTicksAsync(PageTestHost.Tick(_firstProfile,
                                                     0,
                                                     PageTestHost.Island(FirstSession, 1, "Isle A"),
                                                     PageTestHost.Island(SecondSession, 1, "Isle B")));

        // Act
        var page = RenderHome(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("2|Regions", "2|Islands", Dash + "|Buildings", Dash + "|Goods in deficit"), Figures(page), "Missing values should show a dash, never zero"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// In every state the page shows three cards, each one link with the icon, name and address of its navigation entry.
    /// </summary>
    /// <param name="state">The state of the latest data</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow("none")]
    [DataRow("data")]
    [DataRow("failed")]
    [DataRow("loading")]
    public async Task HomeShowsCardsWithLinksOfNavigation(string state)
    {
        // Arrange
        using var source = CreateSource(state);

        await using var host = await CreateHostAsync(source);

        await StoreForStateAsync(host, state);

        var icons = new[] { Icons.Material.Filled.Map, Icons.Material.Filled.Search, Icons.Material.Filled.DirectionsBoat }.Select(icon => IconContent(host, icon)).ToList();

        // Act
        var page = RenderHome(host, UiLanguage.English);

        // Assert
        var cards = page.FindAll(".censio-cards a.censio-card");

        Assert.AreSequenceEqual(PageTestHost.Expect("/regions|Regions", "/goods|Goods", "/trade-routes|Trade routes"), [.. cards.Select(card => $"{card.GetAttribute("href")}|{card.QuerySelector("h2")?.TextContent.Trim()}")], "Each card should lead to the page of its navigation entry");
        Assert.AreSequenceEqual(icons, [.. cards.Select(card => card.QuerySelector("svg")?.InnerHtml ?? string.Empty)], "Each card should show the icon of its navigation entry");
        Assert.IsEmpty(page.FindAll(".censio-card a"), "A card should be a single link");
        source.ReleaseReads();
    }

    /// <summary>
    /// The goods in deficit leave out a deficit the trade routes cover.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task HomeCountsOnlyUncoveredDeficits()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await host.StoreTicksAsync(PageTestHost.Tick(_firstProfile,
                                                     0,
                                                     PageTestHost.Island(CoverageScenario.Session, 1, "Isle A", PageTestHost.Entry(CoverageScenario.Good, 1f, 2f, -1f, 1, 100f)),
                                                     PageTestHost.Island(CoverageScenario.Session, 2, "Isle B", PageTestHost.Entry(CoverageScenario.Good, 5f, 1f, 2f, 1, 100f)),
                                                     PageTestHost.Island(SecondSession, 1, "Isle C", PageTestHost.Entry(CoverageScenario.Good, 1f, 2f, -1f, 1, 100f))));
        await CoverageScenario.StoreRouteAsync(host, _firstProfile);

        // Act
        var page = RenderHome(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("1|Goods in deficit", Figures(page), "Only the deficit no route covers should count"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// An open start page follows a new set of trade routes and a new tick that change what is covered.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    public async Task HomeFollowsTradeRoutesAndTick()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await host.StoreTicksAsync(CoverageScenario.Tick(_firstProfile, 0, 2f));

        var page = RenderHome(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.Contains("1|Goods in deficit", Figures(page), "Without routes the deficit should count"), PageTestHost.WaitBound);

        // Act
        await CoverageScenario.StoreRouteAsync(host, _firstProfile);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("0|Goods in deficit", Figures(page), "The new routes should cover the deficit"), PageTestHost.WaitBound);

        await host.StoreTicksAsync(CoverageScenario.Tick(_firstProfile, 10, 0.5f));

        await page.WaitForAssertionAsync(() => Assert.Contains("1|Goods in deficit", Figures(page), "The new tick should end the coverage"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Without trade routes every deficit counts, although another island has a surplus of the good.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task HomeWithoutTradeRoutesCountsEveryDeficit()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await host.StoreTicksAsync(CoverageScenario.Tick(_firstProfile, 0, 2f));

        // Act
        var page = RenderHome(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains("1|Goods in deficit", Figures(page), "Without routes the deficit should count"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A new tick of the newest profile updates the figures of an open page.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task HomeTickOfNewestProfileUpdatesFigures()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await host.StoreTicksAsync(SingleTick(_firstProfile, 0, 3));

        var page = RenderHome(host, UiLanguage.English);

        await WaitForBuildingsAsync(page, "3");

        // Act
        await host.StoreTicksAsync(SingleTick(_firstProfile, 10, 8));

        // Assert
        await WaitForBuildingsAsync(page, "8");
    }

    /// <summary>
    /// A tick that makes another profile the newest moves the open page to that profile.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task HomeFollowsNewestProfile()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreProfileAndTickAsync(host, _firstProfile, "Profile one", 0);

        var page = RenderHome(host, UiLanguage.English);

        await WaitForNameAsync(page, "Profile one");

        await host.StoreProfileAsync(_secondProfile, "Profile two");

        // Act
        await host.StoreTicksAsync(SingleTick(_secondProfile, 10, 7));

        // Assert
        await WaitForNameAsync(page, "Profile two");
        await WaitForBuildingsAsync(page, "7");
    }

    /// <summary>
    /// The first tick replaces the no-data text of an open page.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task HomeFirstTickReplacesNoDataText()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        var page = RenderHome(host, UiLanguage.English);

        AssertNoData(page);

        // Act
        await host.StoreTicksAsync(SingleTick(_firstProfile, 0, 3));

        // Assert
        await WaitForBuildingsAsync(page, "3");
        Assert.DoesNotContain(NoDataText, page.Find("section").TextContent, "The no-data text should be gone");
        Assert.IsEmpty(page.FindAll("a.censio-guide-link"), "The guide link should be gone");
    }

    /// <summary>
    /// Deleting the shown profile shows the next newest one, and deleting that one the no-data state.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task HomeDeletedProfileShowsNextProfileThenNoData()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreProfileAndTickAsync(host, _firstProfile, "Profile one", 0);
        await StoreProfileAndTickAsync(host, _secondProfile, "Profile two", 10);

        var page = RenderHome(host, UiLanguage.English);
        var retention = host.Context.Services.GetRequiredService<HistoryRetention>();

        await WaitForNameAsync(page, "Profile two");

        // Act
        await retention.DeleteProfileAsync(_secondProfile, TestContext.CancellationToken);
        await WaitForNameAsync(page, "Profile one");
        await retention.DeleteProfileAsync(_firstProfile, TestContext.CancellationToken);

        // Assert
        await page.WaitForAssertionAsync(() => AssertNoData(page), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A Companion notice changes the banner of the open page without a read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task HomeCompanionNoticeChangesBannerWithoutRead()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_firstProfile, StoredRead(CreateState(_firstProfile)));

        await using var host = await CreateHostAsync(source);

        await host.StoreTicksAsync(SingleTick(_firstProfile, 0, 3));

        var page = RenderHome(host, UiLanguage.English);

        await WaitForBuildingsAsync(page, "3");

        Assert.AreEqual(NotConnectedText, page.Find("section .mud-alert").TextContent.Trim(), "The page should start with the banner of no Companion");

        // Act
        host.State.SetCompanionConnected();

        // Assert
        await page.WaitForAssertionAsync(() => Assert.IsEmpty(page.FindAll(".mud-alert"), "The banner should go once the Companion is connected"), PageTestHost.WaitBound);
        Assert.HasCount(1, source.Reads, "The Companion notice should not read the profile");
    }

    /// <summary>
    /// A failed read shows the banner and the reload text, without figures or guide link, and keeps the rest of the page.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task HomeReadFailureShowsReloadTextAndKeepsRestOfPage()
    {
        // Arrange
        using var source = CreateSource("failed");

        await using var host = await CreateHostAsync(source);

        await StoreForStateAsync(host, "failed");

        // Act
        var page = RenderHome(host, UiLanguage.English);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(ReloadText, page.Find("section").TextContent, "A failed read should show the reload text"), PageTestHost.WaitBound);
        Assert.HasCount(1, page.FindAll("section .mud-alert"), "The banner should show");
        AssertNoFiguresNameOrLink(page);
        AssertRestOfPage(page);
    }

    /// <summary>
    /// A later tick does not change a failed page.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task HomeReadFailureIsNotRetriedOnTick()
    {
        // Arrange
        using var source = CreateSource("failed");

        await using var host = await CreateHostAsync(source);

        await StoreForStateAsync(host, "failed");

        var page = RenderHome(host, UiLanguage.English);

        await page.WaitForAssertionAsync(() => Assert.Contains(ReloadText, page.Find("section").TextContent, "A failed read should show the reload text"), PageTestHost.WaitBound);

        // Act
        await host.StoreTicksAsync(SingleTick(_firstProfile, 10, 8));
        host.State.SetCompanionConnected();

        // Assert
        await page.WaitForAssertionAsync(() => Assert.IsEmpty(page.FindAll(".mud-alert"), "The banner should still follow the Companion"), PageTestHost.WaitBound);
        Assert.Contains(ReloadText, page.Find("section").TextContent, "The reload text should stay");
        Assert.HasCount(1, source.Reads, "A failed page should not read again");
    }

    /// <summary>
    /// The guide link opens in a new tab and sends no referrer.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task HomeGuideLinkSendsNoReferrer()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        // Act
        var page = RenderHome(host, UiLanguage.English);

        // Assert
        var link = page.Find("a.censio-guide-link");

        Assert.AreEqual("noopener noreferrer", link.GetAttribute("rel"), "The link should send no referrer and give no handle on the page");
        Assert.AreEqual("_blank", link.GetAttribute("target"), "The link should open in a new tab");
    }

    /// <summary>
    /// Outside the banner the page's new elements use only the primary palette text class, the cards are papers, and no
    /// element sets a colour in a style.
    /// </summary>
    /// <param name="hasData">Whether a tick is stored</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC11")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task HomeNewElementsUseCoveredColourClasses(bool hasData)
    {
        // Arrange
        await using var host = await CreateHostAsync();

        await StoreForStateAsync(host, hasData ? "data" : "none");

        // Act
        var page = RenderHome(host, UiLanguage.English);

        // Assert
        var elements = OutsideBanner(page);

        Assert.HasCount(3, page.FindAll(".censio-card.mud-paper"), "Each card should be a paper");
        Assert.HasCount(3, page.FindAll(".censio-card svg.mud-primary-text"), "Each card icon should use the primary colour");
        Assert.AreSequenceEqual(PageTestHost.Expect("mud-primary-text"), PaletteTextClasses(elements), "Only the primary palette text class should be used");
        Assert.IsEmpty(elements.Where(element => element.GetAttribute("style")?.Contains("color", StringComparison.OrdinalIgnoreCase) == true), "No element should set a colour");
    }

    /// <summary>
    /// While the first read runs, only the latest data shows the loading text; then the figures appear.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC13")]
    public async Task HomeWaitingReadShowsLoadingOnlyInLatestData()
    {
        // Arrange
        using var source = CreateSource("loading");

        await using var host = await CreateHostAsync(source);

        await StoreForStateAsync(host, "loading");

        // Act
        var page = RenderHome(host, UiLanguage.English);

        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(LoadingText, page.Find("section").TextContent, "The latest data should show the loading text"), PageTestHost.WaitBound);
        AssertNoFiguresNameOrLink(page);
        AssertRestOfPage(page);

        source.ReleaseReads();

        await WaitForBuildingsAsync(page, "3");
    }

    /// <summary>
    /// A profile that vanishes before its read shows the loading text, never <c>Not found.</c>, until the deletion's
    /// notice brings the no-data state.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC13")]
    public async Task HomeVanishedProfileShowsLoadingNotNotFound()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        await using var host = await CreateHostAsync(source);

        await host.StoreTicksAsync(SingleTick(_firstProfile, 0, 3));

        // Act
        var page = RenderHome(host, UiLanguage.English);

        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        // Assert
        await page.WaitForAssertionAsync(() => Assert.Contains(LoadingText, page.Find("section").TextContent, "The page should show the loading text"), PageTestHost.WaitBound);
        Assert.DoesNotContain("Not found.", PageTestHost.Text(page), "The page should never show the not-found text");
        AssertNoFiguresNameOrLink(page);

        await host.Context.Services.GetRequiredService<HistoryRetention>().DeleteProfileAsync(_firstProfile, TestContext.CancellationToken);

        await page.WaitForAssertionAsync(() => AssertNoData(page), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Creates a tick with one island of one entry without deficit.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <param name="receiveSeconds">The receive time in seconds</param>
    /// <param name="buildings">The building count</param>
    /// <returns>The tick</returns>
    private static ContractTick SingleTick(Guid profileId, long receiveSeconds, int buildings)
    {
        return PageTestHost.Tick(profileId, receiveSeconds, PageTestHost.Island(FirstSession, 1, "Isle A", PageTestHost.Entry(1, 1f, 1f, 0.5f, buildings, 100f)));
    }

    /// <summary>
    /// Creates a state of a profile with one island of three buildings.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <returns>The state</returns>
    private static StoredProfileState CreateState(Guid profileId)
    {
        return new StoredProfileState
               {
                   LatestTradeRoutes = null,
                   Profile = new StoredProfile
                             {
                                 Id = profileId,
                                 Name = "Profile one"
                             },
                   LatestTick = SingleTick(profileId, 0, 3),
                   Islands = []
               };
    }

    /// <summary>
    /// Gives a successful read of a state.
    /// </summary>
    /// <param name="state">The state</param>
    /// <returns>The read</returns>
    private static ProfileStateRead StoredRead(StoredProfileState state)
    {
        return new ProfileStateRead
               {
                   State = state,
                   Failure = null
               };
    }

    /// <summary>
    /// Creates the fake source of a state of the latest data: held reads for <c>loading</c>, a failing read for
    /// <c>failed</c>, otherwise a stored state.
    /// </summary>
    /// <param name="state">The state of the latest data</param>
    /// <returns>The source</returns>
    private static FakeProfileStateSource CreateSource(string state)
    {
        var source = new FakeProfileStateSource(state == "loading");

        source.Store(_firstProfile,
                     state == "failed"
                         ? new ProfileStateRead
                           {
                               State = null,
                               Failure = new SqliteException("test read failure", 1)
                           }
                         : StoredRead(CreateState(_firstProfile)));

        return source;
    }

    /// <summary>
    /// Stores a tick in the state, unless the state of the latest data is <c>none</c>.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="state">The state of the latest data</param>
    /// <returns>A task that completes when the tick is stored</returns>
    private static async Task StoreForStateAsync(PageTestHost host, string state)
    {
        if (state != "none")
        {
            await host.StoreTicksAsync(SingleTick(_firstProfile, 0, 3));
        }
    }

    /// <summary>
    /// Stores a profile, when it has a name, and a tick of three buildings.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="profileId">The profile identity</param>
    /// <param name="name">The name, or <see langword="null" /></param>
    /// <param name="receiveSeconds">The receive time in seconds</param>
    /// <returns>A task that completes when both are stored</returns>
    private static async Task StoreProfileAndTickAsync(PageTestHost host, Guid profileId, string? name, long receiveSeconds)
    {
        if (name is not null)
        {
            await host.StoreProfileAsync(profileId, name);
        }

        await host.StoreTicksAsync(SingleTick(profileId, receiveSeconds, 3));
    }

    /// <summary>
    /// Renders the start page.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <returns>The rendered page</returns>
    private static IRenderedComponent<Home> RenderHome(PageTestHost host, UiLanguage language)
    {
        return host.Render<Home>(language,
                                 _ =>
                                 {
                                 });
    }

    /// <summary>
    /// Renders the start page as the body of the frame.
    /// </summary>
    /// <param name="builder">The render tree builder</param>
    private static void RenderHomeBody(RenderTreeBuilder builder)
    {
        builder.OpenComponent<Home>(0);
        builder.CloseComponent();
    }

    /// <summary>
    /// Gives the drawing of an icon as a rendered element shows it.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="icon">The icon</param>
    /// <returns>The content of the icon's drawing</returns>
    private static string IconContent(PageTestHost host, string icon)
    {
        return host.Context.Render<MudIcon>(parameters => parameters.Add(component => component.Icon, icon)).Find("svg").InnerHtml;
    }

    /// <summary>
    /// Describes each figure block as its value and label joined by <c>|</c>.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The figures</returns>
    private static List<string> Figures(IRenderedComponent<Home> page)
    {
        return [.. page.FindAll(".censio-start-figures .censio-summary-figure").Select(figure => string.Join('|', figure.Children.Select(part => part.TextContent.Trim())))];
    }

    /// <summary>
    /// Gives the tags of the page's top-level elements, the page title left out.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The tags joined by <c>|</c></returns>
    private static string Outline(IRenderedComponent<Home> page)
    {
        return string.Join('|', page.Nodes.OfType<IElement>().Select(element => element.TagName));
    }

    /// <summary>
    /// Gives the elements of the page outside the banner.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <returns>The elements</returns>
    private static List<IElement> OutsideBanner(IRenderedComponent<Home> page)
    {
        return [.. page.FindAll("*").Where(element => element.Closest(".mud-alert") is null)];
    }

    /// <summary>
    /// Gives the distinct palette text classes of elements.
    /// </summary>
    /// <param name="elements">The elements</param>
    /// <returns>The classes</returns>
    private static List<string> PaletteTextClasses(IEnumerable<IElement> elements)
    {
        return [.. elements.SelectMany(element => element.ClassList).Where(name => name.StartsWith("mud-", StringComparison.Ordinal) && name.EndsWith("-text", StringComparison.Ordinal)).Distinct()];
    }

    /// <summary>
    /// Asserts that the page shows the no-data state.
    /// </summary>
    /// <param name="page">The rendered page</param>
    private static void AssertNoData(IRenderedComponent<Home> page)
    {
        Assert.Contains(NoDataText, page.Find("section").TextContent, "The section should show the no-data text");
        Assert.AreEqual(EnglishGuide, page.Find("section a.censio-guide-link").GetAttribute("href"), "The section should show the guide link");
        Assert.IsEmpty(page.FindAll(".censio-start-profile"), "The page should show no profile name");
        Assert.IsEmpty(page.FindAll(".censio-summary-figure"), "The page should show no figure");
    }

    /// <summary>
    /// Asserts that the page shows no figure, no name and no guide link.
    /// </summary>
    /// <param name="page">The rendered page</param>
    private static void AssertNoFiguresNameOrLink(IRenderedComponent<Home> page)
    {
        Assert.IsEmpty(page.FindAll(".censio-summary-figure"), "The page should show no figure");
        Assert.IsEmpty(page.FindAll(".censio-start-profile"), "The page should show no profile name");
        Assert.IsEmpty(page.FindAll("a.censio-guide-link"), "The page should show no guide link");
    }

    /// <summary>
    /// Asserts that the heading, the welcome sentence, the cards and the version line are there.
    /// </summary>
    /// <param name="page">The rendered page</param>
    private static void AssertRestOfPage(IRenderedComponent<Home> page)
    {
        Assert.AreEqual("Censio", page.Find("h1").TextContent.Trim(), "The heading should stay");
        Assert.AreEqual(EnglishWelcome, page.Find("h1 + p").TextContent.Trim(), "The welcome sentence should stay");
        Assert.HasCount(3, page.FindAll("a.censio-card"), "The cards should stay");
        Assert.AreEqual($"Version {ProductVersion.Read(typeof(Program).Assembly)}", page.FindAll("p")[^1].TextContent.Trim(), "The version line should stay last");
    }

    /// <summary>
    /// Waits until the page shows a name.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="name">The name</param>
    /// <returns>A task that completes when the name shows</returns>
    private static async Task WaitForNameAsync(IRenderedComponent<Home> page, string name)
    {
        await page.WaitForAssertionAsync(() => Assert.AreEqual(name, page.Find("section .censio-start-profile").TextContent.Trim(), "The page should show the profile's name"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Waits until the page shows a number of buildings.
    /// </summary>
    /// <param name="page">The rendered page</param>
    /// <param name="buildings">The number</param>
    /// <returns>A task that completes when the number shows</returns>
    private static async Task WaitForBuildingsAsync(IRenderedComponent<Home> page, string buildings)
    {
        await page.WaitForAssertionAsync(() => Assert.Contains(buildings + "|Buildings", Figures(page), "The page should show the buildings"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Creates a host whose browser reports an offset of one hour.
    /// </summary>
    /// <param name="source">The fake source, or <see langword="null" /> for the state</param>
    /// <returns>The host</returns>
    private async Task<PageTestHost> CreateHostAsync(FakeProfileStateSource? source = null)
    {
        var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        host.Context.JSInterop.Setup<int>(UtcOffsetMinutes, _ => true).SetResult(60);

        return host;
    }

    #endregion // Methods
}