using Bunit;

using Censio.Server.Components;

using Microsoft.AspNetCore.Components;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="TradeRoutesTable" />.
/// </summary>
[TestClass]
public sealed class TradeRoutesTableTests
{
    #region Fields

    /// <summary>
    /// The profile of the tests.
    /// </summary>
    private static readonly Guid _profile = new("11111111-1111-4111-8111-111111111111");

    #endregion // Fields

    #region Methods

    /// <summary>
    /// With addresses the text of the stations is the one without them, and no link holds a separator.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="stations">The text of the stations of the first route</param>
    /// <param name="unnamed">The text of an unnamed island</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "Sepat → Unnamed island → Island 20/3/0", "Unnamed island")]
    [DataRow(UiLanguage.German, "Sepat → Unbenannte Insel → Insel 20/3/0", "Unbenannte Insel")]
    public async Task TradeRoutesTableStationsTextUnchangedAndSeparatorsOutsideLinks(UiLanguage language, string stations, string unnamed)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        TradeRouteView[] routes = [
                                      Route(1, "A", PageTestHost.Stop(1, "Sepat"), PageTestHost.Stop(2, string.Empty), PageTestHost.Stop(3, null)),
                                      Route(2, "B")
                                  ];
        var plain = Render(context, routes, language, null);

        // Act
        var table = Render(context, routes, language, new IslandAddresses(_profile, null));

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect(stations, "–"), StationTexts(table), "The stations should read as before");
        Assert.AreSequenceEqual(StationTexts(plain), StationTexts(table), "The text should be the one without addresses");
        Assert.AreSequenceEqual(PageTestHost.Expect("Sepat", unnamed), [.. table.FindAll("tbody td:last-child a").Select(link => link.TextContent)], "Each link should hold one island name and no separator");
    }

    /// <summary>
    /// The links of one island hold the same address instance, a second island's another one.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task TradeRoutesTableSharesOneAddressPerIsland()
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        await using var renderer = new FrameRenderer(context.Services);
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
                                                      {
                                                          [nameof(TradeRoutesTable.Routes)] = new[] { Route(1, "A", PageTestHost.Stop(1, "Sepat"), PageTestHost.Stop(2, "Latium"), PageTestHost.Stop(1, "Sepat")) },
                                                          [nameof(TradeRoutesTable.Addresses)] = new IslandAddresses(_profile, null)
                                                      });

        // Act
        var strings = await renderer.RenderStringsAsync<TradeRoutesTable>(parameters);

        // Assert
        var links = strings.Where(text => text.Contains("/islands/", StringComparison.Ordinal)).ToList();

        Assert.AreSequenceEqual(PageTestHost.Expect(PageTestHost.IslandAddress(_profile, 20, 1), PageTestHost.IslandAddress(_profile, 20, 2), PageTestHost.IslandAddress(_profile, 20, 1)), links, "Each station should hold the address of its island");
        Assert.AreSame(links[0], links[2], "Both stations of the island should hold one address instance");
    }

    /// <summary>
    /// The style sheet gives the island links the colour of the route name links and their underline on hover, focus and
    /// activation, and both cells that hold them carry the class of those rules.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task CensioStyleSheetStationLinksLookLikeRouteLinks()
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        var delivery = new RouteDelivery
                       {
                           Route = Route(1, "A", PageTestHost.Stop(1, "Sepat")),
                           Islands = [PageTestHost.Stop(1, "Sepat")]
                       };

        // Act
        var style = RepositoryDocument.Read("src/Censio.Server/wwwroot/css/censio.css");
        var table = Render(context, [delivery.Route], UiLanguage.English, null);
        var cell = context.Render<DeliveryCell>(parameters => parameters.Add(deliveries => deliveries.Deliveries, [delivery]));

        // Assert
        Assert.MatchesRegex(@"\.censio-frame \.censio-island-links a\s*[,{][^}]*\bcolor:\s*var\(--mud-palette-primary\);", style, "The links should have the primary colour");
        Assert.MatchesRegex(@"\.censio-frame \.censio-island-links a:hover\s*[,{][^}]*text-decoration:\s*underline;", style, "A hovered link should be underlined");
        Assert.MatchesRegex(@"\.censio-frame \.censio-island-links a:focus-visible\s*[,{][^}]*text-decoration:\s*underline;", style, "A focused link should be underlined");
        Assert.MatchesRegex(@"\.censio-frame \.censio-island-links a:active\s*[,{][^}]*text-decoration:\s*underline;", style, "An activated link should be underlined");
        Assert.Contains("censio-island-links", table.Find("tbody td:last-child").ClassList, "The stations cell should carry the class");
        Assert.Contains("censio-island-links", cell.Find("div").ClassList, "The block of a delivering route should carry the class");
    }

    /// <summary>
    /// The goods column is last, headed in the language shown, and a route's cell lists its goods by name, separated by
    /// commas.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="header">The header of the column</param>
    /// <param name="cell">The text of the route's cell</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, "Goods", "Clay, Wood")]
    [DataRow(UiLanguage.German, "Waren", "Holz, Lehm")]
    public async Task TradeRoutesTableGoodsColumnIsLastAndListsEachGoodOnce(UiLanguage language, string header, string cell)
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        TradeRouteView[] routes = [RouteWithGoods(1, 7, 9)];

        // Act
        var table = RenderWithGoods(context, routes, language, PageTestHost.Item(7, "Wood", "Holz"), PageTestHost.Item(9, "Clay", "Lehm"));

        // Assert
        Assert.AreEqual(header, table.FindAll("thead th")[^1].TextContent.Trim(), "The goods column should be the last one");
        Assert.HasCount(8, table.FindAll("tbody td"), "The row should hold one cell for the goods after the stations");
        Assert.AreEqual(cell, table.FindAll("tbody td")[^1].TextContent.Trim(), "The cell should list each good once");
    }

    /// <summary>
    /// The goods are plain links that hold one name each and no separator, in a cell that carries the class of the station
    /// links.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task TradeRoutesTableGoodLinksHoldNoSeparatorAndCarryStyleClass()
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        TradeRouteView[] routes = [RouteWithGoods(1, 7, 9)];

        // Act
        var table = RenderWithGoods(context, routes, UiLanguage.English, PageTestHost.Item(7, "Wood", "Holz"), PageTestHost.Item(9, "Clay", "Lehm"));

        // Assert
        var cell = table.Find("tbody td:nth-child(8)");
        var links = cell.QuerySelectorAll("a").ToList();

        Assert.AreSequenceEqual(PageTestHost.Expect($"Clay|{PageTestHost.GoodAddress(_profile, 9)}", $"Wood|{PageTestHost.GoodAddress(_profile, 7)}"), PageTestHost.Links(links), "Each link should hold one good's name and address");
        Assert.AreSequenceEqual(PageTestHost.Expect("href", "href"), [.. links.SelectMany(link => link.Attributes.Select(attribute => attribute.Name))], "Each link should be a plain anchor");
        Assert.AreEqual("Clay, Wood", cell.TextContent.Trim(), "The separator should lie between the links");
        Assert.Contains("censio-island-links", cell.ClassList, "The goods cell should carry the class of the station links");
    }

    /// <summary>
    /// All links of a good hold the same address instance.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task TradeRoutesTableSharesOneAddressPerGood()
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        await using var renderer = new FrameRenderer(context.Services);
        TradeRouteView[] routes = [RouteWithGoods(1, 7), RouteWithGoods(2, 7)];
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
                                                      {
                                                          [nameof(TradeRoutesTable.Routes)] = routes,
                                                          [nameof(TradeRoutesTable.GoodLinks)] = PageTestHost.GoodLinks(_profile, routes, UiLanguage.English, PageTestHost.Item(7, "Wood", "Holz"))
                                                      });

        // Act
        var strings = await renderer.RenderStringsAsync<TradeRoutesTable>(parameters);

        // Assert
        var links = strings.Where(text => text.Contains("/goods/", StringComparison.Ordinal)).ToList();

        Assert.HasCount(2, links, "Each route should hold one link of the good");
        Assert.AreSame(links[0], links[1], "Both links of the good should hold one address instance");
    }

    /// <summary>
    /// A route without goods in a set with goods shows a dash.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task TradeRoutesTableRouteWithoutGoodsShowsDash()
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        TradeRouteView[] routes = [RouteWithGoods(1, 7), RouteWithGoods(2)];

        // Act
        var table = RenderWithGoods(context, routes, UiLanguage.English, PageTestHost.Item(7, "Wood", "Holz"));

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect("Wood", "–"), [.. table.FindAll("tbody td:nth-child(8)").Select(cell => cell.TextContent.Trim())], "The route without goods should show a dash");
    }

    /// <summary>
    /// A name that looks like markup is text, and two goods of one name are two links.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task TradeRoutesTableGoodNamesAreTextAndEqualNamesTwoLinks()
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        TradeRouteView[] routes = [RouteWithGoods(1, 7, 8, 9)];

        // Act
        var table = RenderWithGoods(context, routes, UiLanguage.English, PageTestHost.Item(7, "<b>Wood</b>", "Holz"), PageTestHost.Item(8, "Wood", "Holz"), PageTestHost.Item(9, "Wood", "Holz"));

        // Assert
        string[] expected = [
                                $"<b>Wood</b>|{PageTestHost.GoodAddress(_profile, 7)}",
                                $"Wood|{PageTestHost.GoodAddress(_profile, 8)}",
                                $"Wood|{PageTestHost.GoodAddress(_profile, 9)}"
                            ];

        Assert.AreSequenceEqual(expected, PageTestHost.Links(table.FindAll("tbody td:nth-child(8) a")), "Each good should be a link with its characters as text");
        Assert.IsEmpty(table.FindAll("tbody b"), "No name should be rendered as markup");
    }

    /// <summary>
    /// A route of 256 stations and 512 goods shows every good.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task TradeRoutesTableShowsEveryGoodOfLargeRoute()
    {
        // Arrange
        await using var context = PageTestHost.CreateComponentContext();
        var goods = Enumerable.Range(1000, 512).ToArray();
        TradeRouteStop[] stations = [.. Enumerable.Range(0, 256).Select(index => PageTestHost.Stop((byte)index, "Sepat"))];
        TradeRouteView[] routes = [PageTestHost.RouteView(1, "A", stations, goods)];

        // Act
        var table = RenderWithGoods(context, routes, UiLanguage.English, [.. goods.Select(good => PageTestHost.Item(good, $"Good {good}", $"Ware {good}"))]);

        // Assert
        Assert.AreSequenceEqual([.. goods.Select(good => $"Good {good}")], [.. table.FindAll("tbody td:nth-child(8) a").Select(link => link.TextContent)], "Every good of the route should be shown");
    }

    /// <summary>
    /// Renders the table with the goods column of the test profile.
    /// </summary>
    /// <param name="context">The context</param>
    /// <param name="routes">The routes</param>
    /// <param name="language">The language shown</param>
    /// <param name="goods">The goods of the view</param>
    /// <returns>The rendered table</returns>
    private static IRenderedComponent<TradeRoutesTable> RenderWithGoods(BunitContext context, IReadOnlyList<TradeRouteView> routes, UiLanguage language, params GoodsItem[] goods)
    {
        return context.Render<TradeRoutesTable>(parameters => parameters.Add(table => table.Routes, routes)
                                                                        .Add(table => table.GoodLinks, PageTestHost.GoodLinks(_profile, routes, language, goods))
                                                                        .Add(table => table.Language, language)
                                                                        .Add(table => table.Texts, UiTexts.For(language)));
    }

    /// <summary>
    /// Creates a route without stations that carries goods.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="goods">The product GUIDs</param>
    /// <returns>The route</returns>
    private static TradeRouteView RouteWithGoods(int id, params int[] goods)
    {
        return PageTestHost.RouteView(id, $"R{id}", [], goods);
    }

    /// <summary>
    /// Renders the table.
    /// </summary>
    /// <param name="context">The context</param>
    /// <param name="routes">The routes</param>
    /// <param name="language">The language shown</param>
    /// <param name="addresses">The addresses, or <see langword="null" /></param>
    /// <returns>The rendered table</returns>
    private static IRenderedComponent<TradeRoutesTable> Render(BunitContext context, IReadOnlyList<TradeRouteView> routes, UiLanguage language, IslandAddresses? addresses)
    {
        return context.Render<TradeRoutesTable>(parameters => parameters.Add(table => table.Routes, routes)
                                                                        .Add(table => table.Addresses, addresses)
                                                                        .Add(table => table.Language, language)
                                                                        .Add(table => table.Texts, UiTexts.For(language)));
    }

    /// <summary>
    /// Gives the text of the stations cell of each row with its runs of white space made one space.
    /// </summary>
    /// <param name="table">The rendered table</param>
    /// <returns>The texts</returns>
    private static List<string> StationTexts(IRenderedComponent<TradeRoutesTable> table)
    {
        return [.. table.FindAll("tbody td:last-child").Select(cell => string.Join(' ', cell.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))];
    }

    /// <summary>
    /// Creates a route of one ship without problems.
    /// </summary>
    /// <param name="id">The route ID</param>
    /// <param name="name">The name</param>
    /// <param name="stations">The stations</param>
    /// <returns>The route</returns>
    private static TradeRouteView Route(int id, string name, params TradeRouteStop[] stations)
    {
        return PageTestHost.RouteView(id, name, stations, []);
    }

    #endregion // Methods
}