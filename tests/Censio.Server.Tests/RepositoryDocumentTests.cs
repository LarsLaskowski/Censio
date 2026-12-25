using System.Text.RegularExpressions;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="RepositoryDocument" /> and the documents the server's links rely on.
/// </summary>
[TestClass]
public sealed class RepositoryDocumentTests
{
    #region Fields

    /// <summary>
    /// The pattern of a heading <c>Companion</c> of any level.
    /// </summary>
    private static readonly Regex _companionHeading = new("^#{1,6} Companion$", RegexOptions.Multiline, TimeSpan.FromSeconds(5));

    #endregion // Fields

    #region Properties

    /// <summary>
    /// Gets for each language of the user guide whether it is the German one and the sentences its part has to hold about
    /// the time axes.
    /// </summary>
    private static IEnumerable<object[]> TimeAxisSentences => [
                                                                  [
                                                                      false,
                                                                      new[]
                                                                      {
                                                                          "The time axis is `Game time` by default: it leaves no gap for a pause of the game and has no time labels.",
                                                                          "The period counts real time on both axes.",
                                                                          "A line is interrupted, never drawn to zero, where a value is missing or more than 15 minutes of the time of the chosen axis pass.",
                                                                          "Hovering a point shows its time and values, on `Game time` also its game time, which is not the play time the game shows for a savegame.",
                                                                          "After you load an older savegame, `Game time` orders the points by game time: the two runs can mix or stand apart with an empty stretch, and the newest points need not be at the right end; `Real time` shows the runs one after the other."
                                                                      }
                                                                  ],
                                                                  [
                                                                      true,
                                                                      new[]
                                                                      {
                                                                          "Die Zeitachse ist standardmäßig `Spielzeit`: Sie lässt bei einer Spielpause keine Lücke und hat keine Zeitbeschriftung.",
                                                                          "Der Zeitraum zählt auf beiden Achsen die Echtzeit.",
                                                                          "Eine Linie wird unterbrochen, nie auf null gezogen, wo ein Wert fehlt oder mehr als 15 Minuten in der Zeit der gewählten Achse vergehen.",
                                                                          "Über einen Punkt zu fahren zeigt seine Zeit und Werte, auf `Spielzeit` auch seine Spielzeit; sie ist nicht die gespielte Zeit, die das Spiel für einen Spielstand zeigt.",
                                                                          "Nach dem Laden eines älteren Spielstands ordnet `Spielzeit` die Punkte nach der Spielzeit: Die beiden Durchläufe können sich mischen oder mit einer leeren Strecke dazwischen stehen, und die neuesten Punkte müssen nicht am rechten Ende liegen; `Echtzeit` zeigt die Durchläufe nacheinander.",
                                                                          "(`Letzte Stunde`, `Letzte 24 Stunden`, `Letzte 7 Tage`, `Gesamt`)"
                                                                      }
                                                                  ]
                                                              ];

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Text with CRLF line ends reads with LF line ends.
    /// </summary>
    [TestMethod]
    [TestCategory("AC14")]
    public void RepositoryDocumentNormalizeReplacesCrLf()
    {
        // Act
        var text = RepositoryDocument.Normalize("### Companion\r\n\r\nText\r\n");

        // Assert
        Assert.AreEqual("### Companion\n\nText\n", text, "Every CRLF should be replaced with LF");
    }

    /// <summary>
    /// The user guide has exactly one heading <c>Companion</c> in its English part and one in its German part, so the
    /// anchors <c>companion</c> and <c>companion-1</c> lead to them.
    /// </summary>
    [TestMethod]
    [TestCategory("AC14")]
    public void UserGuideHasOneCompanionHeadingPerLanguage()
    {
        // Arrange
        const string germanTitle = "\n# Censio-Benutzerhandbuch\n";

        // Act
        var guide = RepositoryDocument.Read(Path.Combine("docs", "USER_GUIDE.md"));

        // Assert
        var germanStart = guide.IndexOf(germanTitle, StringComparison.Ordinal);
        var germanParts = _companionHeading.Matches(guide)
                                           .Select(match => match.Index > germanStart)
                                           .ToList();

        Assert.IsGreaterThan(0, germanStart, "The guide should hold the German title");
        Assert.AreSequenceEqual([false, true], germanParts, "The first heading Companion should be English and the second German");
    }

    /// <summary>
    /// The user guide says in each language that the game time is the default time axis, what its tooltip and its line
    /// breaks mean and what loading an older savegame does; no part names the range of all history <c>Alle</c>.
    /// </summary>
    /// <param name="isGerman">Whether the German part is read, else the English one</param>
    /// <param name="sentences">The sentences the part has to hold</param>
    [TestMethod]
    [TestCategory("AC5")]
    [DynamicData(nameof(TimeAxisSentences))]
    public void UserGuideDescribesTimeAxesInBothLanguages(bool isGerman, string[] sentences)
    {
        // Act
        var guide = RepositoryDocument.Read(Path.Combine("docs", "USER_GUIDE.md"));

        // Assert
        var germanStart = guide.IndexOf("\n# Censio-Benutzerhandbuch\n", StringComparison.Ordinal);

        Assert.IsGreaterThan(0, germanStart, "The guide should hold the German title");

        var parts = new[] { guide[..germanStart], guide[germanStart..] };
        var part = parts[Convert.ToInt32(isGerman)];
        var missing = sentences.Where(sentence => part.Contains(sentence, StringComparison.Ordinal) == false).ToList();

        Assert.IsEmpty(missing, $"The guide part should hold each sentence, but misses: {string.Join(" | ", missing)}");
        Assert.DoesNotContain("`Alle`", part, "The guide part should name no range Alle");
    }

    #endregion // Methods
}