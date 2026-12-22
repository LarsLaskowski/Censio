using System.Globalization;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="RouteFilterMatcher" />.
/// </summary>
[TestClass]
public sealed class RouteFilterMatcherTests
{
    #region Methods

    /// <summary>
    /// Options match by containing the trimmed text, letter case ignored, goods in either language; an option whose text
    /// equals it comes first and the others keep the field's order.
    /// </summary>
    /// <param name="language">The shown language</param>
    /// <param name="text">The typed text</param>
    /// <param name="matchesBothLanguages">Whether both languages are matched</param>
    /// <param name="expected">The English names of the shown options and the number of matches</param>
    [TestMethod]
    [TestCategory("AC13")]
    [DataRow(UiLanguage.English, "  wOOd  ", false, "Wood;Woodcutter;Firewood;Wood (1010017)|4")]
    [DataRow(UiLanguage.English, "holz", true, "Woodcutter;Firewood;Wood (1010017);Wood|4")]
    [DataRow(UiLanguage.English, "holz", false, "|0")]
    [DataRow(UiLanguage.German, "holz", false, "Woodcutter;Firewood;Wood (1010017);Wood|4")]
    [DataRow(UiLanguage.English, "(1010017)", false, "Wood (1010017)|1")]
    [DataRow(UiLanguage.English, "wood (1010017)", true, "Wood (1010017)|1")]
    [DataRow(UiLanguage.English, "bauholz", true, "Wood|1")]
    [DataRow(UiLanguage.English, null, false, "Woodcutter;Firewood;Wood (1010017);Wood;Stone|5")]
    [DataRow(UiLanguage.English, "   ", false, "Woodcutter;Firewood;Wood (1010017);Wood;Stone|5")]
    public void RouteFilterMatcherFindsByTextExactFirst(UiLanguage language, string? text, bool matchesBothLanguages, string expected)
    {
        // Arrange
        IReadOnlyList<RouteFilterOption<int>> options = [
                                                            CreateOption(1, "Woodcutter", "Holzfäller"),
                                                            CreateOption(2, "Firewood", "Brennholz"),
                                                            CreateOption(3, "Wood (1010017)", "Holz (1010017)"),
                                                            CreateOption(4, "Wood", "Bauholz"),
                                                            CreateOption(5, "Stone", "Stein")
                                                        ];

        // Act
        var match = RouteFilterMatcher.Find(options, text, language, matchesBothLanguages);

        // Assert
        Assert.AreEqual(expected, $"{string.Join(';', match.Shown.Select(option => option.Name.English))}|{match.Count.ToString(CultureInfo.InvariantCulture)}", "The matching options should be shown, an exact one first, the others in the field's order");
    }

    /// <summary>
    /// At most 100 options are shown, an exact one among them however far down it stands, and the number of matches counts
    /// all.
    /// </summary>
    /// <param name="text">The typed text</param>
    /// <param name="expected">The number of shown options, the first and the last of them and the number of matches</param>
    [TestMethod]
    [TestCategory("AC13")]
    [DataRow("port", "100|Port|Port 098|150")]
    [DataRow(null, "100|Port 000|Port 099|150")]
    public void RouteFilterMatcherCapsShownOptions(string? text, string expected)
    {
        // Arrange
        IReadOnlyList<RouteFilterOption<int>> options = [
                                                            .. Enumerable.Range(0, 149).Select(index => CreateOption(index, string.Create(CultureInfo.InvariantCulture, $"Port {index:D3}"), "Hafen")),
                                                            CreateOption(149, "Port", "Hafen")
                                                        ];

        // Act
        var match = RouteFilterMatcher.Find(options, text, UiLanguage.English, false);

        // Assert
        var shown = $"{match.Shown.Count.ToString(CultureInfo.InvariantCulture)}|{match.Shown[0].Name.English}|{match.Shown[^1].Name.English}|{match.Count.ToString(CultureInfo.InvariantCulture)}";

        Assert.AreEqual(expected, shown, "The first 100 matches should be shown, an exact one first, and all counted");
    }

    /// <summary>
    /// Only the first 100 characters of the trimmed text are matched.
    /// </summary>
    [TestMethod]
    [TestCategory("AC13")]
    public void RouteFilterMatcherUsesFirst100CharactersOfText()
    {
        // Arrange
        var name = $"{new string('a', 100)}b";
        IReadOnlyList<RouteFilterOption<int>> options = [CreateOption(1, name, name)];
        var text = $"  {new string('a', 100)}c";

        // Act
        var match = RouteFilterMatcher.Find(options, text, UiLanguage.English, false);

        // Assert
        Assert.AreEqual(1, match.Count, "The characters after the 100th should be ignored");
    }

    /// <summary>
    /// Creates an option.
    /// </summary>
    /// <param name="key">The key</param>
    /// <param name="english">The English name</param>
    /// <param name="german">The German name</param>
    /// <returns>The option</returns>
    private static RouteFilterOption<int> CreateOption(int key, string english, string german)
    {
        return new RouteFilterOption<int>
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