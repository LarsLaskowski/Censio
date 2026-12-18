using System.Globalization;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="RegionRowOrder" />, over rows of the economics.
/// </summary>
[TestClass]
public sealed class RegionRowOrderTests
{
    #region Methods

    /// <summary>
    /// After the rows' own first key (here the profit, which puts <c>Zeta</c> first), the rows are ordered by island name as
    /// shown in the language, ordinal with letter case ignored (<c>alpha</c> before <c>Beta</c>; an empty name shows as
    /// <c>Unnamed island</c>, after <c>Unc</c>, or <c>Unbenannte Insel</c>, before it), then by good name as shown
    /// (<c>apple</c> before <c>Zinc</c>, <c>Apfel</c> before <c>Zitrone</c>), then by island key (session GUID before island
    /// ID, area index last), then by product GUID.
    /// </summary>
    /// <param name="language">The language of the shown names</param>
    /// <param name="expected">The rows in their expected order, as island key and product GUID</param>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "1/6/0:7 1/2/0:4 0/9/0:3 1/2/0:3 1/2/0:9 1/2/1:3 1/1/0:5 1/5/0:2 1/3/0:1")]
    [DataRow(UiLanguage.German, "1/6/0:7 0/9/0:3 1/2/0:3 1/2/0:9 1/2/1:3 1/2/0:4 1/1/0:5 1/3/0:1 1/5/0:2")]
    public void RegionRowOrderThenByIslandAndGoodOrdersByNamesKeyAndGuid(UiLanguage language, string expected)
    {
        // Arrange
        EconomicsRow[] rows = [
                                  Row(new IslandKey(1, 1, 0), "Beta", 5, "Wood", "Holz", 0),
                                  Row(new IslandKey(1, 2, 0), "alpha", 3, "Zinc", "Apfel", 0),
                                  Row(new IslandKey(1, 2, 0), "alpha", 4, "apple", "Zitrone", 0),
                                  Row(new IslandKey(1, 3, 0), string.Empty, 1, "Clay", "Lehm", 0),
                                  Row(new IslandKey(0, 9, 0), "alpha", 3, "Zinc", "Apfel", 0),
                                  Row(new IslandKey(1, 2, 0), "alpha", 9, "Zinc", "Apfel", 0),
                                  Row(new IslandKey(1, 2, 1), "alpha", 3, "Zinc", "Apfel", 0),
                                  Row(new IslandKey(1, 5, 0), "Unc", 2, "Clay", "Lehm", 0),
                                  Row(new IslandKey(1, 6, 0), "Zeta", 7, "Zinc", "Apfel", -1)
                              ];

        // Act
        var ordered = rows.OrderBy(row => row.Profit).ThenByIslandAndGood(language).ToList();

        // Assert
        Assert.AreEqual(expected, string.Join(' ', ordered.Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.Island.SessionGuid}/{row.Island.IslandId}/{row.Island.AreaIndex}:{row.ProductGuid}"))), $"The rows should be ordered after their first key by island name, good name, island key and GUID in {language}");
    }

    /// <summary>
    /// Creates a row of the economics with no icon and zero figures but its profit.
    /// </summary>
    /// <param name="island">The island key</param>
    /// <param name="islandName">The island name</param>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="english">The English good name</param>
    /// <param name="german">The German good name</param>
    /// <param name="profit">The profit</param>
    /// <returns>The row</returns>
    private static EconomicsRow Row(IslandKey island, string islandName, int productGuid, string english, string german, int profit)
    {
        return new EconomicsRow
               {
                   Island = island,
                   IslandName = islandName,
                   ProductGuid = productGuid,
                   Name = new ShownName
                          {
                              English = english,
                              German = german
                          },
                   IconReference = null,
                   Maintenance = 0,
                   Income = null,
                   Profit = profit,
                   Buildings = 0
               };
    }

    #endregion // Methods
}