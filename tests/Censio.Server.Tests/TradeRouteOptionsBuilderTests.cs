using System.Globalization;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="TradeRouteOptionsBuilder" />.
/// </summary>
[TestClass]
public sealed class TradeRouteOptionsBuilderTests
{
    #region Methods

    /// <summary>
    /// Every distinct folder is offered once, ordered ordinally by its text with the dash of the empty folder first, each
    /// with its number of routes; a folder literally named like the dash is a second option.
    /// </summary>
    [TestMethod]
    [TestCategory("AC1")]
    public void TradeRouteOptionsBuilderFoldersListedOnceInOrderWithCounts()
    {
        // Arrange
        var routes = CreateView([],
                                CreateRoute(1, "beta", [], []),
                                CreateRoute(2, "–", [], []),
                                CreateRoute(3, string.Empty, [], []),
                                CreateRoute(4, "Albion > Latium", [], []),
                                CreateRoute(5, "albion", [], []),
                                CreateRoute(6, "Albion", [], []),
                                CreateRoute(7, "Zeta", [], []),
                                CreateRoute(8, string.Empty, [], []),
                                CreateRoute(9, "Albion", [], []));

        // Act
        var options = TradeRouteOptionsBuilder.Build(routes, UiLanguage.English);

        // Assert
        string[] expected = [
                                "<> –|– x2",
                                "<Albion> Albion|Albion x2",
                                "<Albion > Latium> Albion > Latium|Albion > Latium x1",
                                "<Zeta> Zeta|Zeta x1",
                                "<albion> albion|albion x1",
                                "<beta> beta|beta x1",
                                "<–> –|– x1"
                            ];

        Assert.AreSequenceEqual(expected, DescribeFolders(options), "Each folder should be offered once in ordinal order with its number of routes, the empty one first");
    }

    /// <summary>
    /// Every island that is a station of a route is offered once, named as the stations column names it, ordered by name
    /// ignoring letter case, each with the number of distinct routes that stop there.
    /// </summary>
    /// <param name="language">The language that orders the options</param>
    /// <param name="expected">The expected options, joined by semicolons</param>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, "3245/1/0 alpha|alpha x2;3245/2/0 Beta|Beta x1;20/5/1 Island 20/5/1|Insel 20/5/1 x1;3245/4/0 Uncle|Uncle x1;3245/3/0 Unnamed island|Unbenannte Insel x1")]
    [DataRow(UiLanguage.German, "3245/1/0 alpha|alpha x2;3245/2/0 Beta|Beta x1;20/5/1 Island 20/5/1|Insel 20/5/1 x1;3245/3/0 Unnamed island|Unbenannte Insel x1;3245/4/0 Uncle|Uncle x1")]
    public void TradeRouteOptionsBuilderStationsNamedOrderedAndCounted(UiLanguage language, string expected)
    {
        // Arrange
        var alpha = CreateStop(3245, 1, 0, "alpha");
        var routes = CreateView([],
                                CreateRoute(1, "F", [alpha, CreateStop(3245, 2, 0, "Beta"), alpha], []),
                                CreateRoute(2, "F", [alpha, CreateStop(20, 5, 1, null), CreateStop(3245, 3, 0, string.Empty), CreateStop(3245, 4, 0, "Uncle")], []),
                                CreateRoute(3, "F", [], []));

        // Act
        var options = TradeRouteOptionsBuilder.Build(routes, language);

        // Assert
        Assert.AreEqual(expected, string.Join(';', DescribeStations(options)), "Each island should be offered once, ordered by its shown name in the language, with its number of distinct routes");
    }

    /// <summary>
    /// Island names equal ignoring letter case get the island's key appended, in each language, and are ordered by the
    /// numbers of the key.
    /// </summary>
    [TestMethod]
    [TestCategory("AC3")]
    public void TradeRouteOptionsBuilderEqualIslandNamesGetTheirKey()
    {
        // Arrange
        var routes = CreateView([],
                                CreateRoute(1,
                                            "F",
                                            [
                                                CreateStop(3245, 10, 0, "Haven"),
                                                CreateStop(3245, 7, 0, "Havenside"),
                                                CreateStop(3245, 4, 1, string.Empty),
                                                CreateStop(3245, 2, 0, "haven"),
                                                CreateStop(3245, 3, 0, string.Empty)
                                            ],
                                            []));

        // Act
        var options = TradeRouteOptionsBuilder.Build(routes, UiLanguage.English);

        // Assert
        string[] expected = [
                                "3245/2/0 haven (3245/2/0)|haven (3245/2/0) x1",
                                "3245/10/0 Haven (3245/10/0)|Haven (3245/10/0) x1",
                                "3245/7/0 Havenside|Havenside x1",
                                "3245/3/0 Unnamed island (3245/3/0)|Unbenannte Insel (3245/3/0) x1",
                                "3245/4/1 Unnamed island (3245/4/1)|Unbenannte Insel (3245/4/1) x1"
                            ];

        Assert.AreSequenceEqual(expected, DescribeStations(options), "Equal names should get their key appended and be ordered by the key's numbers");
    }

    /// <summary>
    /// Every good of the view is offered once with its name and icon, ordered by the shown name ignoring letter case, each
    /// with the number of routes that carry it.
    /// </summary>
    /// <param name="language">The language that orders the options</param>
    /// <param name="expected">The expected options, joined by semicolons</param>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "20 Apple|Zapfen icon-apple x1;10 beer|Bier <none> x2;30 Cider|Apfelwein <none> x1")]
    [DataRow(UiLanguage.German, "30 Cider|Apfelwein <none> x1;10 beer|Bier <none> x2;20 Apple|Zapfen icon-apple x1")]
    public void TradeRouteOptionsBuilderGoodsNamedOrderedAndCounted(UiLanguage language, string expected)
    {
        // Arrange
        var routes = CreateView([CreateGood(10, "beer", "Bier", null), CreateGood(20, "Apple", "Zapfen", "icon-apple"), CreateGood(30, "Cider", "Apfelwein", null)],
                                CreateRoute(1, "F", [], [10, 20]),
                                CreateRoute(2, "F", [], [30, 10]),
                                CreateRoute(3, "F", [], []));

        // Act
        var options = TradeRouteOptionsBuilder.Build(routes, language);

        // Assert
        Assert.AreEqual(expected, string.Join(';', DescribeGoods(options)), "Each good should be offered once, ordered by its shown name in the language, with its icon and number of routes");
    }

    /// <summary>
    /// Good names equal ignoring letter case get the GUID appended in the language in which they are equal, and are ordered
    /// by the name without that addition, then by GUID.
    /// </summary>
    /// <param name="language">The language that orders the options</param>
    /// <param name="expected">The expected options, joined by semicolons</param>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "7 Timber|Holz (7) <none> x1;5 wood (5)|Bauholz <none> x1;1010017 Wood (1010017)|Holz (1010017) <none> x1")]
    [DataRow(UiLanguage.German, "5 wood (5)|Bauholz <none> x1;7 Timber|Holz (7) <none> x1;1010017 Wood (1010017)|Holz (1010017) <none> x1")]
    public void TradeRouteOptionsBuilderEqualGoodNamesGetTheirGuid(UiLanguage language, string expected)
    {
        // Arrange
        var routes = CreateView([CreateGood(1010017, "Wood", "Holz", null), CreateGood(5, "wood", "Bauholz", null), CreateGood(7, "Timber", "Holz", null)],
                                CreateRoute(1, "F", [], [1010017, 5, 7]));

        // Act
        var options = TradeRouteOptionsBuilder.Build(routes, language);

        // Assert
        Assert.AreEqual(expected, string.Join(';', DescribeGoods(options)), "Names equal in a language should get the GUID in that language");
    }

    /// <summary>
    /// Creates the view of the trade routes.
    /// </summary>
    /// <param name="goods">The goods the routes carry</param>
    /// <param name="routes">The routes</param>
    /// <returns>The view</returns>
    private static TradeRoutesView CreateView(IReadOnlyList<GoodsItem> goods, params TradeRouteView[] routes)
    {
        return new TradeRoutesView
               {
                   AsOf = DateTimeOffset.UnixEpoch,
                   Routes = routes,
                   Goods = goods
               };
    }

    /// <summary>
    /// Creates a route.
    /// </summary>
    /// <param name="id">The ID</param>
    /// <param name="folder">The folder</param>
    /// <param name="stations">The stops</param>
    /// <param name="goods">The product GUIDs carried</param>
    /// <returns>The route</returns>
    private static TradeRouteView CreateRoute(int id, string folder, IReadOnlyList<TradeRouteStop> stations, IReadOnlyList<int> goods)
    {
        return new TradeRouteView
               {
                   Id = id,
                   Name = "Route",
                   Folder = folder,
                   MajorProblems = 0,
                   MinorProblems = 0,
                   Ships = 1,
                   LostShips = 0,
                   Stations = stations,
                   Goods = goods
               };
    }

    /// <summary>
    /// Creates a stop.
    /// </summary>
    /// <param name="sessionGuid">The session GUID</param>
    /// <param name="islandId">The island ID</param>
    /// <param name="areaIndex">The area index</param>
    /// <param name="name">The island name, or <see langword="null" /> for none</param>
    /// <returns>The stop</returns>
    private static TradeRouteStop CreateStop(int sessionGuid, byte islandId, byte areaIndex, string? name)
    {
        return new TradeRouteStop
               {
                   Island = new IslandKey(sessionGuid, islandId, areaIndex),
                   Name = name
               };
    }

    /// <summary>
    /// Creates a good of the view.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="english">The English name</param>
    /// <param name="german">The German name</param>
    /// <param name="icon">The icon reference, or <see langword="null" /></param>
    /// <returns>The good</returns>
    private static GoodsItem CreateGood(int productGuid, string english, string german, string? icon)
    {
        return new GoodsItem
               {
                   ProductGuid = productGuid,
                   Name = new ShownName
                          {
                              English = english,
                              German = german
                          },
                   IconReference = icon
               };
    }

    /// <summary>
    /// Describes the folder options in their order.
    /// </summary>
    /// <param name="options">The options</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeFolders(TradeRouteFilterOptions options)
    {
        return [.. options.Folders.Select(option => $"<{option.Key}> {option.Name.English}|{option.Name.German} x{option.RouteCount.ToString(CultureInfo.InvariantCulture)}")];
    }

    /// <summary>
    /// Describes the station options in their order.
    /// </summary>
    /// <param name="options">The options</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeStations(TradeRouteFilterOptions options)
    {
        return [.. options.Stations.Select(option => $"{option.Key.SessionGuid}/{option.Key.IslandId}/{option.Key.AreaIndex} {option.Name.English}|{option.Name.German} x{option.RouteCount.ToString(CultureInfo.InvariantCulture)}")];
    }

    /// <summary>
    /// Describes the good options in their order.
    /// </summary>
    /// <param name="options">The options</param>
    /// <returns>The lines</returns>
    private static List<string> DescribeGoods(TradeRouteFilterOptions options)
    {
        return [.. options.Goods.Select(option => $"{option.Key} {option.Name.English}|{option.Name.German} {option.IconReference ?? "<none>"} x{option.RouteCount.ToString(CultureInfo.InvariantCulture)}")];
    }

    #endregion // Methods
}