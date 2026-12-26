using System.Text;

using Censio.Contracts;

using static Censio.Server.Tests.RegionFilterTestData;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="RegionFilterOptionsBuilder" />.
/// </summary>
[TestClass]
public sealed class RegionFilterOptionsBuilderTests
{
    #region Methods

    /// <summary>
    /// A page of islands and goods offers one option per good and island, named in both languages with its number of rows,
    /// and a good's icon only when it is stored.
    /// </summary>
    [TestMethod]
    [TestCategory("AC15")]
    public void RegionFilterOptionsBuilderOneOptionPerValue()
    {
        // Arrange
        var storedIcon = new string('a', 64);
        var missingIcon = new string('b', 64);
        var catalog = CreateCatalog($$"""{"guid":7,"kind":"good","names":{"en":"Wood","de":"Holz"},"regionGuid":null,"regionTypes":null,"icon":"{{storedIcon}}"}""",
                                    $$"""{"guid":8,"kind":"good","names":{"en":"Beer","de":"Bier"},"regionGuid":null,"regionTypes":null,"icon":"{{missingIcon}}"}""");
        KeyValuePair<int, int>[] goods = [new(7, 2), new(8, 1)];
        KeyValuePair<IslandView, int>[] islands = [new(Listed(1, "Isle 1"), 2), new(Listed(2, string.Empty), 1)];

        // Act
        var options = RegionFilterOptionsBuilder.ForRows(goods,
                                                         islands,
                                                         catalog,
                                                         new HashSet<string>(StringComparer.Ordinal)
                                                         {
                                                             "icon-beer"
                                                         });

        // Assert
        string[] expectedGoods = ["7 Wood|Holz x2", "8 Beer|Bier x1"];
        string[] expectedIslands = [.. new[] { $"{Key(1)} Isle 1|Isle 1 x2", $"{Key(2)} Unnamed island|Unbenannte Insel x1" }.Order(StringComparer.Ordinal)];

        Assert.AreSequenceEqual(expectedGoods, ByKey(options.Goods), "Each good should be offered once with its names and number of rows");
        Assert.AreSequenceEqual(expectedIslands, ByKey(options.Islands), "Each island should be offered once with its names and number of rows");
        Assert.AreEqual(storedIcon, options.Goods.Single(option => option.Key == 7).IconReference, "A stored icon should be given");
        Assert.IsNull(options.Goods.Single(option => option.Key == 8).IconReference, "A missing icon should not be given");
        Assert.IsEmpty(options.Statuses, "Only the balance has a status filter");
    }

    /// <summary>
    /// Reads a catalog document of entries into the lookup of the pages.
    /// </summary>
    /// <param name="entries">The entries as JSON</param>
    /// <returns>The lookup</returns>
    private static PageCatalog CreateCatalog(params string[] entries)
    {
        var bytes = Encoding.UTF8.GetBytes($"{{\"schemaVersion\":1,\"gameVersion\":null,\"entries\":[{string.Join(',', entries)}]}}");
        var document = CatalogDocumentReader.Read(bytes).Document ?? throw new InvalidOperationException("The test catalog should be read");

        return PageCatalog.From(document);
    }

    #endregion // Methods
}