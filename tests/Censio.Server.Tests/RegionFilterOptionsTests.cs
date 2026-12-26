using static Censio.Server.Tests.RegionFilterTestData;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="RegionFilterOptions" />.
/// </summary>
[TestClass]
public sealed class RegionFilterOptionsTests
{
    #region Methods

    /// <summary>
    /// Names equal ignoring letter case get their key appended, in each language on its own.
    /// </summary>
    [TestMethod]
    [TestCategory("AC11")]
    public void RegionFilterOptionsArrangeAppendsKeyToEqualNames()
    {
        // Arrange
        var options = CreateOptions([Good(1010017, "Wood", "Holz"), Good(5, "wood", "Bauholz"), Good(7, "Timber", "Holz")],
                                    [
                                        Island(10, "Haven", "Haven"),
                                        Island(2, "haven", "haven"),
                                        Island(4, "Unnamed island", "Unbenannte Insel"),
                                        Island(3, "Unnamed island", "Unbenannte Insel")
                                    ]);

        // Act
        var arranged = options.Arrange(UiLanguage.English);

        // Assert
        string[] expectedGoods = ["7 Timber|Holz (7) x1", "5 wood (5)|Bauholz x1", "1010017 Wood (1010017)|Holz (1010017) x1"];
        string[] expectedIslands = [
                                       "haven (10/2/0)|haven (10/2/0)",
                                       "Haven (10/10/0)|Haven (10/10/0)",
                                       "Unnamed island (10/3/0)|Unbenannte Insel (10/3/0)",
                                       "Unnamed island (10/4/0)|Unbenannte Insel (10/4/0)"
                                   ];

        Assert.AreSequenceEqual(expectedGoods, [.. arranged.Goods.Select(Describe)], "Equal good names should get their GUID");
        Assert.AreSequenceEqual(expectedIslands, [.. arranged.Islands.Select(option => $"{option.Name.English}|{option.Name.German}")], "Equal island names should get their key");
    }

    /// <summary>
    /// Goods and islands are ordered by their shown name in the language ignoring letter case.
    /// </summary>
    /// <param name="language">The language that orders the options</param>
    /// <param name="expectedGoods">The expected product GUIDs</param>
    /// <param name="expectedIslands">The expected island IDs</param>
    [TestMethod]
    [TestCategory("AC11")]
    [DataRow(UiLanguage.English, new[] { 20, 10, 30 }, new[] { 2, 1 })]
    [DataRow(UiLanguage.German, new[] { 30, 10, 20 }, new[] { 1, 2 })]
    public void RegionFilterOptionsArrangeOrdersByShownName(UiLanguage language, int[] expectedGoods, int[] expectedIslands)
    {
        // Arrange
        var options = CreateOptions([Good(10, "beer", "Bier"), Good(20, "Apple", "Zapfen"), Good(30, "Cider", "apfelwein")],
                                    [Island(1, "beta", "alpha"), Island(2, "Alpha", "Beta")]);

        // Act
        var arranged = options.Arrange(language);

        // Assert
        Assert.AreSequenceEqual(expectedGoods, [.. arranged.Goods.Select(option => option.Key)], "The goods should be ordered by their shown name");
        Assert.AreSequenceEqual(expectedIslands, [.. arranged.Islands.Select(option => (int)option.Key.IslandId)], "The islands should be ordered by their shown name");
    }

    /// <summary>
    /// Creates options of goods and islands.
    /// </summary>
    /// <param name="goods">The goods</param>
    /// <param name="islands">The islands</param>
    /// <returns>The options</returns>
    private static RegionFilterOptions CreateOptions(IReadOnlyList<RouteFilterOption<int>> goods, IReadOnlyList<RouteFilterOption<IslandKey>> islands)
    {
        return new RegionFilterOptions
               {
                   Statuses = [],
                   Goods = goods,
                   Islands = islands
               };
    }

    /// <summary>
    /// Creates the option of a good.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="english">The English name</param>
    /// <param name="german">The German name</param>
    /// <returns>The option</returns>
    private static RouteFilterOption<int> Good(int productGuid, string english, string german)
    {
        return Option(productGuid, english, german);
    }

    /// <summary>
    /// Creates the option of an island of session 10.
    /// </summary>
    /// <param name="islandId">The island ID</param>
    /// <param name="english">The English name</param>
    /// <param name="german">The German name</param>
    /// <returns>The option</returns>
    private static RouteFilterOption<IslandKey> Island(byte islandId, string english, string german)
    {
        return Option(Key(islandId), english, german);
    }

    /// <summary>
    /// Creates an option with one row.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="key">The key</param>
    /// <param name="english">The English name</param>
    /// <param name="german">The German name</param>
    /// <returns>The option</returns>
    private static RouteFilterOption<TKey> Option<TKey>(TKey key, string english, string german)
        where TKey : notnull
    {
        return new RouteFilterOption<TKey>
               {
                   Key = key,
                   Name = new ShownName
                          {
                              English = english,
                              German = german
                          },
                   RouteCount = 1
               };
    }

    #endregion // Methods
}