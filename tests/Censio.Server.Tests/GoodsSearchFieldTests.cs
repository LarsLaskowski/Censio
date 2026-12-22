using Bunit;

using Censio.Server.Components;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using MudBlazor;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the search field of the goods search, <see cref="GoodsSearchField" />.
/// </summary>
[TestClass]
public sealed class GoodsSearchFieldTests
{
    #region Constants

    /// <summary>
    /// The selector of the input.
    /// </summary>
    private const string FieldSelector = "input";

    /// <summary>
    /// The selector of the clear button.
    /// </summary>
    private const string ClearSelector = "button.censio-clear-button";

    #endregion // Constants

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="GoodsSearchFieldTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public GoodsSearchFieldTests(TestContext testContext)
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
    /// The field shows the search icon at its start, its label and the limit of 100 characters.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="label">The label of the field</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiLanguage.English, "Search goods")]
    [DataRow(UiLanguage.German, "Waren suchen")]
    public async Task GoodsSearchFieldRenderShowsIconLabelAndLimit(UiLanguage language, string label)
    {
        // Arrange
        await using var host = await CreateHostAsync();

        // Act
        var field = Render(host, language, string.Empty, []);

        // Assert
        var icon = field.FindAll(".censio-search-field .mud-input-adornment-start svg path").Select(path => path.GetAttribute("d") ?? string.Empty).LastOrDefault();

        Assert.AreEqual(label, field.Find(".censio-search-field label").TextContent.Trim(), "The field should keep its label");
        Assert.Contains(icon ?? "no icon", Icons.Material.Filled.Search, "The field should show the search icon at its start");
        Assert.AreEqual("100", field.Find(FieldSelector).GetAttribute("maxlength"), "The field should accept at most 100 characters");
    }

    /// <summary>
    /// The clear button, named for assistive technology and reachable with Tab, is there exactly while the field holds a text,
    /// white space included, also before the delay ends.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="typed">The text typed into the field</param>
    /// <param name="name">The accessible name of the button, empty when no button is expected</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(UiLanguage.English, "", "")]
    [DataRow(UiLanguage.English, "wo", "Clear search")]
    [DataRow(UiLanguage.English, "  ", "Clear search")]
    [DataRow(UiLanguage.German, "", "")]
    [DataRow(UiLanguage.German, "Ho", "Suche leeren")]
    [DataRow(UiLanguage.German, " ", "Suche leeren")]
    public async Task GoodsSearchFieldClearButtonFollowsText(UiLanguage language, string typed, string name)
    {
        // Arrange
        var applied = new List<string>();

        await using var host = await CreateHostAsync();

        var field = Render(host, language, string.Empty, applied);

        // Act
        await field.Find(FieldSelector).InputAsync(new ChangeEventArgs
                                                   {
                                                       Value = typed
                                                   });

        // Assert
        var buttons = field.FindAll(ClearSelector);

        Assert.AreEqual(name, string.Join('|', buttons.Select(button => button.GetAttribute("aria-label"))), "The clear button should be there exactly while the field holds a text");
        Assert.IsEmpty(buttons.Where(button => button.GetAttribute("tabindex") == "-1").ToList(), "The clear button should be reachable with Tab");
        Assert.IsEmpty(applied, "The text should not take effect before the delay ends");
    }

    /// <summary>
    /// The clear button empties the field, hands an empty text to the page, which passes it back, and puts the focus into the
    /// field.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task GoodsSearchFieldClearEmptiesAndFocusesField()
    {
        // Arrange
        var applied = new List<string>();

        await using var host = await CreateHostAsync();

        var field = Render(host, UiLanguage.English, "wo", applied);
        var reference = field.Find(FieldSelector).GetAttribute("blazor:elementReference");

        // Act
        await field.Find(ClearSelector).ClickAsync(new MouseEventArgs());
        field.Render(parameters => parameters.Add(search => search.Value, string.Empty));

        // Assert
        Assert.AreEqual(string.Empty, field.Find(FieldSelector).GetAttribute("value") ?? string.Empty, "The field should be empty");
        Assert.IsNotEmpty(applied, "The empty text should take effect");
        Assert.IsEmpty(applied.Where(text => text.Length > 0).ToList(), "Only the empty text should take effect");
        Assert.IsEmpty(field.FindAll(ClearSelector), "An empty field should offer no clear button");

        var focused = (ElementReference?)host.Context.JSInterop.VerifyFocusAsyncInvoke().Arguments[0];

        Assert.AreEqual(reference, focused?.Id, "The focus should be put into the field");
    }

    /// <summary>
    /// The field starts with the applied text, with its clear button.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task GoodsSearchFieldStartsWithAppliedText()
    {
        // Arrange
        await using var host = await CreateHostAsync();

        // Act
        var field = Render(host, UiLanguage.English, "wo", []);

        // Assert
        Assert.AreEqual("wo", field.Find(FieldSelector).GetAttribute("value"), "The field should start with the applied text");
        Assert.HasCount(1, field.FindAll(ClearSelector), "A field with a text should offer the clear button");
    }

    /// <summary>
    /// Renders the field with an applied text, recording the texts it hands on.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <param name="value">The applied text</param>
    /// <param name="applied">The list that receives the applied texts</param>
    /// <returns>The rendered field</returns>
    private static IRenderedComponent<GoodsSearchField> Render(PageTestHost host, UiLanguage language, string value, List<string> applied)
    {
        return host.Render<GoodsSearchField>(language,
                                             parameters => parameters.Add(field => field.Value, value)
                                                                     .Add(field => field.ValueChanged, applied.Add));
    }

    /// <summary>
    /// Creates a host whose field runs on a fake clock.
    /// </summary>
    /// <returns>The host</returns>
    private Task<PageTestHost> CreateHostAsync()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 11, 13, 12, 0, 0, TimeSpan.Zero));

        return PageTestHost.CreateAsync(TestContext.CancellationToken, configureServices: services => services.AddSingleton<TimeProvider>(clock));
    }

    #endregion // Methods
}