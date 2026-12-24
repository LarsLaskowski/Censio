using AngleSharp.Dom;

using Bunit;

using Censio.Server.Components;

using Microsoft.AspNetCore.Components;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="DeliveryCell" />.
/// </summary>
[TestClass]
public sealed class DeliveryCellTests
{
    #region Constants

    /// <summary>
    /// The selector of the links to island pages.
    /// </summary>
    private const string IslandLinkSelector = "a[href*='/islands/']";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The profile of the tests.
    /// </summary>
    private static readonly Guid _profile = new("11111111-1111-4111-8111-111111111111");

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DeliveryCellTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public DeliveryCellTests(TestContext testContext)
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
    /// Of more than three routes the first three of the trade routes page's order are named, each linked with the islands it
    /// loads at, then the number of the others; an island without a name is named by the page's fallback.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="zulu">The first block</param>
    /// <param name="echo">The second block</param>
    /// <param name="beta">The third block</param>
    /// <param name="more">The text of the others</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, "Zulu from Sepat", "Echo from Island 20/3/0, Sepat", "Beta from Sepat", "and 2 more")]
    [DataRow(UiLanguage.German, "Zulu von Sepat", "Echo von Insel 20/3/0, Sepat", "Beta von Sepat", "und 2 weitere")]
    public async Task DeliveryCellShowsThreeRoutesThenCount(UiLanguage language, string zulu, string echo, string beta, string more)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        var sepat = PageTestHost.Stop(1, "Sepat");
        RouteDelivery[] deliveries = [
                                         Delivery(1, "Calm", 0, 0, sepat),
                                         Delivery(2, "Zulu", 1, 0, sepat),
                                         Delivery(3, "Beta", 0, 0, sepat),
                                         Delivery(4, "Delta", 0, 0, sepat),
                                         Delivery(5, "Echo", 0, 1, PageTestHost.Stop(3, null), sepat)
                                     ];

        // Act
        var cell = Render(context, language, deliveries);

        // Assert
        var text = Normalize(string.Concat(cell.Nodes.Select(node => node.TextContent)));

        Assert.AreSequenceEqual(PageTestHost.Expect(zulu, echo, beta), Blocks(cell), "The first three routes in page order should be named with their sources");
        Assert.AreSequenceEqual(PageTestHost.Expect($"/profiles/{_profile}/trade-routes#route-2", $"/profiles/{_profile}/trade-routes#route-5", $"/profiles/{_profile}/trade-routes#route-3"), [.. cell.FindAll("a").Select(link => link.GetAttribute("href") ?? string.Empty)], "Each route name should link to the trade routes page");
        Assert.EndsWith(more, text, "The other routes should be counted");
        Assert.DoesNotContain("Calm", text, "A fourth route should not be named");
    }

    /// <summary>
    /// A route that no other island loads the good for stands alone, without the word before the islands.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English)]
    [DataRow(UiLanguage.German)]
    public async Task DeliveryCellWithoutSourceShowsNameAlone(UiLanguage language)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();

        // Act
        var cell = Render(context, language, Delivery(1, "Barley - Copper", 0, 0));

        // Assert
        Assert.AreEqual("Barley - Copper", Normalize(string.Concat(cell.Nodes.Select(node => node.TextContent))), "The route should stand alone");
    }

    /// <summary>
    /// A good in deficit that no route delivers shows the plain text, without a link or a problem colour.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The text</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English, "No route")]
    [DataRow(UiLanguage.German, "Keine Route")]
    public async Task DeliveryCellWithoutRouteShowsPlainText(UiLanguage language, string expected)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();

        // Act
        var cell = Render(context, language);

        // Assert
        Assert.AreEqual(expected, Normalize(string.Concat(cell.Nodes.Select(node => node.TextContent))), "The cell should say that no route delivers");
        Assert.IsEmpty(cell.FindAll("a, .mud-error-text, .mud-warning-text"), "The text should have no link and no problem colour");
    }

    /// <summary>
    /// Route and island names that look like markup appear as text.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC14")]
    public async Task DeliveryCellMarkupNamesShownAsText()
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();

        // Act
        var cell = Render(context, UiLanguage.English, Delivery(1, "<b>R</b>", 0, 0, PageTestHost.Stop(1, "<img src=x>")));

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("<b>R</b> from <img src=x>"), Blocks(cell), "The names should appear as text");
        Assert.IsEmpty(cell.FindAll("b, img"), "No name should become markup");
    }

    /// <summary>
    /// Each name is a text of its own in the render tree, the string of the view itself, and no frame holds it joined with
    /// other text.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task DeliveryCellRendersEachSourceNameAsOwnText()
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        await using var renderer = new FrameRenderer(context.Services);
        var sepat = string.Concat("Sep", "at");
        var latium = string.Concat("Lat", "ium");
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
                                                      {
                                                          [nameof(DeliveryCell.ProfileId)] = _profile,
                                                          [nameof(DeliveryCell.Deliveries)] = new[] { Delivery(1, "R", 0, 0, PageTestHost.Stop(1, sepat), PageTestHost.Stop(2, latium)) },
                                                          [nameof(DeliveryCell.Language)] = UiLanguage.English,
                                                          [nameof(DeliveryCell.Texts)] = UiTexts.For(UiLanguage.English)
                                                      });

        // Act
        var strings = await renderer.RenderStringsAsync<DeliveryCell>(parameters);

        // Assert
        Assert.Contains(text => ReferenceEquals(text, sepat), strings, "The first source name should be a text of its own, the view's string");
        Assert.Contains(text => ReferenceEquals(text, latium), strings, "The second source name should be a text of its own, the view's string");
        Assert.IsEmpty(strings.Where(text => (text.Contains(sepat, StringComparison.Ordinal) && ReferenceEquals(text, sepat) == false) || (text.Contains(latium, StringComparison.Ordinal) && ReferenceEquals(text, latium) == false)).ToList(), "No frame should hold a joined or copied text");
    }

    /// <summary>
    /// A source the server knows is a link to its island's page with the shown name as its text, an unnamed island and a
    /// name that looks like markup included.
    /// </summary>
    /// <param name="name">The island name</param>
    /// <param name="shown">The shown name</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow("Sepat", "Sepat")]
    [DataRow("", "Unnamed island")]
    [DataRow("<b>Sepat</b>", "<b>Sepat</b>")]
    public async Task DeliveryCellKnownSourceLinksToIsland(string name, string shown)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();

        // Act
        var cell = RenderLinked(context, UiLanguage.English, Delivery(1, "R", 0, 0, PageTestHost.Stop(1, name)));

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect($"{shown}|{PageTestHost.IslandAddress(_profile, 20, 1)}"), PageTestHost.Links(cell.FindAll(IslandLinkSelector)), "The source should link to its island's page");
        Assert.IsEmpty(cell.FindAll("b"), "No name should become markup");
    }

    /// <summary>
    /// The links of one island in two routes hold the same address instance.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC6")]
    public async Task DeliveryCellSharesOneAddressPerIsland()
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        await using var renderer = new FrameRenderer(context.Services);
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
                                                      {
                                                          [nameof(DeliveryCell.ProfileId)] = _profile,
                                                          [nameof(DeliveryCell.Deliveries)] = new[] { Delivery(1, "A", 0, 0, PageTestHost.Stop(1, "Sepat")), Delivery(2, "B", 0, 0, PageTestHost.Stop(1, "Sepat")) },
                                                          [nameof(DeliveryCell.Addresses)] = new IslandAddresses(_profile, null),
                                                          [nameof(DeliveryCell.Language)] = UiLanguage.English,
                                                          [nameof(DeliveryCell.Texts)] = UiTexts.For(UiLanguage.English)
                                                      });

        // Act
        var strings = await renderer.RenderStringsAsync<DeliveryCell>(parameters);

        // Assert
        var links = strings.Where(text => text == PageTestHost.IslandAddress(_profile, 20, 1)).ToList();

        Assert.HasCount(2, links, "Each route should link to the island");
        Assert.AreSame(links[0], links[1], "Both links should hold one address instance");
    }

    /// <summary>
    /// A source the server does not know is plain text with its fallback name, beside the link of a known one.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expected">The text of the block</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English, "R from Sepat, Island 20/3/0")]
    [DataRow(UiLanguage.German, "R von Sepat, Insel 20/3/0")]
    public async Task DeliveryCellUnknownSourceIsPlainText(UiLanguage language, string expected)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();

        // Act
        var cell = RenderLinked(context, language, Delivery(1, "R", 0, 0, PageTestHost.Stop(1, "Sepat"), PageTestHost.Stop(3, null)));

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect(expected), RouteBlocks(cell), "The unknown source should show its fallback name");
        Assert.AreSequenceEqual(PageTestHost.Expect($"Sepat|{PageTestHost.IslandAddress(_profile, 20, 1)}"), PageTestHost.Links(cell.FindAll(IslandLinkSelector)), "Only the known source should be a link");
    }

    /// <summary>
    /// With addresses the text of the cell is the one without them, and no link holds a separator or the word before the
    /// islands.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="sources">The text of the first route</param>
    /// <param name="unnamed">The text of an unnamed island</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "A from Sepat, Unnamed island, Island 20/3/0", "Unnamed island")]
    [DataRow(UiLanguage.German, "A von Sepat, Unbenannte Insel, Insel 20/3/0", "Unbenannte Insel")]
    public async Task DeliveryCellTextUnchangedAndSeparatorsOutsideLinks(UiLanguage language, string sources, string unnamed)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        RouteDelivery[] deliveries = [
                                         Delivery(1, "A", 0, 0, PageTestHost.Stop(1, "Sepat"), PageTestHost.Stop(2, string.Empty), PageTestHost.Stop(3, null)),
                                         Delivery(2, "B", 0, 0),
                                         Delivery(3, "C", 0, 0),
                                         Delivery(4, "D", 0, 0)
                                     ];
        var plain = Render(context, language, deliveries);

        // Act
        var cell = RenderLinked(context, language, deliveries);

        // Assert
        Assert.AreEqual(sources, RouteBlocks(cell)[0], "The sources should read as before");
        Assert.AreSequenceEqual(RouteBlocks(plain), RouteBlocks(cell), "The text should be the one without addresses");
        Assert.AreSequenceEqual(PageTestHost.Expect("Sepat", unnamed), [.. cell.FindAll(IslandLinkSelector).Select(link => link.TextContent)], "Each link should hold one island name and no separator or prefix");
    }

    /// <summary>
    /// A route that takes the good away is named with the islands it unloads it at after <c>to</c> or <c>nach</c>, and no link
    /// holds a separator or that word.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="line">The line of the route</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, "A to Sepat, Latium")]
    [DataRow(UiLanguage.German, "A nach Sepat, Latium")]
    public async Task DeliveryCellOutgoingNamesRouteThenIslands(UiLanguage language, string line)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();

        // Act
        var cell = RenderOutgoing(context, language, Delivery(1, "A", 0, 0, PageTestHost.Stop(1, "Sepat"), PageTestHost.Stop(2, "Latium")));

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect(line), RouteBlocks(cell), "The route should be followed by the islands it unloads at");
        Assert.AreSequenceEqual(PageTestHost.Expect("Sepat", "Latium"), [.. cell.FindAll(IslandLinkSelector).Select(link => link.TextContent)], "Each link should hold one island name and no separator or prefix");
    }

    /// <summary>
    /// Without a route that takes the good away the cell is empty, without the text of a good nothing delivers.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English)]
    [DataRow(UiLanguage.German)]
    public async Task DeliveryCellOutgoingWithoutRouteIsEmpty(UiLanguage language)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();

        // Act
        var cell = RenderOutgoing(context, language);

        // Assert
        Assert.AreEqual(string.Empty, Normalize(string.Concat(cell.Nodes.Select(node => node.TextContent))), "The cell should have no text");
        Assert.IsEmpty(cell.FindAll("*"), "The cell should have no element");
    }

    /// <summary>
    /// A route that takes the good away with no other island that unloads it is named alone, without <c>to</c> or <c>nach</c>.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English)]
    [DataRow(UiLanguage.German)]
    public async Task DeliveryCellOutgoingWithoutIslandShowsNameAlone(UiLanguage language)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();

        // Act
        var cell = RenderOutgoing(context, language, Delivery(1, "A", 0, 0));

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("A"), RouteBlocks(cell), "The route should be named alone");
        Assert.IsEmpty(cell.FindAll(IslandLinkSelector), "No island should be named");
    }

    /// <summary>
    /// Of more than three routes that take the good away the first three of the trade routes page's order are named, each with
    /// the islands it unloads at, then the number of the others.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="zulu">The first block</param>
    /// <param name="echo">The second block</param>
    /// <param name="beta">The third block</param>
    /// <param name="more">The text of the others</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "Zulu to Sepat", "Echo to Island 20/3/0, Sepat", "Beta to Sepat", "and 2 more")]
    [DataRow(UiLanguage.German, "Zulu nach Sepat", "Echo nach Insel 20/3/0, Sepat", "Beta nach Sepat", "und 2 weitere")]
    public async Task DeliveryCellOutgoingShowsThreeRoutesThenCount(UiLanguage language, string zulu, string echo, string beta, string more)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        var sepat = PageTestHost.Stop(1, "Sepat");
        RouteDelivery[] deliveries = [
                                         Delivery(1, "Calm", 0, 0, sepat),
                                         Delivery(2, "Zulu", 1, 0, sepat),
                                         Delivery(3, "Beta", 0, 0, sepat),
                                         Delivery(4, "Delta", 0, 0, sepat),
                                         Delivery(5, "Echo", 0, 1, PageTestHost.Stop(3, null), sepat)
                                     ];

        // Act
        var cell = RenderOutgoing(context, language, deliveries);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect(zulu, echo, beta, more), RouteBlocks(cell), "The first three routes in page order should be named, then the others counted");
    }

    /// <summary>
    /// An island the server knows is a link and an unknown one plain text, a route without a name shows the fallback, and
    /// names that look like markup are text.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="first">The line of the unnamed route</param>
    /// <param name="second">The line of the route with a markup name</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(UiLanguage.English, "Unnamed route to <img src=x>, Island 20/3/0", "<b>R</b> to Sepat")]
    [DataRow(UiLanguage.German, "Unbenannte Route nach <img src=x>, Insel 20/3/0", "<b>R</b> nach Sepat")]
    public async Task DeliveryCellOutgoingKnownIslandLinksUnknownIsPlainText(UiLanguage language, string first, string second)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        RouteDelivery[] deliveries = [
                                         Delivery(1, string.Empty, 1, 0, PageTestHost.Stop(1, "<img src=x>"), PageTestHost.Stop(3, null)),
                                         Delivery(2, "<b>R</b>", 0, 0, PageTestHost.Stop(2, "Sepat"))
                                     ];

        // Act
        var cell = RenderOutgoing(context, language, deliveries);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect(first, second), RouteBlocks(cell), "The names and fallbacks should appear as text");
        Assert.AreSequenceEqual(PageTestHost.Expect($"<img src=x>|{PageTestHost.IslandAddress(_profile, 20, 1)}", $"Sepat|{PageTestHost.IslandAddress(_profile, 20, 2)}"), PageTestHost.Links(cell.FindAll(IslandLinkSelector)), "Only the known islands should be links");
        Assert.IsEmpty(cell.FindAll("b, img"), "No name should become markup");
    }

    /// <summary>
    /// Renders the cell of the routes that take a good away.
    /// </summary>
    /// <param name="context">The context</param>
    /// <param name="language">The language shown</param>
    /// <param name="deliveries">The deliveries</param>
    /// <returns>The rendered cell</returns>
    private static IRenderedComponent<DeliveryCell> RenderOutgoing(BunitContext context, UiLanguage language, params RouteDelivery[] deliveries)
    {
        return context.Render<DeliveryCell>(parameters => parameters.Add(cell => cell.ProfileId, _profile)
                                                                    .Add(cell => cell.IsOutgoing, true)
                                                                    .Add(cell => cell.Deliveries, deliveries)
                                                                    .Add(cell => cell.Addresses, new IslandAddresses(_profile, null))
                                                                    .Add(cell => cell.Language, language)
                                                                    .Add(cell => cell.Texts, UiTexts.For(language)));
    }

    /// <summary>
    /// Renders the cell with the addresses of the profile.
    /// </summary>
    /// <param name="context">The context</param>
    /// <param name="language">The language shown</param>
    /// <param name="deliveries">The deliveries</param>
    /// <returns>The rendered cell</returns>
    private static IRenderedComponent<DeliveryCell> RenderLinked(BunitContext context, UiLanguage language, params RouteDelivery[] deliveries)
    {
        return context.Render<DeliveryCell>(parameters => parameters.Add(cell => cell.ProfileId, _profile)
                                                                    .Add(cell => cell.Deliveries, deliveries)
                                                                    .Add(cell => cell.Addresses, new IslandAddresses(_profile, null))
                                                                    .Add(cell => cell.Language, language)
                                                                    .Add(cell => cell.Texts, UiTexts.For(language)));
    }

    /// <summary>
    /// Gives the text of each block of the cell, the count of the other routes included.
    /// </summary>
    /// <param name="cell">The rendered cell</param>
    /// <returns>The texts</returns>
    private static List<string> RouteBlocks(IRenderedComponent<DeliveryCell> cell)
    {
        return [.. cell.FindAll("div").Select(block => Normalize(block.TextContent))];
    }

    /// <summary>
    /// Renders the cell.
    /// </summary>
    /// <param name="context">The context</param>
    /// <param name="language">The language shown</param>
    /// <param name="deliveries">The deliveries</param>
    /// <returns>The rendered cell</returns>
    private static IRenderedComponent<DeliveryCell> Render(BunitContext context, UiLanguage language, params RouteDelivery[] deliveries)
    {
        return context.Render<DeliveryCell>(parameters => parameters.Add(cell => cell.ProfileId, _profile)
                                                                    .Add(cell => cell.Deliveries, deliveries)
                                                                    .Add(cell => cell.Language, language)
                                                                    .Add(cell => cell.Texts, UiTexts.For(language)));
    }

    /// <summary>
    /// Creates a delivery of a route with one ship and its sources.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="name">The route name</param>
    /// <param name="majorProblems">The major problems</param>
    /// <param name="lostShips">The lost ships</param>
    /// <param name="sources">The sources</param>
    /// <returns>The delivery</returns>
    private static RouteDelivery Delivery(int id, string name, int majorProblems, int lostShips, params TradeRouteStop[] sources)
    {
        return new RouteDelivery
               {
                   Route = new TradeRouteView
                           {
                               Id = id,
                               Name = name,
                               Folder = "F",
                               MajorProblems = majorProblems,
                               MinorProblems = 0,
                               Ships = 1,
                               LostShips = lostShips,
                               Stations = sources
                           },
                   Islands = sources
               };
    }

    /// <summary>
    /// Gives the text of the block of each linked route.
    /// </summary>
    /// <param name="cell">The rendered cell</param>
    /// <returns>The texts</returns>
    private static List<string> Blocks(IRenderedComponent<DeliveryCell> cell)
    {
        return [.. cell.FindAll("a").Select(link => Normalize(link.Closest("div, p, li")?.TextContent ?? string.Empty))];
    }

    /// <summary>
    /// Collapses the white space of a text.
    /// </summary>
    /// <param name="text">The text</param>
    /// <returns>The text with single spaces</returns>
    private static string Normalize(string text)
    {
        return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    #endregion // Methods
}