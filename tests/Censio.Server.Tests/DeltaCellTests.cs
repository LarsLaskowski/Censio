using Bunit;

using Censio.Server.Components;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="DeltaCell" />.
/// </summary>
[TestClass]
public sealed class DeltaCellTests
{
    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DeltaCellTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public DeltaCellTests(TestContext testContext)
    {
        TestContext = testContext;
    }

    #endregion // Constructors

    #region Properties

    /// <summary>
    /// Gets the test context.
    /// </summary>
    public TestContext TestContext { get; }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// A covered deficit shows its delta without a colour and the marker of the language after it.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="delta">The shown delta</param>
    /// <param name="marker">The shown marker</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, "-2.00", "Covered by trade route")]
    [DataRow(UiLanguage.German, "-2,00", "Durch Handelsroute gedeckt")]
    public async Task DeltaCellCoveredShowsMarkerInTextColour(UiLanguage language, string delta, string marker)
    {
        await using var context = PageTestHost.CreateComponentContext();

        var cell = context.Render<DeltaCell>(parameters => parameters.Add(component => component.Delta, -2f)
                                                                     .Add(component => component.IsCovered, true)
                                                                     .Add(component => component.Language, language)
                                                                     .Add(component => component.Texts, UiTexts.For(language)));

        var values = cell.FindAll("span");
        var markers = cell.FindAll("span + div.censio-covered");

        Assert.AreEqual(delta, values.Count == 1 ? values[0].TextContent.Trim() : null, "The delta should keep its number");
        Assert.IsEmpty(cell.FindAll(".mud-error-text, .mud-success-text"), "A covered deficit should take the text colour");
        Assert.AreEqual(marker, markers.Count == 1 ? markers[0].TextContent.Trim() : null, "The marker should follow the delta in the language");
    }

    /// <summary>
    /// A deficit the production at full output would meet shows its delta without a colour and the marker of the language
    /// after it.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="delta">The shown delta</param>
    /// <param name="marker">The shown marker</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, "-3.73", "Sufficient at full production")]
    [DataRow(UiLanguage.German, "-3,73", "Bei voller Produktion ausreichend")]
    public async Task DeltaCellSufficientShowsMarkerInTextColour(UiLanguage language, string delta, string marker)
    {
        await using var context = PageTestHost.CreateComponentContext();

        var cell = context.Render<DeltaCell>(parameters => parameters.Add(component => component.Delta, -3.73f)
                                                                     .Add(component => component.IsSufficientAtFullProduction, true)
                                                                     .Add(component => component.Language, language)
                                                                     .Add(component => component.Texts, UiTexts.For(language)));

        var values = cell.FindAll("span").Select(value => value.TextContent.Trim());
        var markers = cell.FindAll("span + div.censio-covered").Select(element => element.TextContent.Trim());
        var colours = cell.FindAll(".mud-error-text, .mud-success-text").Count;

        Assert.AreEqual($"{delta}|0|{marker}", $"{string.Join(',', values)}|{colours}|{string.Join(',', markers)}", "The delta should keep its number, take the text colour and carry the marker of the language");
    }

    /// <summary>
    /// A covered deficit the production at full output would also meet shows the marker of the coverage only.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task DeltaCellCoveredAndSufficientShowsCoverageOnly()
    {
        await using var context = PageTestHost.CreateComponentContext();

        var cell = context.Render<DeltaCell>(parameters => parameters.Add(component => component.Delta, -3.73f)
                                                                     .Add(component => component.IsCovered, true)
                                                                     .Add(component => component.IsSufficientAtFullProduction, true)
                                                                     .Add(component => component.Language, UiLanguage.English)
                                                                     .Add(component => component.Texts, UiTexts.For(UiLanguage.English)));

        var markers = cell.FindAll("div.censio-covered").Select(element => element.TextContent.Trim());

        Assert.AreEqual(CoverageScenario.Marker, string.Join(',', markers), "Only the marker of the coverage should show");
    }

    /// <summary>
    /// A delta that is not covered shows as before, in the colour of its sign and without a marker.
    /// </summary>
    /// <param name="delta">The delta</param>
    /// <param name="expectedText">The shown delta</param>
    /// <param name="expectedClass">The class of the delta, empty for none</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(-2f, "-2.00", "mud-error-text")]
    [DataRow(1.25f, "+1.25", "mud-success-text")]
    [DataRow(0f, "0.00", "")]
    public async Task DeltaCellUncoveredShowsColourOnly(float delta, string expectedText, string expectedClass)
    {
        await using var context = PageTestHost.CreateComponentContext();

        var cell = context.Render<DeltaCell>(parameters => parameters.Add(component => component.Delta, delta)
                                                                     .Add(component => component.Language, UiLanguage.English)
                                                                     .Add(component => component.Texts, UiTexts.For(UiLanguage.English)));

        var values = cell.FindAll("span");

        Assert.AreEqual($"{expectedText}|{expectedClass}", values.Count == 1 ? $"{values[0].TextContent.Trim()}|{values[0].ClassName}" : null, "The delta should show in the colour of its sign");
        Assert.IsEmpty(cell.FindAll(".censio-covered"), "No marker should show");
    }

    #endregion // Methods
}