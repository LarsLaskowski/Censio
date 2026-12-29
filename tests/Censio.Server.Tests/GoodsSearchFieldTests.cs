using System.Reflection;

using Bunit;

using Censio.Server.Components;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using MudBlazor;
using MudBlazor.Extensions;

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
    /// A typed text that the text field applies only after the clear button emptied the field does not take effect, and the
    /// same text typed again does.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    [TestCategory("AC3")]
    public async Task GoodsSearchFieldClearIgnoresLateText()
    {
        // Arrange
        var applied = new List<string>();

        await using var host = await CreateHostAsync();

        var field = Render(host, UiLanguage.English, "wo", applied);

        await TypeAsync(field, "Ho");
        await field.Find(ClearSelector).ClickAsync(new MouseEventArgs());
        EndDelay(host, applied);
        field.Render(parameters => parameters.Add(search => search.Value, string.Empty));

        // Act
        await ApplyLateAsync(field, "Ho");

        // Assert
        await AssertLateTextIgnoredAsync(field, applied, string.Empty);
    }

    /// <summary>
    /// A typed text that the text field applies only after it was dropped or the field was emptied with its applied text does
    /// not take effect, and the same text typed again does.
    /// </summary>
    /// <param name="empty">Whether the page empties the search instead of dropping the typed text</param>
    /// <param name="shown">The applied text afterwards, also shown in the field</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(false, "wo")]
    [DataRow(true, "")]
    public async Task GoodsSearchFieldDroppedTextIsNotApplied(bool empty, string shown)
    {
        // Arrange
        var applied = new List<string>();

        await using var host = await CreateHostAsync();

        var field = Render(host, UiLanguage.English, "wo", applied);

        await TypeAsync(field, "Ho");
        await field.InvokeAsync(empty ? field.Instance.Empty : field.Instance.DropPendingText);
        EndDelay(host, applied);
        field.Render(parameters => parameters.Add(search => search.Value, shown));

        // Act
        await ApplyLateAsync(field, "Ho");

        // Assert
        await AssertLateTextIgnoredAsync(field, applied, shown);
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
    /// Types a text into the field, without letting the delay end.
    /// </summary>
    /// <param name="field">The rendered field</param>
    /// <param name="text">The text</param>
    /// <returns>A task that completes when the text is in the field</returns>
    private static Task TypeAsync(IRenderedComponent<GoodsSearchField> field, string text)
    {
        return field.Find(FieldSelector).InputAsync(new ChangeEventArgs
                                                    {
                                                        Value = text
                                                    });
    }

    /// <summary>
    /// Ends the delay of the dropped text <c>Ho</c> and forgets the texts applied so far. The text field has no delay running
    /// when it applies a late text; with one, it would cancel it on the thread pool and could then ignore the next blur.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="applied">The list that receives the applied texts</param>
    private static void EndDelay(PageTestHost host, List<string> applied)
    {
        ((FakeTimeProvider)host.Context.Services.GetRequiredService<TimeProvider>()).Advance(TimeSpan.FromMilliseconds(300));

        Assert.DoesNotContain("Ho", applied, "The dropped text should not take effect when the delay ends");

        applied.Clear();
    }

    /// <summary>
    /// Lets the text field apply a text it read before, the way it does itself: it takes the text as its value and hands it
    /// on, while its text stays. No public member does only that.
    /// </summary>
    /// <param name="field">The rendered field</param>
    /// <param name="text">The text</param>
    /// <returns>A task that completes when the text has been handled</returns>
    private static Task ApplyLateAsync(IRenderedComponent<GoodsSearchField> field, string text)
    {
        var input = field.FindComponent<MudTextField<string>>();

        var apply = typeof(MudBaseInput<string>).GetMethod("SetValueCoreAsync", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.IsNotNull(apply, "The text field should have the method that applies a value");

        return input.InvokeAsync(() => (Task)apply.Invoke(input.Instance, [text])!);
    }

    /// <summary>
    /// Asserts that the late text <c>Ho</c> reached nobody and left the field as before, and that typing it again takes
    /// effect.
    /// </summary>
    /// <param name="field">The rendered field</param>
    /// <param name="applied">The list that receives the applied texts</param>
    /// <param name="shown">The applied text the field should hold and show</param>
    /// <returns>A task that completes when the text has been typed again</returns>
    private static async Task AssertLateTextIgnoredAsync(IRenderedComponent<GoodsSearchField> field, List<string> applied, string shown)
    {
        var input = field.FindComponent<MudTextField<string>>().Instance;

        Assert.IsEmpty(applied, "The late text should not take effect");
        Assert.AreEqual(shown, input.GetState(text => text.Value), "The text field should hold the applied text again");
        Assert.AreEqual(shown, input.GetState(text => text.Text) ?? string.Empty, "The text field should keep the text it had");
        Assert.AreEqual(shown, field.Find(FieldSelector).GetAttribute("value") ?? string.Empty, "The input should show the text it had");

        await TypeAsync(field, "Ho");
        await field.Find(FieldSelector).BlurAsync(new FocusEventArgs());

        Assert.AreSequenceEqual(["Ho"], applied, "The same text typed again should take effect");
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