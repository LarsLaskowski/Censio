using Bunit;
using Bunit.TestDoubles;

using Censio.Contracts;
using Censio.Server.Components;
using Censio.Server.Components.Pages;
using Censio.Server.Data;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the region groups of the navigation, rendered through the router with real pages.
/// </summary>
[TestClass]
public sealed class RegionNavigationTests
{
    #region Constants

    /// <summary>
    /// The smallest session of <c>Latium</c>.
    /// </summary>
    private const int Latium = 3245;

    /// <summary>
    /// The other session of <c>Latium</c>.
    /// </summary>
    private const int SecondLatium = 6627;

    /// <summary>
    /// The session of <c>Albion</c>.
    /// </summary>
    private const int Albion = 700;

    /// <summary>
    /// The session of the other profile.
    /// </summary>
    private const int OtherSession = 800;

    /// <summary>
    /// A further session.
    /// </summary>
    private const int NewSession = 900;

    /// <summary>
    /// The identity of the profile of the tests.
    /// </summary>
    private const string ProfileText = "11111111-1111-4111-8111-111111111111";

    /// <summary>
    /// The identity of the other profile.
    /// </summary>
    private const string OtherText = "22222222-2222-4222-8222-222222222222";

    /// <summary>
    /// The identity of a third profile.
    /// </summary>
    private const string ThirdText = "33333333-3333-4333-8333-333333333333";

    /// <summary>
    /// The addresses of the profile start with this.
    /// </summary>
    private const string Base = "/profiles/" + ProfileText;

    /// <summary>
    /// The addresses of the other profile start with this.
    /// </summary>
    private const string OtherBase = "/profiles/" + OtherText;

    /// <summary>
    /// The overview of the profile.
    /// </summary>
    private const string Overview = Base + "/regions";

    /// <summary>
    /// The text of an address that names nothing.
    /// </summary>
    private const string NotFoundText = "Not found.";

    /// <summary>
    /// The text of a failed read.
    /// </summary>
    private const string ReadFailedText = "The data cannot be read right now.";

    /// <summary>
    /// The groups of the profile with the catalog, all closed.
    /// </summary>
    private const string Closed = "Albion|false,Latium|false";

    /// <summary>
    /// The groups of the profile with the catalog, <c>Latium</c> open.
    /// </summary>
    private const string LatiumOpen = "Albion|false,Latium|true";

    /// <summary>
    /// The groups of the profile without a catalog, all closed.
    /// </summary>
    private const string ClosedSessions = "Region 3245|false,Region 6627|false,Region 700|false";

    /// <summary>
    /// The entries of the frame without region groups.
    /// </summary>
    private const string FrameEntries = "Home|Regions|Goods|Trade routes";

    /// <summary>
    /// How long a test waits for something that must not happen.
    /// </summary>
    private const int NegativeWaitMilliseconds = 200;

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The profile of the tests.
    /// </summary>
    private static readonly Guid _profile = new(ProfileText);

    /// <summary>
    /// The other profile.
    /// </summary>
    private static readonly Guid _otherProfile = new(OtherText);

    /// <summary>
    /// The third profile.
    /// </summary>
    private static readonly Guid _thirdProfile = new(ThirdText);

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RegionNavigationTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public RegionNavigationTests(TestContext testContext)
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
    /// The navigation lists between <c>Regions</c> and <c>Goods</c> one group for each region of the overview, with its
    /// names as text and in its order.
    /// </summary>
    /// <param name="catalog">The kind of catalog stored</param>
    /// <param name="expected">The names of the groups joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow("regions", "Albion|Latium")]
    [DataRow("none", "Region 3245|Region 6627|Region 700")]
    [DataRow("equal", "Latium (900001)|Latium (900002)")]
    [DataRow("markup", "<b>Albion</b> & co|Latium")]
    public async Task RegionNavigationListsRegionsOfOverviewInItsOrder(string catalog, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreCatalogKindAsync(host, catalog);
        await StoreProfileDataAsync(host);

        // Act
        var routes = Open(host, Overview);

        // Assert
        var entries = $"Home|Regions|{expected}|Goods|Trade routes";

        await routes.WaitForAssertionAsync(() => Assert.AreEqual(entries, EntryTexts(routes), "The groups should stand between Regions and Goods, closed, in the overview's order"), PageTestHost.WaitBound);
        await routes.WaitForAssertionAsync(() => Assert.AreEqual(expected, OverviewNames(routes), "The groups should carry the names of the overview"), PageTestHost.WaitBound);

        Assert.IsEmpty(routes.FindAll(".censio-nav-region b"), "A region name should not be rendered as markup");
    }

    /// <summary>
    /// An open group holds the five entries in their order, each leading to the page of the region's smallest session and
    /// the shown profile, in the language shown.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="texts">The texts of the entries joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(UiLanguage.English, "Islands|Goods balance|Efficiency|Economics|Workforce")]
    [DataRow(UiLanguage.German, "Inseln|Warenbilanz|Effizienz|Wirtschaft|Arbeitskräfte")]
    public async Task RegionNavigationGroupHoldsFiveEntriesWithTextsAndLinks(UiLanguage language, string texts)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreCatalogKindAsync(host, "regions");
        await StoreProfileDataAsync(host);

        var region = $"{Base}/sessions/{Latium}";
        var expected = PageTestHost.Expect(region, region + "/balance", region + "/efficiency", region + "/economics", region + "/workforce");

        // Act
        var routes = Open(host, $"{Base}/sessions/{SecondLatium}/balance", language);

        // Assert
        await routes.WaitForAssertionAsync(() => Assert.AreEqual(texts, string.Join('|', routes.FindAll(".censio-nav-region a.mud-nav-link").Select(link => link.TextContent.Trim())), "The group should hold the five entries in order"), PageTestHost.WaitBound);

        Assert.AreSequenceEqual(expected, [.. routes.FindAll(".censio-nav-region a").Select(link => link.GetAttribute("href") ?? string.Empty)], "Each entry should lead to the page of the region's smallest session");
    }

    /// <summary>
    /// Every link and button of the navigation takes the focus ring inside its own edge, where the drawer does not clip it.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task RegionNavigationFocusRingLiesInsideEveryEntry()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreCatalogKindAsync(host, "regions");
        await StoreProfileDataAsync(host);

        // Act
        var routes = Open(host, $"{Base}/sessions/{SecondLatium}/balance");

        // Assert
        await routes.WaitForAssertionAsync(() => Assert.HasCount(5, routes.FindAll(".censio-nav-region a"), "The open group should show its entries"), PageTestHost.WaitBound);

        Assert.IsEmpty(routes.FindAll(".mud-drawer a:not(.mud-nav-link), .mud-drawer button:not(.mud-nav-link)"), "Every control of the navigation should carry the class the ring's rule selects");
        Assert.MatchesRegex(@"\.censio-frame \.mud-nav-link:focus-visible\s*\{\s*outline-offset:\s*-2px;\s*\}", RepositoryDocument.Read("src/Censio.Server/wwwroot/css/censio.css"), "The ring should lie inside the entry's edge");
    }

    /// <summary>
    /// On the pages of a region exactly one group entry is marked, the one of the page shown, whichever session of the
    /// region the address names.
    /// </summary>
    /// <param name="path">The path of the page after the profile</param>
    /// <param name="marked">The path of the marked entry after the profile</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow("/sessions/3245", "/sessions/3245")]
    [DataRow("/sessions/6627", "/sessions/3245")]
    [DataRow("/sessions/6627/balance", "/sessions/3245/balance")]
    [DataRow("/sessions/3245/efficiency", "/sessions/3245/efficiency")]
    [DataRow("/sessions/6627/economics", "/sessions/3245/economics")]
    [DataRow("/sessions/3245/workforce", "/sessions/3245/workforce")]
    [DataRow("/islands/6627/1/0", "/sessions/3245")]
    [DataRow("/islands/3245/1/0/goods/1", "/sessions/3245")]
    public async Task RegionNavigationMarksOneEntryOfShownPage(string path, string marked)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreCatalogKindAsync(host, "regions");
        await StoreProfileDataAsync(host);

        var routes = Open(host, Base + path);

        await WaitForGroupsAsync(routes, LatiumOpen);

        // Act
        await ClickGroupAsync(routes, "Albion");

        // Assert
        await WaitForGroupsAsync(routes, "Albion|true,Latium|true");

        Assert.AreEqual(Mark(Base + marked), Marked(routes), "Exactly the entry of the page shown should be marked");
    }

    /// <summary>
    /// On a first load the group of the address's region is open and all others are closed.
    /// </summary>
    /// <param name="path">The path of the page after the profile</param>
    /// <param name="expected">The groups</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow("/sessions/6627/workforce", LatiumOpen)]
    [DataRow("/sessions/700", "Albion|true,Latium|false")]
    [DataRow("/regions", Closed)]
    public async Task RegionNavigationFirstLoadOpensGroupOfAddressOnly(string path, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreCatalogKindAsync(host, "regions");
        await StoreProfileDataAsync(host);

        // Act
        var routes = Open(host, Base + path);

        // Assert
        await WaitForGroupsAsync(routes, expected);
    }

    /// <summary>
    /// A region's name is a button that opens and closes its group without a change of the address, and leaves the other
    /// groups.
    /// </summary>
    /// <param name="clicks">The number of clicks</param>
    /// <param name="expected">The groups after the clicks</param>
    /// <param name="entries">The number of entries of the groups after the clicks</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(1, LatiumOpen, 5)]
    [DataRow(2, Closed, 0)]
    public async Task RegionNavigationNameTogglesGroupWithoutNavigation(int clicks, string expected, int entries)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreCatalogKindAsync(host, "regions");
        await StoreProfileDataAsync(host);

        var routes = Open(host, Overview);

        await WaitForGroupsAsync(routes, Closed);

        var navigations = History(host);

        // Act
        for (var click = 0; click < clicks; click++)
        {
            await ClickGroupAsync(routes, "Latium");
        }

        // Assert
        await WaitForGroupsAsync(routes, expected);

        Assert.HasCount(entries, routes.FindAll(".censio-nav-region a"), "Only an open group should render its entries");
        Assert.HasCount(2, routes.FindAll(".censio-nav-region button[type='button']"), "Each region's name should be a button");
        Assert.AreEqual(navigations, History(host), "Selecting a region's name should not navigate");
    }

    /// <summary>
    /// Open groups stay open and a closed group stays closed over a tick, a language switch, a theme switch and a change of
    /// the fragment or of the chart range.
    /// </summary>
    /// <param name="change">What changes</param>
    /// <param name="expected">The groups after the change</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow("tick", "Albion|true,Latium|false,Region 900|false")]
    [DataRow("language", "Albion DE|true,Latium DE|false")]
    [DataRow("theme", "Albion|true,Latium|false")]
    [DataRow("fragment", "Albion|true,Latium|false")]
    [DataRow("range", "Albion|true,Latium|false")]
    public async Task RegionNavigationKeepsOpenAndClosedGroups(string change, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreCatalogKindAsync(host, "regions");
        await StoreProfileDataAsync(host);

        var address = $"{Base}/islands/{Latium}/1/0";
        var routes = Open(host, address);

        await WaitForGroupsAsync(routes, LatiumOpen);
        await ClickGroupAsync(routes, "Albion");
        await ClickGroupAsync(routes, "Latium");
        await WaitForGroupsAsync(routes, "Albion|true,Latium|false");
        await routes.WaitForStateAsync(() => routes.FindAll("[role='group'][aria-label='Period'] button").Count > 0, PageTestHost.WaitBound);

        // Act
        await ChangeAsync(host, routes, change, address);

        // Assert
        await WaitForGroupsAsync(routes, expected);
    }

    /// <summary>
    /// The next page opened in the region of a closed group opens it again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task RegionNavigationNextPageOpensClosedGroupAgain()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreCatalogKindAsync(host, "regions");
        await StoreProfileDataAsync(host);

        var routes = Open(host, $"{Base}/islands/{Latium}/1/0");

        await WaitForGroupsAsync(routes, LatiumOpen);
        await ClickGroupAsync(routes, "Latium");
        await WaitForGroupsAsync(routes, Closed);

        // Act
        await GoAsync(host, routes, $"{Base}/islands/{SecondLatium}/1/0");

        // Assert
        await WaitForGroupsAsync(routes, LatiumOpen);
    }

    /// <summary>
    /// On an address without a profile the groups are those of the newest profile and change when another one becomes the
    /// newest.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionNavigationFollowsNewestProfileWithoutPickedOne()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreProfileDataAsync(host);
        await host.StoreTicksAsync(Tick(_otherProfile, 10, OtherSession));

        var routes = Open(host, "/regions");

        await WaitForGroupsAsync(routes, "Region 800|false");

        // Act
        await host.StoreTicksAsync(Tick(_profile, 20, Latium, SecondLatium, Albion));

        // Assert
        await WaitForGroupsAsync(routes, ClosedSessions);
    }

    /// <summary>
    /// On an address with a profile the groups stay that profile's when another profile gets a newer tick.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionNavigationKeepsPickedProfileOnTickOfAnother()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreProfileDataAsync(host);

        var routes = Open(host, Overview);

        await WaitForGroupsAsync(routes, ClosedSessions);

        // Act
        await host.StoreTicksAsync(Tick(_otherProfile, 10, OtherSession));
        await host.StoreTicksAsync(Tick(_profile, 5, Latium, SecondLatium, Albion, NewSession));

        // Assert
        await WaitForGroupsAsync(routes, ClosedSessions + ",Region 900|false");
    }

    /// <summary>
    /// A new region, a new catalog and a language switch change the groups of an open page without a reload.
    /// </summary>
    /// <param name="change">What changes</param>
    /// <param name="expected">The groups after the change</param>
    /// <param name="marked">The path of the marked entry after the change, or empty for none</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    [DataRow("tick", "Region 3245|false,Region 6627|true,Region 700|false,Region 900|false", "/sessions/6627/balance")]
    [DataRow("catalog", LatiumOpen, "/sessions/3245/balance")]
    [DataRow("language", "Region 3245|false,Region 6627|true,Region 700|false", "/sessions/6627/balance")]
    public async Task RegionNavigationShowsNewRegionCatalogAndLanguageLive(string change, string expected, string marked)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreProfileDataAsync(host);

        var address = $"{Base}/sessions/{SecondLatium}/balance";
        var routes = Open(host, address);

        await WaitForGroupsAsync(routes, "Region 3245|false,Region 6627|true,Region 700|false");

        var navigations = History(host);

        // Act
        await ChangeAsync(host, routes, change, address);

        // Assert
        await WaitForGroupsAsync(routes, expected);
        await routes.WaitForAssertionAsync(() => Assert.AreEqual(Mark(Base + marked), Marked(routes), "The entry of the region holding the session of the address should be marked"), PageTestHost.WaitBound);

        Assert.AreEqual(change == "language" ? "Inseln" : "Islands", routes.Find(".censio-nav-region a").TextContent.Trim(), "The entries should be in the language shown");
        Assert.AreEqual(navigations, History(host), "The change should not navigate or reload");
    }

    /// <summary>
    /// No group is shown after a move to an unknown or malformed profile and after the shown profile is deleted.
    /// </summary>
    /// <param name="scenario">How the shown regions go away</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow("unknown")]
    [DataRow("malformed")]
    [DataRow("deleted")]
    public async Task RegionNavigationListsNoGroupWithoutRegions(string scenario)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreProfileDataAsync(host);

        var routes = Open(host, Overview);

        await WaitForGroupsAsync(routes, ClosedSessions);

        // Act
        await LoseRegionsAsync(host, routes, scenario);

        // Assert
        await routes.WaitForAssertionAsync(() => Assert.AreEqual(FrameEntries, EntryTexts(routes), "The navigation should show its four entries and no group"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Without a profile or without data no group is shown; the groups appear once there is data.
    /// </summary>
    /// <param name="scenario">What the server holds at first</param>
    /// <param name="address">The address of the page</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow("none", "/")]
    [DataRow("tickless", Overview)]
    [DataRow("routes", "/trade-routes")]
    public async Task RegionNavigationListsNoGroupUntilDataArrives(string scenario, string address)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreWithoutRegionsAsync(host, scenario);

        var routes = Open(host, address);

        await routes.WaitForAssertionAsync(() => Assert.DoesNotContain("Loading…", PageTestHost.Text(routes), "The page should have ended its read"), PageTestHost.WaitBound);

        var before = EntryTexts(routes);

        // Act
        await host.StoreTicksAsync(Tick(_profile, 10, Latium));

        // Assert
        await WaitForGroupsAsync(routes, "Region 3245|false");

        Assert.AreEqual(FrameEntries, before, "Without regions the navigation should show its four entries and no group");
    }

    /// <summary>
    /// An unknown or malformed session opens and marks no group; an unknown or malformed island or good of a known region
    /// opens its group and marks <c>Islands</c>.
    /// </summary>
    /// <param name="path">The path of the page after the profile</param>
    /// <param name="expected">The groups</param>
    /// <param name="marked">The path of the marked entry after the profile, or empty for none</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow("/sessions/9999/balance", Closed, "")]
    [DataRow("/sessions/x7q/balance", Closed, "")]
    [DataRow("/islands/9999/1/0", Closed, "")]
    [DataRow("/islands/3245/99/0", LatiumOpen, "/sessions/3245")]
    [DataRow("/islands/3245/zz/0", LatiumOpen, "/sessions/3245")]
    [DataRow("/islands/3245/1/0/goods/999", LatiumOpen, "/sessions/3245")]
    [DataRow("/islands/3245/1/0/goods/x", LatiumOpen, "/sessions/3245")]
    public async Task RegionNavigationUnknownSegmentKeepsGroups(string path, string expected, string marked)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreCatalogKindAsync(host, "regions");
        await StoreProfileDataAsync(host);

        // Act
        var routes = Open(host, Base + path);

        // Assert
        await WaitForGroupsAsync(routes, expected);

        Assert.AreEqual(marked.Length == 0 ? string.Empty : Mark(Base + marked), Marked(routes), "Only a known region should be marked, with its island list");
    }

    /// <summary>
    /// While the regions of another profile are read, and after that read failed, no group is shown and the four entries
    /// work.
    /// </summary>
    /// <param name="fails">Whether the read fails</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RegionNavigationHidesGroupsWhileOtherProfileIsRead(bool fails)
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        source.Hold(State(_profile, Latium));
        source.Store(_otherProfile, Read(_otherProfile, fails, OtherSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var routes = Open(host, Overview);

        await WaitForGroupsAsync(routes, "Region 3245|false");

        // Act
        await GoAsync(host, routes, OtherBase + "/regions");
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        var whileRead = EntryTexts(routes);

        source.ReleaseReads();

        // Assert
        await routes.WaitForAssertionAsync(() => Assert.DoesNotContain("Loading…", PageTestHost.Text(routes), "The read should have ended"), PageTestHost.WaitBound);
        await WaitForGroupsAsync(routes, fails ? string.Empty : "Region 800|false");

        Assert.AreEqual(FrameEntries, whileRead, "While the profile is read the navigation should show no group, also none of the earlier one");
    }

    /// <summary>
    /// After a failed read a tick, a catalog and a change of the fragment read nothing; the next page opened reads again.
    /// </summary>
    /// <param name="first">The path of the failing page after the profile</param>
    /// <param name="next">The path of the next page after the profile</param>
    /// <param name="showsFailure">Whether the failing page shows the text of a failed read</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    [DataRow("/regions", "/goods", true)]
    [DataRow("/sessions/x/balance", "/sessions/y/efficiency", false)]
    public async Task RegionNavigationAfterFailureReadsOnNextPageOnly(string first, string next, bool showsFailure)
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_otherProfile, Read(_otherProfile, true, OtherSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreTicksAsync(Tick(_otherProfile, 0, OtherSession));

        var routes = Open(host, OtherBase + first);

        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await FlushReadsAsync(host, routes);
        await WaitForFailureTextAsync(routes, showsFailure);

        source.Store(_otherProfile, Read(_otherProfile, false, OtherSession));

        await host.StoreTicksAsync(Tick(_otherProfile, 10, OtherSession));
        await host.StoreCatalogAsync(PageTestHost.RegionEntry(OtherSession, 900003, "Arctis", "Arktis"));
        await GoAsync(host, routes, $"{OtherBase}{first}#x");

        // Act
        await GoAsync(host, routes, OtherBase + next);

        // Assert
        await WaitForGroupsAsync(routes, "Region 800|false");

        Assert.AreSequenceEqual([_otherProfile, _thirdProfile, _otherProfile], source.Reads.ToList(), "Only the next page should have read again, after the test's own read");
    }

    /// <summary>
    /// A repeated read of the shown profile, running or failed, leaves its groups in place.
    /// </summary>
    /// <param name="fails">Whether the repeated read fails</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC11")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RegionNavigationKeepsGroupsWhileSameProfileIsReadAgain(bool fails)
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        source.Hold(State(_profile, Latium));
        source.Store(_profile, Read(_profile, fails, Latium));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreTicksAsync(Tick(_profile, 0, Latium));

        var routes = Open(host, Overview);

        await WaitForGroupsAsync(routes, "Region 3245|false");

        source.EvictOnCheck(_profile);

        // Act
        await host.StoreTicksAsync(Tick(_profile, 10, Latium));
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        var whileRead = Groups(routes);

        source.ReleaseReads();

        // Assert
        await FlushReadsAsync(host, routes);
        await routes.WaitForAssertionAsync(() => Assert.AreEqual(fails, PageTestHost.Text(routes).Contains(ReadFailedText, StringComparison.Ordinal), "The page should show the outcome of the read"), PageTestHost.WaitBound);

        Assert.AreEqual("Region 3245|false", whileRead, "The groups should stay while the profile is read again");
        Assert.AreEqual("Region 3245|false", Groups(routes), "The groups should stay after the read");
    }

    /// <summary>
    /// The groups come from the page's read: one read of the source for each well-formed address.
    /// </summary>
    /// <param name="path">The path of the page after the profile</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    [DataRow("/regions")]
    [DataRow("/sessions/800/balance")]
    [DataRow("/islands/800/1/0")]
    public async Task RegionNavigationNeedsNoReadOfItsOwn(string path)
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_otherProfile, Read(_otherProfile, false, OtherSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        // Act
        var routes = Open(host, OtherBase + path);

        // Assert
        await routes.WaitForAssertionAsync(() => Assert.HasCount(1, routes.FindAll(".censio-nav-region"), "The region should be listed"), PageTestHost.WaitBound);
        await FlushReadsAsync(host, routes);

        Assert.AreSequenceEqual([_otherProfile, _thirdProfile], source.Reads.ToList(), "Only the page's read and the test's own should reach the source");
    }

    /// <summary>
    /// The read for a malformed address does not delay the page and is cancelled when another profile is shown or the page
    /// is closed, so the next read starts although the source still holds the first.
    /// </summary>
    /// <param name="disposes">Whether the page is closed, instead of another profile shown</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RegionNavigationReadForMalformedAddressNeverDelaysPage(bool disposes)
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        source.Store(_otherProfile, Read(_otherProfile, false, OtherSession));
        source.Store(_thirdProfile, Read(_thirdProfile, false, NewSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var routes = Open(host, OtherBase + "/sessions/x/balance");

        await routes.WaitForAssertionAsync(() => Assert.Contains(NotFoundText, PageTestHost.Text(routes), "The page should be shown while the navigation's read is held"), PageTestHost.WaitBound);
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        var later = await LeaveAsync(host, routes, disposes);

        // Assert
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        Assert.AreSequenceEqual([_otherProfile, _thirdProfile], source.Reads.ToList(), "The next read should start once the navigation's read was cancelled");

        source.ReleaseReads();
        await later.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
    }

    /// <summary>
    /// The read for a malformed address runs off the renderer's dispatcher: a source that blocks its calling thread does not
    /// block the navigation or the page.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    public async Task RegionNavigationReadForMalformedAddressLeavesDispatcherFree()
    {
        // Arrange
        using var source = new FakeProfileStateSource(true)
                           {
                               BlocksCaller = true
                           };

        source.Hold(State(_profile, Latium));
        source.Store(_otherProfile, Read(_otherProfile, false, OtherSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var routes = Open(host, Overview);

        await WaitForGroupsAsync(routes, "Region 3245|false");

        try
        {
            // Act
            var move = Task.Run(() => GoAsync(host, routes, OtherBase + "/sessions/x/balance"), TestContext.CancellationToken);

            await move.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await routes.WaitForAssertionAsync(() => Assert.Contains(NotFoundText, PageTestHost.Text(routes), "The page should be shown while the read is blocked"), PageTestHost.WaitBound);
            await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        }
        finally
        {
            source.ReleaseReads();
        }
    }

    /// <summary>
    /// A move to another page while the read of the first page blocks its thread completes and shows that page.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task RegionNavigationMoveDuringBlockingReadShowsNextPage()
    {
        // Arrange
        using var source = new FakeProfileStateSource(true)
                           {
                               BlocksCaller = true
                           };

        source.Store(_profile, Read(_profile, false, Latium));
        source.Hold(State(_otherProfile, OtherSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreTicksAsync(Tick(_otherProfile, 0, OtherSession));

        var target = $"{OtherBase}/sessions/{OtherSession}/balance";

        try
        {
            var open = Task.Run(() => Open(host, Overview), TestContext.CancellationToken);
            var routes = await open.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            // Act
            var move = Task.Run(() => GoAsync(host, routes, target), TestContext.CancellationToken);

            await move.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

            // Assert
            await WaitForGroupsAsync(routes, "Region 800|true");

            Assert.AreEqual(Mark(target), Marked(routes), "The entry of the next page should be marked while the first read is blocked");
            Assert.AreSequenceEqual([_profile], source.Reads.ToList(), "Only the first page should have read the source");
        }
        finally
        {
            source.ReleaseReads();
        }
    }

    /// <summary>
    /// A blocked read for a malformed address of one profile that ends after the move to another changes nothing: the other
    /// profile's groups stand, its address's group is open and marked, and its next tick is followed.
    /// </summary>
    /// <param name="fails">Whether the late read fails</param>
    /// <param name="page">The page of the other profile, the same type as the first or another</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    [DataRow(false, "balance")]
    [DataRow(true, "balance")]
    [DataRow(false, "efficiency")]
    [DataRow(true, "efficiency")]
    public async Task RegionNavigationDropsLateReadOfMalformedAddress(bool fails, string page)
    {
        // Arrange
        using var source = new FakeProfileStateSource(true)
                           {
                               BlocksCaller = true
                           };

        source.Store(_profile, Read(_profile, fails, Latium));
        source.Hold(State(_otherProfile, OtherSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreTicksAsync(Tick(_otherProfile, 0, OtherSession));

        var routes = Open(host, Base + "/sessions/x/balance");
        var target = $"{OtherBase}/sessions/{OtherSession}/{page}";

        try
        {
            await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
            await GoAsync(host, routes, target);
            await WaitForGroupsAsync(routes, "Region 800|true");

            // Act
            source.ReleaseReads();
        }
        finally
        {
            source.ReleaseReads();
        }

        await FlushReadsAsync(host, routes);
        source.Hold(State(_otherProfile, OtherSession, NewSession));
        await host.StoreTicksAsync(Tick(_otherProfile, 10, OtherSession, NewSession));

        // Assert
        await WaitForGroupsAsync(routes, "Region 800|true,Region 900|false");

        Assert.AreEqual(Mark(target), Marked(routes), "The address's entry should stay marked");
    }

    /// <summary>
    /// A prerendered page of a malformed address shows its content and makes no read for the navigation.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    public async Task RegionNavigationPrerenderReadsNothingForMalformedAddress()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_otherProfile, Read(_otherProfile, false, OtherSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        host.Context.SetRendererInfo(new RendererInfo("Static", false));

        // Act
        var routes = Open(host, OtherBase + "/sessions/x/balance");

        // Assert
        await routes.WaitForAssertionAsync(() => Assert.Contains(NotFoundText, PageTestHost.Text(routes), "The prerendered page should be shown"), PageTestHost.WaitBound);
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        Assert.IsEmpty(source.Reads.ToList(), "A prerendered page should make no read for the navigation");
        Assert.AreEqual(FrameEntries, EntryTexts(routes), "The prerendered navigation should show no group");
    }

    /// <summary>
    /// On an address without a profile the groups of the earlier profile disappear while the regions of the new newest
    /// profile are read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task RegionNavigationHidesGroupsWhileNewestProfileIsRead()
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        source.Hold(State(_profile, Latium));
        source.Store(_otherProfile, Read(_otherProfile, false, OtherSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreTicksAsync(Tick(_profile, 0, Latium));

        var routes = Open(host, "/regions");

        await WaitForGroupsAsync(routes, "Region 3245|false");

        // Act
        await host.StoreTicksAsync(Tick(_otherProfile, 10, OtherSession));
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        var whileRead = EntryTexts(routes);

        source.ReleaseReads();

        // Assert
        await WaitForGroupsAsync(routes, "Region 800|false");

        Assert.AreEqual(FrameEntries, whileRead, "While the newest profile is read the groups of the earlier one should be gone");
    }

    /// <summary>
    /// After the failed read for a malformed address the next page opened follows the notices again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task RegionNavigationFollowsAgainOnNextPageAfterFailedReadOfMalformedAddress()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Store(_otherProfile, Read(_otherProfile, true, OtherSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreTicksAsync(Tick(_otherProfile, 0, OtherSession));

        var routes = Open(host, OtherBase + "/sessions/x/balance");

        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await FlushReadsAsync(host, routes);

        source.Store(_otherProfile, Read(_otherProfile, false, OtherSession));

        await GoAsync(host, routes, $"{OtherBase}/sessions/{OtherSession}/balance");
        await WaitForGroupsAsync(routes, "Region 800|true");

        source.Hold(State(_otherProfile, OtherSession, NewSession));

        // Act
        await host.StoreTicksAsync(Tick(_otherProfile, 10, OtherSession, NewSession));

        // Assert
        await WaitForGroupsAsync(routes, "Region 800|true,Region 900|false");
    }

    /// <summary>
    /// After a failed repeated read the deletion of the shown profile drops its groups without a further read.
    /// </summary>
    /// <param name="path">The path of the page after the profile</param>
    /// <param name="showsFailure">Whether the page shows the text of a failed read</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow("/regions", true)]
    [DataRow("/sessions/x/balance", false)]
    public async Task RegionNavigationDeletionAfterFailedReadClearsGroups(string path, bool showsFailure)
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        source.Hold(State(_otherProfile, OtherSession));
        source.Store(_otherProfile, Read(_otherProfile, true, OtherSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreTicksAsync(Tick(_otherProfile, 0, OtherSession));

        var routes = Open(host, OtherBase + path);

        await WaitForGroupsAsync(routes, "Region 800|false");

        source.EvictOnCheck(_otherProfile);
        await host.StoreTicksAsync(Tick(_otherProfile, 10, OtherSession));
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await FlushReadsAsync(host, routes);
        await WaitForFailureTextAsync(routes, showsFailure);

        // Act
        await host.State.DeleteProfileAsync(_otherProfile, TestContext.CancellationToken);

        // Assert
        await routes.WaitForAssertionAsync(() => Assert.AreEqual(FrameEntries, EntryTexts(routes), "The groups of the deleted profile should be gone"), PageTestHost.WaitBound);
        await FlushReadsAsync(host, routes);

        Assert.AreSequenceEqual([_otherProfile, _thirdProfile, _thirdProfile], source.Reads.ToList(), "The deletion should read nothing beyond the test's own reads");
    }

    /// <summary>
    /// Notices that arrive during the read for a malformed address cause one further read, not one each.
    /// </summary>
    /// <param name="fails">Whether the reads fail</param>
    /// <param name="expected">The groups after the reads</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC12")]
    [DataRow(false, "Region 800|false")]
    [DataRow(true, "")]
    public async Task RegionNavigationNoticesDuringReadForMalformedAddressGiveOneFurtherRead(bool fails, string expected)
    {
        // Arrange
        using var source = new FakeProfileStateSource(true);

        source.Store(_otherProfile, Read(_otherProfile, fails, OtherSession));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        var routes = Open(host, OtherBase + "/sessions/x/balance");

        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        await StoreCatalogsAsync(host, routes, 6);
        source.ReleaseReads();

        // Assert
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await FlushReadsAsync(host, routes);
        await WaitForGroupsAsync(routes, expected);

        Assert.AreSequenceEqual([_otherProfile, _otherProfile, _thirdProfile], source.Reads.ToList(), "The six notices should cause one further read before the test's own");
    }

    /// <summary>
    /// The deletion of the profile during the follow-up read, after a failed read for a malformed address, leaves no
    /// group, although the follow-up still gives the profile.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task RegionNavigationDeletionDuringFollowUpReadOfMalformedAddressClearsGroups()
    {
        // Arrange
        using var source = new FakeProfileStateSource(false);

        var first = source.HoldNextRead();
        var followUp = source.HoldNextRead();

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, source);

        await host.StoreTicksAsync(Tick(_otherProfile, 0, OtherSession));

        var routes = Open(host, OtherBase + "/sessions/x/balance");

        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        await StoreCatalogsAsync(host, routes, 1);
        first.SetResult(Read(_otherProfile, true, OtherSession));
        await source.WaitForReadAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        await NoticeAsync(routes, () => host.State.DeleteProfileAsync(_otherProfile, TestContext.CancellationToken));

        // The read after the follow-up finds no profile, the source holding and storing none
        var afterDeletion = source.HoldNextRead();

        followUp.SetResult(Read(_otherProfile, false, OtherSession));
        await WaitForGroupsAsync(routes, "Region 800|false");
        afterDeletion.SetResult(new ProfileStateRead
                                {
                                    State = null,
                                    Failure = null
                                });

        // Assert
        await routes.WaitForAssertionAsync(() => Assert.AreEqual(FrameEntries, EntryTexts(routes), "No group of the deleted profile should stay"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Makes a change and waits until the open balance page of a malformed address has taken its notice. The server state
    /// tells its followers on work items of their own, so that the dispatcher alone does not show whether the notice has
    /// arrived; the render the page makes for it does.
    /// </summary>
    /// <param name="routes">The rendered router</param>
    /// <param name="change">The change that gives the notice</param>
    /// <returns>A task that completes when the page has handled the notice</returns>
    private static async Task NoticeAsync(IRenderedComponent<Routes> routes, Func<Task> change)
    {
        await routes.WaitForStateAsync(() => PageTestHost.Text(routes).Contains(NotFoundText, StringComparison.Ordinal), PageTestHost.WaitBound).ConfigureAwait(false);

        var page = routes.FindComponent<RegionBalance>();
        var before = await routes.InvokeAsync(() => page.RenderCount).ConfigureAwait(false);

        await change().ConfigureAwait(false);
        await page.WaitForStateAsync(() => page.RenderCount > before, PageTestHost.WaitBound).ConfigureAwait(false);
        await routes.InvokeAsync(() =>
                                 {
                                 }).ConfigureAwait(false);
    }

    /// <summary>
    /// Renders the router at an address.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="address">The address</param>
    /// <param name="language">The language shown</param>
    /// <returns>The rendered router</returns>
    private static IRenderedComponent<Routes> Open(PageTestHost host, string address, UiLanguage language = UiLanguage.English)
    {
        host.Context.Services.GetRequiredService<BunitNavigationManager>().NavigateTo(address);

        return host.Context.Render<Routes>(parameters => parameters.Add(routes => routes.Language, language));
    }

    /// <summary>
    /// Navigates on the renderer's dispatcher.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="routes">The rendered router</param>
    /// <param name="address">The address</param>
    /// <returns>A task that completes when the navigation was handled</returns>
    private static Task GoAsync(PageTestHost host, IRenderedComponent<Routes> routes, string address)
    {
        return routes.InvokeAsync(() => host.Context.Services.GetRequiredService<BunitNavigationManager>().NavigateTo(address));
    }

    /// <summary>
    /// Gives the number of navigations so far.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>The number</returns>
    private static int History(PageTestHost host)
    {
        return host.Context.Services.GetRequiredService<BunitNavigationManager>().History.Count;
    }

    /// <summary>
    /// Describes the groups as the name and the open state of each.
    /// </summary>
    /// <param name="routes">The rendered router</param>
    /// <returns>The description</returns>
    private static string Groups(IRenderedComponent<Routes> routes)
    {
        return string.Join(',', routes.FindAll("div.censio-nav-region").Select(group => $"{group.QuerySelector("button .mud-nav-link-text")?.TextContent.Trim()}|{group.QuerySelector("button")?.GetAttribute("aria-expanded")}"));
    }

    /// <summary>
    /// Waits until a page that shows a failed read shows its text: the reader lets the next read pass before the page has
    /// taken the failed one.
    /// </summary>
    /// <param name="routes">The rendered router</param>
    /// <param name="showsFailure">Whether the page shows the text of a failed read</param>
    /// <returns>A task that completes when the text is shown, or at once</returns>
    private static Task WaitForFailureTextAsync(IRenderedComponent<Routes> routes, bool showsFailure)
    {
        return showsFailure
                   ? routes.WaitForAssertionAsync(() => Assert.Contains(ReadFailedText, PageTestHost.Text(routes), "The page should show the failed read"), PageTestHost.WaitBound)
                   : Task.CompletedTask;
    }

    /// <summary>
    /// Waits for the groups to be as described.
    /// </summary>
    /// <param name="routes">The rendered router</param>
    /// <param name="expected">The description</param>
    /// <returns>A task that completes when they are</returns>
    private static Task WaitForGroupsAsync(IRenderedComponent<Routes> routes, string expected)
    {
        return routes.WaitForAssertionAsync(() => Assert.AreEqual(expected, Groups(routes), "The navigation should show these groups"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Gives the texts of all navigation entries in order.
    /// </summary>
    /// <param name="routes">The rendered router</param>
    /// <returns>The texts joined by <c>|</c></returns>
    private static string EntryTexts(IRenderedComponent<Routes> routes)
    {
        return string.Join('|', routes.FindAll(".mud-nav-link").Select(link => link.TextContent.Trim()));
    }

    /// <summary>
    /// Gives the region names of the overview's table.
    /// </summary>
    /// <param name="routes">The rendered router</param>
    /// <returns>The names joined by <c>|</c></returns>
    private static string OverviewNames(IRenderedComponent<Routes> routes)
    {
        return string.Join('|', routes.FindAll("tbody tr td:first-child").Select(cell => cell.TextContent.Trim()));
    }

    /// <summary>
    /// Describes the marked entries of the groups, by the mark's class or its attribute.
    /// </summary>
    /// <param name="routes">The rendered router</param>
    /// <returns>The description</returns>
    private static string Marked(IRenderedComponent<Routes> routes)
    {
        return string.Join(',',
                           routes.FindAll(".censio-nav-region a")
                                 .Where(link => link.ClassList.Contains("active") || link.HasAttribute("aria-current"))
                                 .Select(link => $"{link.GetAttribute("href")}|{link.ClassList.Contains("active")}|{link.GetAttribute("aria-current")}"));
    }

    /// <summary>
    /// Gives the description of a marked entry.
    /// </summary>
    /// <param name="address">The address of the entry</param>
    /// <returns>The description</returns>
    private static string Mark(string address)
    {
        return address + "|True|page";
    }

    /// <summary>
    /// Selects the name of a group.
    /// </summary>
    /// <param name="routes">The rendered router</param>
    /// <param name="name">The name</param>
    /// <returns>A task that completes when the click was handled</returns>
    private static async Task ClickGroupAsync(IRenderedComponent<Routes> routes, string name)
    {
        await routes.WaitForStateAsync(() => routes.FindAll(".censio-nav-region button").Any(button => button.TextContent.Trim() == name), PageTestHost.WaitBound).ConfigureAwait(false);
        await routes.FindAll(".censio-nav-region button").Single(button => button.TextContent.Trim() == name).ClickAsync(new MouseEventArgs()).ConfigureAwait(false);
    }

    /// <summary>
    /// Changes something of an open page.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="routes">The rendered router</param>
    /// <param name="change">What changes: <c>tick</c>, <c>catalog</c>, <c>language</c>, <c>theme</c>, <c>fragment</c> or <c>range</c></param>
    /// <param name="address">The address of the page</param>
    /// <returns>A task that completes when the change was made</returns>
    private static async Task ChangeAsync(PageTestHost host, IRenderedComponent<Routes> routes, string change, string address)
    {
        switch (change)
        {
            case "tick":
                {
                    await host.StoreTicksAsync(Tick(_profile, 10, Latium, SecondLatium, Albion, NewSession)).ConfigureAwait(false);
                }
                break;

            case "catalog":
                {
                    await StoreCatalogKindAsync(host, "regions").ConfigureAwait(false);
                }
                break;

            case "language":
                {
                    await PageTestHost.SwitchToGermanAsync(routes).ConfigureAwait(false);
                }
                break;

            case "theme":
                {
                    await routes.Find("button[aria-label='Switch to the dark theme']").ClickAsync(new MouseEventArgs()).ConfigureAwait(false);
                }
                break;

            case "fragment":
                {
                    await GoAsync(host, routes, address + "#trade-routes").ConfigureAwait(false);
                }
                break;

            default:
                {
                    await PageTestHost.ChooseAsync(routes, "Period", "Last hour").ConfigureAwait(false);
                }
                break;
        }
    }

    /// <summary>
    /// Stores what leaves the profile without regions.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="scenario">What: <c>none</c>, <c>tickless</c> for a tick without islands or <c>routes</c> for trade routes without a tick</param>
    /// <returns>A task that completes when it is stored</returns>
    private static async Task StoreWithoutRegionsAsync(PageTestHost host, string scenario)
    {
        switch (scenario)
        {
            case "tickless":
                {
                    await host.StoreTicksAsync(PageTestHost.Tick(_profile, 0)).ConfigureAwait(false);
                }
                break;

            case "routes":
                {
                    await host.StoreRoutesAsync(_profile, DateTimeOffset.UnixEpoch).ConfigureAwait(false);
                }
                break;

            default:
                {
                    // No profile at all
                }
                break;
        }
    }

    /// <summary>
    /// Stores the catalog of a kind.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="kind">The kind: <c>regions</c>, <c>equal</c> names, a name with <c>markup</c> or <c>none</c></param>
    /// <returns>A task that completes when it is stored</returns>
    private static async Task StoreCatalogKindAsync(PageTestHost host, string kind)
    {
        if (kind == "none")
        {
            return;
        }

        var (albion, german) = kind switch
                               {
                                   "equal" => ("Latium", "Latium DE"),
                                   "markup" => ("<b>Albion</b> & co", "Albion DE"),
                                   _ => ("Albion", "Albion DE")
                               };

        await host.StoreCatalogAsync(PageTestHost.RegionEntry(Latium, 900001, "Latium", "Latium DE"),
                                     PageTestHost.RegionEntry(SecondLatium, 900001, "Latium 2", "Latium 2 DE"),
                                     PageTestHost.RegionEntry(Albion, 900002, albion, german))
                  .ConfigureAwait(false);
    }

    /// <summary>
    /// Stores catalogs one after another, each different from the one before, so that each gives a notice.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="routes">The rendered router, which shows the balance page of a malformed address</param>
    /// <param name="count">The number of catalogs</param>
    /// <returns>A task that completes when they are stored and the page has handled their notices</returns>
    private static async Task StoreCatalogsAsync(PageTestHost host, IRenderedComponent<Routes> routes, int count)
    {
        foreach (var number in Enumerable.Range(1, count))
        {
            await NoticeAsync(routes, () => host.StoreCatalogAsync(PageTestHost.RegionEntry(NewSession, 900000 + number, "Arctis", "Arktis"))).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Stores the tick of the profile with its three sessions.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>A task that completes when it is stored</returns>
    private static Task StoreProfileDataAsync(PageTestHost host)
    {
        return host.StoreTicksAsync(Tick(_profile, 0, Latium, SecondLatium, Albion));
    }

    /// <summary>
    /// Creates a tick with one island in each session.
    /// </summary>
    /// <param name="profileId">The profile</param>
    /// <param name="seconds">The receive time in seconds</param>
    /// <param name="sessions">The sessions</param>
    /// <returns>The tick</returns>
    private static ContractTick Tick(Guid profileId, long seconds, params int[] sessions)
    {
        return PageTestHost.Tick(profileId, seconds, [.. sessions.Select(session => PageTestHost.Island(session, 1, "Isle", PageTestHost.Entry(1, 1f, 1f, 0.5f, 1, 100f)))]);
    }

    /// <summary>
    /// Creates the state of a profile with one island in each session.
    /// </summary>
    /// <param name="profileId">The profile</param>
    /// <param name="sessions">The sessions</param>
    /// <returns>The state</returns>
    private static StoredProfileState State(Guid profileId, params int[] sessions)
    {
        return new StoredProfileState
               {
                   LatestTradeRoutes = null,
                   Profile = new StoredProfile
                             {
                                 Id = profileId,
                                 Name = "Profile"
                             },
                   LatestTick = Tick(profileId, 0, sessions),
                   Islands = [
                                 .. sessions.Select(session => new StoredIsland
                                                               {
                                                                   SessionGuid = session,
                                                                   IslandId = 1,
                                                                   AreaIndex = 0,
                                                                   Name = "Isle"
                                                               })
                             ]
               };
    }

    /// <summary>
    /// Creates the result of a read of a profile.
    /// </summary>
    /// <param name="profileId">The profile</param>
    /// <param name="fails">Whether the read fails</param>
    /// <param name="session">The session of the state read</param>
    /// <returns>The result</returns>
    private static ProfileStateRead Read(Guid profileId, bool fails, int session)
    {
        return new ProfileStateRead
               {
                   State = fails ? null : State(profileId, session),
                   Failure = fails ? new InvalidOperationException("The read fails") : null
               };
    }

    /// <summary>
    /// Makes the shown regions go away.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="routes">The rendered router</param>
    /// <param name="scenario">How: <c>unknown</c>, <c>malformed</c> or <c>deleted</c></param>
    /// <returns>A task that completes when the page shows the outcome</returns>
    private async Task LoseRegionsAsync(PageTestHost host, IRenderedComponent<Routes> routes, string scenario)
    {
        switch (scenario)
        {
            case "unknown":
                {
                    await GoAsync(host, routes, $"/profiles/{ThirdText}/regions").ConfigureAwait(false);
                }
                break;

            case "malformed":
                {
                    await GoAsync(host, routes, "/profiles/x/regions").ConfigureAwait(false);
                }
                break;

            default:
                {
                    await host.State.DeleteProfileAsync(_profile, TestContext.CancellationToken).ConfigureAwait(false);
                }
                break;
        }

        await routes.WaitForAssertionAsync(() => Assert.Contains(NotFoundText, PageTestHost.Text(routes), "The page should show that there is nothing"), PageTestHost.WaitBound).ConfigureAwait(false);
    }

    /// <summary>
    /// Leaves the page of a malformed address.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="routes">The rendered router</param>
    /// <param name="disposes">Whether the page is closed, instead of another profile shown</param>
    /// <returns>The later read of the third profile, or a completed task when the page reads it itself</returns>
    private async Task<Task> LeaveAsync(PageTestHost host, IRenderedComponent<Routes> routes, bool disposes)
    {
        if (disposes == false)
        {
            await GoAsync(host, routes, $"/profiles/{ThirdText}/regions").ConfigureAwait(false);

            return Task.CompletedTask;
        }

        await host.Context.DisposeComponentsAsync().ConfigureAwait(false);

        return host.Context.Services.GetRequiredService<PageReader>().ReadAsync(_thirdProfile, null, TestContext.CancellationToken);
    }

    /// <summary>
    /// Waits until the reads before have ended: a read of the third profile passes the reader after them, and the
    /// dispatcher then runs what they posted.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="routes">The rendered router</param>
    /// <returns>A task that completes when they have ended</returns>
    private async Task FlushReadsAsync(PageTestHost host, IRenderedComponent<Routes> routes)
    {
        await host.Context.Services.GetRequiredService<PageReader>().ReadAsync(_thirdProfile, null, TestContext.CancellationToken).WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken).ConfigureAwait(false);
        await routes.InvokeAsync(() =>
                                 {
                                 }).ConfigureAwait(false);
    }

    #endregion // Methods
}