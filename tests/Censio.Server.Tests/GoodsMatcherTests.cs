using System.Globalization;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="GoodsMatcher" />, in the test project's invariant globalization mode, as the server image runs.
/// </summary>
[TestClass]
public sealed class GoodsMatcherTests
{
    #region Constants

    /// <summary>
    /// The English name of the good with an umlaut in its German name.
    /// </summary>
    private const string ApplesEnglish = "Apples";

    /// <summary>
    /// The German name of the good with an umlaut.
    /// </summary>
    private const string ApplesGerman = "Äpfel";

    /// <summary>
    /// The description of a match without goods.
    /// </summary>
    private const string NoMatch = "[] 0";

    #endregion // Constants

    #region Properties

    /// <summary>
    /// Gets texts longer than the limit, or at it, and their expected normalized form: the cut comes after trimming, keeps
    /// at most 100 UTF-16 code units and drops a high surrogate it would leave without its low surrogate.
    /// </summary>
    private static IEnumerable<object[]> LongTexts
    {
        get
        {
            var face = char.ConvertFromUtf32(0x1F600);
            var hundred = new string('a', 100);
            var ninetyNine = new string('a', 99);
            var ninetyEight = new string('a', 98);

            yield return [hundred, hundred];
            yield return [new string('a', 101), hundred];
            yield return [new string('a', 2000), hundred];
            yield return [$"  {hundred}b  ", hundred];
            yield return [$"{ninetyNine}{face}", ninetyNine];
            yield return [$" {ninetyNine}{face} ", ninetyNine];
            yield return [$"{ninetyEight}{face}", $"{ninetyEight}{face}"];
            yield return [$"{ninetyEight}{face}b", $"{ninetyEight}{face}"];
        }
    }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// The search text is trimmed at both ends, a text of white space only and a missing text are empty, and white space
    /// inside the text is kept (E8).
    /// </summary>
    /// <param name="text">The text of the field</param>
    /// <param name="expected">The expected normalized text</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(null, "")]
    [DataRow("", "")]
    [DataRow(" \t\r\n ", "")]
    [DataRow(" \t Brot \r\n", "Brot")]
    [DataRow("  rye  bread ", "rye  bread")]
    public void GoodsMatcherNormalizeTrimsAndEmptiesWhiteSpace(string? text, string expected)
    {
        // Act
        var normalized = GoodsMatcher.Normalize(text);

        // Assert
        Assert.AreEqual(expected, normalized, $"The text '{text}' should be normalized to '{expected}'");
    }

    /// <summary>
    /// The server keeps at most the first 100 UTF-16 code units of the trimmed text, one fewer where the cut would split a
    /// surrogate pair (E8).
    /// </summary>
    /// <param name="text">The text of the field</param>
    /// <param name="expected">The expected normalized text</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DynamicData(nameof(LongTexts))]
    public void GoodsMatcherNormalizeKeepsHundredUnitsWithoutSplittingPair(string text, string expected)
    {
        // Act
        var normalized = GoodsMatcher.Normalize(text);

        // Assert
        Assert.AreEqual(100, GoodsMatcher.MaxTextLength, "The limit should be 100 UTF-16 code units");
        Assert.AreEqual(expected, normalized, $"A text of {text.Length} code units should keep the {expected.Length} code units of the expected text");
    }

    /// <summary>
    /// A good is found by a part of its English or of its German name, letter case ignored without culture rules, the
    /// umlauts <c>Ä</c>/<c>ä</c> and <c>Ö</c>/<c>ö</c> included; the empty text keeps every good (S2, E8).
    /// </summary>
    /// <param name="text">The normalized search text</param>
    /// <param name="expected">The expected shown GUIDs in order and the count</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow("BREA", "[1] 1")]
    [DataRow("bROT", "[1] 1")]
    [DataRow("äPFEL", "[2] 1")]
    [DataRow("ÄPF", "[2] 1")]
    [DataRow("öL", "[5] 1")]
    [DataRow("FISCH", "[3] 1")]
    [DataRow("IN", "[4] 1")]
    [DataRow("x", NoMatch)]
    [DataRow("", "[2,1,3,5,4] 5")]
    public void GoodsMatcherFindMatchesEitherNameIgnoringCase(string text, string expected)
    {
        // Arrange
        GoodsItem[] goods = [Item(1, "Bread", "Brot"), Item(2, ApplesEnglish, ApplesGerman), Item(3, "Fish", "Fisch"), Item(4, "Wine", "Wein"), Item(5, "Oil", "Öl")];

        // Act
        var match = GoodsMatcher.Find(goods, text, UiLanguage.English);

        // Assert
        Assert.AreEqual(expected, DescribeMatch(match), $"The text '{text}' should match the goods whose English or German name contains it, case ignored");
    }

    /// <summary>
    /// The names searched are the two the page shows, fallbacks included: a good the catalog does not name is found by a
    /// part of <c>Good &lt;GUID&gt;</c> and of <c>Ware &lt;GUID&gt;</c> (E7).
    /// </summary>
    /// <param name="text">The normalized search text</param>
    /// <param name="expected">The expected shown GUIDs in order and the count</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow("good 12", "[1234] 1")]
    [DataRow("ware 12", "[1234] 1")]
    [DataRow("WARE 5", "[5678] 1")]
    [DataRow("holz", "[12] 1")]
    public void GoodsMatcherFindMatchesFallbackNames(string text, string expected)
    {
        // Arrange
        GoodsItem[] goods = [Fallback(1234), Item(12, "Wood", "Holz"), Fallback(5678)];

        // Act
        var match = GoodsMatcher.Find(goods, text, UiLanguage.German);

        // Assert
        Assert.AreEqual(expected, DescribeMatch(match), $"The text '{text}' should find the good by its shown name in either language, fallbacks included");
    }

    /// <summary>
    /// Characters with a meaning in markup or patterns match only themselves: no wildcard, character class or anchor (E8).
    /// </summary>
    /// <param name="text">The normalized search text</param>
    /// <param name="expected">The expected shown GUIDs in order and the count</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow("<b>", "[1] 1")]
    [DataRow("*", "[3] 1")]
    [DataRow("a*c", "[3] 1")]
    [DataRow("%", "[5] 1")]
    [DataRow("a.c", NoMatch)]
    [DataRow("5_0", NoMatch)]
    [DataRow("[ab]c", NoMatch)]
    [DataRow("^a", NoMatch)]
    public void GoodsMatcherFindTakesPatternCharactersLiterally(string text, string expected)
    {
        // Arrange
        GoodsItem[] goods = [Item(1, "Salt <b>", "Salz <b>"), Item(2, "Salt b", "Salz b"), Item(3, "a*c", "a*c"), Item(4, "abc", "abc"), Item(5, "50% wine", "50% Wein"), Item(6, "500 wine", "500 Wein")];

        // Act
        var match = GoodsMatcher.Find(goods, text, UiLanguage.English);

        // Assert
        Assert.AreEqual(expected, DescribeMatch(match), $"The text '{text}' should match only the names that contain it literally");
    }

    /// <summary>
    /// Letter case is ignored without culture rules: <c>ß</c> does not match <c>ss</c>, and accents and umlauts are not
    /// folded; the names themselves are found (E8).
    /// </summary>
    /// <param name="text">The normalized search text</param>
    /// <param name="expected">The expected shown GUIDs in order and the count</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow("weiss", NoMatch)]
    [DataRow("WEISS", NoMatch)]
    [DataRow("weiß", "[1] 1")]
    [DataRow("apfel", NoMatch)]
    [DataRow("äpfel", "[2] 1")]
    [DataRow("creme", NoMatch)]
    [DataRow("CRÈME", "[3] 1")]
    public void GoodsMatcherFindFoldsNoAccentsOrSharpS(string text, string expected)
    {
        // Arrange
        GoodsItem[] goods = [Item(1, "White bread", "Weißbrot"), Item(2, ApplesEnglish, ApplesGerman), Item(3, "Crème", "Sahne")];

        // Act
        var match = GoodsMatcher.Find(goods, text, UiLanguage.German);

        // Assert
        Assert.AreEqual(expected, DescribeMatch(match), $"The text '{text}' should match without folding accents or ß");
    }

    /// <summary>
    /// The matches are ordered by the shown name of the language, ordinally and ignoring case, ties by product GUID, and the
    /// first 500 are shown with the count of all; a search reaches a good past the cap (S1, E9).
    /// </summary>
    /// <param name="language">The language</param>
    /// <param name="expectedFirst">The expected first three shown GUIDs</param>
    /// <param name="expectedLeftOut">The expected GUIDs past the cap, in ascending order</param>
    [TestMethod]
    [TestCategory("AC5")]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, "9000,9001,1", "96,97,98,99")]
    [DataRow(UiLanguage.German, "9000,1,10", "97,98,99,9001")]
    public void GoodsMatcherFindOrdersByShownNameAndCapsAt500(UiLanguage language, string expectedFirst, string expectedLeftOut)
    {
        // Arrange
        // 502 goods without catalog names (Good 1 to Good 502, ordered Good 1, Good 10, Good 100, … Good 98, Good 99), and
        // two named ones: Apple / Apfel and apple / Zitrone, which tie in English and are first and last in German.
        GoodsItem[] goods = [.. Enumerable.Range(1, 502).Reverse().Select(Fallback), Item(9001, "apple", "Zitrone"), Item(9000, "Apple", "Apfel")];

        // Act
        var all = GoodsMatcher.Find(goods, string.Empty, language);
        var past = GoodsMatcher.Find(goods, "99", language);

        // Assert
        var shown = all.Shown.Select(item => item.ProductGuid).ToList();
        var leftOut = goods.Select(item => item.ProductGuid).Except(shown).Order();

        Assert.AreEqual(500, GoodsMatcher.MaxShown, "The cap should be 500 goods");
        Assert.HasCount(500, all.Shown, "The first 500 goods should be shown");
        Assert.AreEqual(504, all.Count, "The count should name every match");
        Assert.AreEqual(expectedFirst, string.Join(',', shown.Take(3)), "The goods should be ordered by shown name ignoring case, ties by GUID");
        Assert.AreEqual(expectedLeftOut, string.Join(',', leftOut), "The goods last in the order should be past the cap");
        Assert.AreEqual("[199,299,399,499,99] 5", DescribeMatch(past), "A search should reach the goods past the cap");
    }

    /// <summary>
    /// Creates a good of the list without an icon.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <param name="english">The English name</param>
    /// <param name="german">The German name</param>
    /// <returns>The good</returns>
    private static GoodsItem Item(int productGuid, string english, string german)
    {
        return new GoodsItem
               {
                   ProductGuid = productGuid,
                   Name = new ShownName
                          {
                              English = english,
                              German = german
                          },
                   IconReference = null
               };
    }

    /// <summary>
    /// Creates a good of the list the catalog does not name, with the fallback names the pages show.
    /// </summary>
    /// <param name="productGuid">The product GUID</param>
    /// <returns>The good</returns>
    private static GoodsItem Fallback(int productGuid)
    {
        return new GoodsItem
               {
                   ProductGuid = productGuid,
                   Name = PageNames.Good(productGuid, null),
                   IconReference = null
               };
    }

    /// <summary>
    /// Describes a match: the shown GUIDs in order and the count.
    /// </summary>
    /// <param name="match">The match</param>
    /// <returns>The text</returns>
    private static string DescribeMatch(GoodsMatch match)
    {
        return string.Create(CultureInfo.InvariantCulture, $"[{string.Join(',', match.Shown.Select(item => item.ProductGuid))}] {match.Count}");
    }

    #endregion // Methods
}