namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="PageFormat" />.
/// </summary>
[TestClass]
public sealed class PageFormatTests
{
    #region Constants

    /// <summary>
    /// The text of a value the tick holds as no value (spec E6).
    /// </summary>
    private const string Dash = "–";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The instant the time tests format: 2026-11-13 12:34:56 UTC.
    /// </summary>
    private static readonly DateTimeOffset _instant = new(2026, 11, 13, 12, 34, 56, TimeSpan.Zero);

    #endregion // Fields

    #region Methods

    /// <summary>
    /// Rates show two decimals with grouped thousands, the separators of the language, and a dash for no value.
    /// </summary>
    /// <param name="value">The rate, or <see langword="null" /></param>
    /// <param name="language">The language</param>
    /// <param name="expected">The expected text</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(1234.5f, UiLanguage.English, "1,234.50")]
    [DataRow(1234.5f, UiLanguage.German, "1.234,50")]
    [DataRow(-1234567.25f, UiLanguage.English, "-1,234,567.25")]
    [DataRow(-1234567.25f, UiLanguage.German, "-1.234.567,25")]
    [DataRow(0f, UiLanguage.English, "0.00")]
    [DataRow(0.5f, UiLanguage.German, "0,50")]
    [DataRow(null, UiLanguage.English, Dash)]
    [DataRow(null, UiLanguage.German, Dash)]
    public void PageFormatFormatsRatesPerLanguage(float? value, UiLanguage language, string expected)
    {
        // Act
        var text = PageFormat.Rate(value, language);

        // Assert
        Assert.AreEqual(expected, text, "The rate should be formatted with two decimals and the language's separators");
    }

    /// <summary>
    /// Deltas show two decimals with their sign, following the value rounded to two decimals: a value that rounds to zero,
    /// negative zero included, shows <c>0.00</c> without a sign.
    /// </summary>
    /// <param name="value">The delta, or <see langword="null" /></param>
    /// <param name="language">The language</param>
    /// <param name="expected">The expected text</param>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(1.25f, UiLanguage.English, "+1.25")]
    [DataRow(-0.5f, UiLanguage.English, "-0.50")]
    [DataRow(0f, UiLanguage.English, "0.00")]
    [DataRow(-0f, UiLanguage.English, "0.00")]
    [DataRow(-0.004f, UiLanguage.English, "0.00")]
    [DataRow(0.004f, UiLanguage.English, "0.00")]
    [DataRow(-0.006f, UiLanguage.English, "-0.01")]
    [DataRow(1234.5f, UiLanguage.German, "+1.234,50")]
    [DataRow(-0.5f, UiLanguage.German, "-0,50")]
    [DataRow(-0.004f, UiLanguage.German, "0,00")]
    [DataRow(null, UiLanguage.English, Dash)]
    public void PageFormatFormatsDeltaWithSign(float? value, UiLanguage language, string expected)
    {
        // Act
        var text = PageFormat.Delta(value, language);

        // Assert
        Assert.AreEqual(expected, text, "The delta should carry its sign after rounding to two decimals");
    }

    /// <summary>
    /// Rates of a chart, given as doubles, show two decimals with grouped thousands, the separators of the language, and a
    /// dash for no value.
    /// </summary>
    /// <param name="value">The rate, or <see langword="null" /></param>
    /// <param name="language">The language</param>
    /// <param name="expected">The expected text</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(1234.5, UiLanguage.English, "1,234.50")]
    [DataRow(1234.5, UiLanguage.German, "1.234,50")]
    [DataRow(-1234567.25, UiLanguage.English, "-1,234,567.25")]
    [DataRow(0.5, UiLanguage.German, "0,50")]
    [DataRow(null, UiLanguage.English, Dash)]
    [DataRow(null, UiLanguage.German, Dash)]
    public void PageFormatFormatsDoubleRatesPerLanguage(double? value, UiLanguage language, string expected)
    {
        // Act
        var text = PageFormat.Rate(value, language);

        // Assert
        Assert.AreEqual(expected, text, "The rate should be formatted with two decimals and the language's separators");
    }

    /// <summary>
    /// Deltas of a chart, given as doubles, show two decimals with their sign, following the value rounded to two decimals.
    /// </summary>
    /// <param name="value">The delta, or <see langword="null" /></param>
    /// <param name="language">The language</param>
    /// <param name="expected">The expected text</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(1.25, UiLanguage.English, "+1.25")]
    [DataRow(-0.5, UiLanguage.English, "-0.50")]
    [DataRow(0.0, UiLanguage.English, "0.00")]
    [DataRow(-0.004, UiLanguage.English, "0.00")]
    [DataRow(0.004, UiLanguage.English, "0.00")]
    [DataRow(-0.006, UiLanguage.English, "-0.01")]
    [DataRow(1234.5, UiLanguage.German, "+1.234,50")]
    [DataRow(-0.5, UiLanguage.German, "-0,50")]
    [DataRow(null, UiLanguage.German, Dash)]
    public void PageFormatFormatsDoubleDeltaWithSign(double? value, UiLanguage language, string expected)
    {
        // Act
        var text = PageFormat.Delta(value, language);

        // Assert
        Assert.AreEqual(expected, text, "The delta should carry its sign after rounding to two decimals");
    }

    /// <summary>
    /// Productivity is stored as a percent and shown rounded to a whole percent, not multiplied, with the language's
    /// spacing; a value that rounds to negative zero shows <c>0%</c>.
    /// </summary>
    /// <param name="value">The productivity, or <see langword="null" /></param>
    /// <param name="language">The language</param>
    /// <param name="expected">The expected text</param>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC4")]
    [DataRow(87.4f, UiLanguage.English, "87%")]
    [DataRow(87.4f, UiLanguage.German, "87 %")]
    [DataRow(435f, UiLanguage.English, "435%")]
    [DataRow(435f, UiLanguage.German, "435 %")]
    [DataRow(0f, UiLanguage.English, "0%")]
    [DataRow(-0.4f, UiLanguage.English, "0%")]
    [DataRow(null, UiLanguage.German, Dash)]
    public void PageFormatFormatsPercentAsStored(float? value, UiLanguage language, string expected)
    {
        // Act
        var text = PageFormat.Percent(value, language);

        // Assert
        Assert.AreEqual(expected, text, "The productivity should be shown as the stored percent, rounded to a whole number");
    }

    /// <summary>
    /// A raw percentage given as a double is rounded once to a whole percent, midpoint away from zero, with the language's
    /// spacing, never capped above 100 %, and no value shows a dash.
    /// </summary>
    /// <param name="value">The raw percentage, or <see langword="null" /></param>
    /// <param name="language">The language</param>
    /// <param name="expected">The expected text</param>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(85.71428571428571, UiLanguage.English, "86%")]
    [DataRow(85.71428571428571, UiLanguage.German, "86 %")]
    [DataRow(62.5, UiLanguage.English, "63%")]
    [DataRow(-62.5, UiLanguage.English, "-63%")]
    [DataRow(66.6666692536738, UiLanguage.English, "67%")]
    [DataRow(0.49999999999999994, UiLanguage.English, "0%")]
    [DataRow(112.00000047683716, UiLanguage.German, "112 %")]
    [DataRow(null, UiLanguage.English, Dash)]
    [DataRow(null, UiLanguage.German, Dash)]
    public void PageFormatFormatsDoublePercentRoundedOnce(double? value, UiLanguage language, string expected)
    {
        // Act
        var text = PageFormat.Percent(value, language);

        // Assert
        Assert.AreEqual(expected, text, "The raw percentage should be rounded once to a whole percent, midpoint away from zero");
    }

    /// <summary>
    /// A raw percentage given as a double that rounds to negative zero shows <c>0%</c>, never <c>-0%</c>; one that rounds
    /// to <c>-1</c> keeps its sign.
    /// </summary>
    /// <param name="value">The raw percentage</param>
    /// <param name="language">The language</param>
    /// <param name="expected">The expected text</param>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(-0.4, UiLanguage.English, "0%")]
    [DataRow(-0.10000000474974513, UiLanguage.German, "0 %")]
    [DataRow(-0.0, UiLanguage.English, "0%")]
    [DataRow(-0.5, UiLanguage.English, "-1%")]
    public void PageFormatPercentNegativeZeroShowsZero(double value, UiLanguage language, string expected)
    {
        // Act
        var text = PageFormat.Percent(value, language);

        // Assert
        Assert.AreEqual(expected, text, "A percentage rounding to negative zero should show zero without a sign");
    }

    /// <summary>
    /// A count shows its number, and no value a dash.
    /// </summary>
    /// <param name="value">The count, or <see langword="null" /></param>
    /// <param name="expected">The expected text</param>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(3, "3")]
    [DataRow(0, "0")]
    [DataRow(null, Dash)]
    public void PageFormatFormatsCountOrDash(int? value, string expected)
    {
        // Act
        var text = PageFormat.Count(value);

        // Assert
        Assert.AreEqual(expected, text, "A count should show its number, no value a dash");
    }

    /// <summary>
    /// A time is shown as <c>yyyy-MM-dd HH:mm</c> at the browser's offset, up to 14 hours either way.
    /// </summary>
    /// <param name="offsetMinutes">The offset in minutes</param>
    /// <param name="expected">The expected text</param>
    [TestMethod]
    [TestCategory("AC8")]
    [DataRow(0, "2026-11-13 12:34")]
    [DataRow(60, "2026-11-13 13:34")]
    [DataRow(-330, "2026-11-13 07:04")]
    [DataRow(840, "2026-11-14 02:34")]
    [DataRow(-840, "2026-11-12 22:34")]
    public void PageFormatTimeShowsInstantAtOffset(int offsetMinutes, string expected)
    {
        // Act
        var text = PageFormat.Time(_instant, offsetMinutes);

        // Assert
        Assert.AreEqual(expected, text, "The time should be shown at the browser's offset");
    }

    /// <summary>
    /// Without an offset, or with one beyond 14 hours either way, the time is shown in UTC with the suffix <c> UTC</c>.
    /// </summary>
    /// <param name="offsetMinutes">The offset in minutes, or <see langword="null" /></param>
    [TestMethod]
    [TestCategory("AC8")]
    [DataRow(null)]
    [DataRow(841)]
    [DataRow(-841)]
    [DataRow(int.MaxValue)]
    [DataRow(int.MinValue)]
    public void PageFormatTimeWithoutUsableOffsetShowsUtc(int? offsetMinutes)
    {
        // Act
        var text = PageFormat.Time(_instant, offsetMinutes);

        // Assert
        Assert.AreEqual("2026-11-13 12:34 UTC", text, "Without a usable offset the time should be shown in UTC, marked as such");
    }

    /// <summary>
    /// A game time shows as hours and minutes, the hours not limited to a day, the minutes truncated, a negative time with
    /// a leading minus before the magnitude.
    /// </summary>
    /// <param name="milliseconds">The game time in milliseconds</param>
    /// <param name="expected">The expected text</param>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(0L, "0:00")]
    [DataRow(1_750_000_000L, "486:06")]
    [DataRow(359_999_999_999L, "99999:59")]
    [DataRow(-90_000L, "-0:01")]
    [DataRow(-62_135_596_800_000L, "-17259888:00")]
    [DataRow(long.MinValue, "-2562047788015:12")]
    public void PageFormatGameTimeWritesHoursAndMinutes(long milliseconds, string expected)
    {
        // Act
        var text = PageFormat.GameTime(milliseconds);

        // Assert
        Assert.AreEqual(expected, text, $"The game time {milliseconds} ms should read as hours and minutes");
    }

    #endregion // Methods
}