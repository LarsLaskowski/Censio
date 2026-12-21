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

    #endregion // Methods
}