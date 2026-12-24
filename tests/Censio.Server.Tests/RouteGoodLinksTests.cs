namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="RouteGoodLinks" />.
/// </summary>
[TestClass]
public sealed class RouteGoodLinksTests
{
    #region Fields

    /// <summary>
    /// The profile of the tests.
    /// </summary>
    private static readonly Guid _profile = new("11111111-1111-4111-8111-111111111111");

    #endregion // Fields

    #region Methods

    /// <summary>
    /// The goods of a route are ordered by the shown name, ordinal with letter case ignored, then by product GUID, and a
    /// name is compared whole, also beyond the length a link shows.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="order">The product GUIDs in the expected order</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiLanguage.English, "2,4,21,22,40,39,1,3")]
    [DataRow(UiLanguage.German, "1,3,21,22,40,39,2,4")]
    public void RouteGoodLinksOrderByShownNameThenGuid(UiLanguage language, string order)
    {
        // Arrange
        var longName = new string('x', 300);
        GoodsItem[] goods = [
                                PageTestHost.Item(1, "Zebra", "apfel"),
                                PageTestHost.Item(2, "apple", "Zucker"),
                                PageTestHost.Item(3, "\u00C4hre", "Brot"),
                                PageTestHost.Item(4, "Bread", "\u00C4hre"),
                                PageTestHost.Item(22, "Same", "Gleich"),
                                PageTestHost.Item(21, "Same", "Gleich"),
                                PageTestHost.Item(39, longName + "b", longName + "b"),
                                PageTestHost.Item(40, longName + "a", longName + "a")
                            ];
        var route = Route([22, 1, 2, 3, 4, 39, 21, 40]);

        // Act
        var links = PageTestHost.GoodLinks(_profile, [route], language, goods).LinksOf(route);

        // Assert
        var expected = order.Split(',').Select(guid => PageTestHost.GoodAddress(_profile, int.Parse(guid, System.Globalization.CultureInfo.InvariantCulture))).ToList();

        Assert.AreSequenceEqual(expected, [.. links.Select(link => link.Address)], "The links should be ordered by name, then GUID");
    }

    /// <summary>
    /// A link shows at most 256 UTF-16 code units of a name; a longer one ends in an ellipsis and is never cut inside a
    /// surrogate pair.
    /// </summary>
    /// <param name="leading">The number of letters before the pair</param>
    /// <param name="hasPair">Whether a surrogate pair follows the letters</param>
    /// <param name="trailing">The number of letters after the pair</param>
    /// <param name="kept">The number of leading letters shown</param>
    /// <param name="keepsPair">Whether the pair is shown</param>
    /// <param name="isCut">Whether the name is cut</param>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(256, false, 0, 256, false, false)]
    [DataRow(257, false, 0, 255, false, true)]
    [DataRow(254, true, 0, 254, true, false)]
    [DataRow(254, true, 2, 254, false, true)]
    [DataRow(253, true, 5, 253, true, true)]
    public void RouteGoodLinksCutLongNames(int leading, bool hasPair, int trailing, int kept, bool keepsPair, bool isCut)
    {
        // Arrange
        var pair = char.ConvertFromUtf32(0x1F600);
        var name = $"{new string('a', leading)}{(hasPair ? pair : string.Empty)}{new string('b', trailing)}";
        var expected = $"{new string('a', kept)}{(keepsPair ? pair : string.Empty)}{(isCut ? "\u2026" : string.Empty)}";
        var route = Route([7]);

        // Act
        var link = PageTestHost.GoodLinks(_profile, [route], UiLanguage.English, PageTestHost.Item(7, name, name)).LinksOf(route).Single();

        // Assert
        Assert.AreEqual(expected, link.Name, "The link should show the name within its bound");
    }

    /// <summary>
    /// Creates a route that carries goods.
    /// </summary>
    /// <param name="goods">The product GUIDs</param>
    /// <returns>The route</returns>
    private static TradeRouteView Route(IReadOnlyList<int> goods)
    {
        return PageTestHost.RouteView(1, "A", [], goods);
    }

    #endregion // Methods
}