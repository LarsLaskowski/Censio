using System.Globalization;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="TradeRouteFilter" />.
/// </summary>
[TestClass]
public sealed class TradeRouteFilterTests
{
    #region Methods

    /// <summary>
    /// A chosen folder lists exactly the routes of that folder, letter case respected; the empty folder lists only the
    /// routes without one.
    /// </summary>
    /// <param name="folder">The chosen folder</param>
    /// <param name="expected">The IDs of the listed routes</param>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow("Albion", "1,6")]
    [DataRow("Albion > Latium", "2")]
    [DataRow("albion", "4")]
    [DataRow("", "5")]
    public void TradeRouteFilterFolderMatchesExactly(string folder, string expected)
    {
        // Arrange
        IReadOnlyList<TradeRouteView> routes = [
                                                   CreateRoute(1, "Albion", [], []),
                                                   CreateRoute(2, "Albion > Latium", [], []),
                                                   CreateRoute(3, "Albionx", [], []),
                                                   CreateRoute(4, "albion", [], []),
                                                   CreateRoute(5, string.Empty, [], []),
                                                   CreateRoute(6, "Albion", [], [])
                                               ];
        var filter = new TradeRouteFilter
                     {
                         Folders = [CreateOption(folder)]
                     };

        // Act
        var listed = filter.Apply(routes);

        // Assert
        Assert.AreEqual(expected, DescribeIds(listed), "Only the routes of exactly the chosen folder should be listed");
    }

    /// <summary>
    /// With chosen islands, exactly the routes with a station on every one of them are listed, whatever the position, each
    /// once; choosing fewer widens the list.
    /// </summary>
    /// <param name="islands">The chosen island IDs</param>
    /// <param name="expected">The IDs of the listed routes</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow("1,2", "1,2,6")]
    [DataRow("1", "1,2,3,6")]
    [DataRow("1,2,3", "2")]
    public void TradeRouteFilterStationsMustAllBeStops(string islands, string expected)
    {
        // Arrange
        IReadOnlyList<TradeRouteView> routes = [
                                                   CreateRoute(1, "F", [1, 2], []),
                                                   CreateRoute(2, "F", [2, 3, 1], []),
                                                   CreateRoute(3, "F", [1], []),
                                                   CreateRoute(4, "F", [2], []),
                                                   CreateRoute(5, "F", [], []),
                                                   CreateRoute(6, "F", [1, 1, 2], [])
                                               ];
        var filter = new TradeRouteFilter
                     {
                         Stations = [.. Parse(islands).Select(island => CreateOption(new IslandKey(10, (byte)island, 0)))]
                     };

        // Act
        var listed = filter.Apply(routes);

        // Assert
        Assert.AreEqual(expected, DescribeIds(listed), "Only the routes stopping at every chosen island should be listed, each once and in order");
    }

    /// <summary>
    /// With chosen goods, exactly the routes that carry every one of them are listed.
    /// </summary>
    /// <param name="goods">The chosen product GUIDs</param>
    /// <param name="expected">The IDs of the listed routes</param>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow("100", "1,2,4")]
    [DataRow("100,200", "2,4")]
    [DataRow("300", "")]
    public void TradeRouteFilterGoodsMustAllBeCarried(string goods, string expected)
    {
        // Arrange
        IReadOnlyList<TradeRouteView> routes = [
                                                   CreateRoute(1, "F", [], [100]),
                                                   CreateRoute(2, "F", [], [200, 100]),
                                                   CreateRoute(3, "F", [], []),
                                                   CreateRoute(4, "F", [], [100, 200])
                                               ];
        var filter = new TradeRouteFilter
                     {
                         Goods = [.. Parse(goods).Select(CreateOption)]
                     };

        // Act
        var listed = filter.Apply(routes);

        // Assert
        Assert.AreEqual(expected, DescribeIds(listed), "Only the routes carrying every chosen good should be listed");
    }

    /// <summary>
    /// Reads comma-separated numbers.
    /// </summary>
    /// <param name="numbers">The numbers</param>
    /// <returns>The numbers</returns>
    private static List<int> Parse(string numbers)
    {
        return [.. numbers.Split(',').Select(number => int.Parse(number, CultureInfo.InvariantCulture))];
    }

    /// <summary>
    /// Describes the IDs of routes in their order.
    /// </summary>
    /// <param name="routes">The routes</param>
    /// <returns>The IDs joined by commas</returns>
    private static string DescribeIds(IReadOnlyList<TradeRouteView> routes)
    {
        return string.Join(',', routes.Select(route => route.Id.ToString(CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Creates a chosen option.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="key">The key</param>
    /// <returns>The option</returns>
    private static RouteFilterOption<TKey> CreateOption<TKey>(TKey key)
        where TKey : notnull
    {
        return new RouteFilterOption<TKey>
               {
                   Key = key,
                   Name = new ShownName
                          {
                              English = "Name",
                              German = "Name"
                          },
                   RouteCount = 1
               };
    }

    /// <summary>
    /// Creates a route with stops on islands of session 10.
    /// </summary>
    /// <param name="id">The ID</param>
    /// <param name="folder">The folder</param>
    /// <param name="islands">The island IDs of the stops</param>
    /// <param name="goods">The product GUIDs carried</param>
    /// <returns>The route</returns>
    private static TradeRouteView CreateRoute(int id, string folder, IReadOnlyList<byte> islands, IReadOnlyList<int> goods)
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
                   Stations = [
                                  .. islands.Select(island => new TradeRouteStop
                                                              {
                                                                  Island = new IslandKey(10, island, 0),
                                                                  Name = "Isle"
                                                              })
                              ],
                   Goods = goods
               };
    }

    #endregion // Methods
}