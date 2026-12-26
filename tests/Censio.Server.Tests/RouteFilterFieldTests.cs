using System.Globalization;

using Bunit;

using Censio.Pipe.Tests;
using Censio.Server.Components;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

using MudBlazor;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the filter field <see cref="RouteFilterField{TKey}" />.
/// </summary>
[TestClass]
public sealed class RouteFilterFieldTests
{
    #region Constants

    /// <summary>
    /// The ID of the input of the tested field.
    /// </summary>
    private const string InputId = "folder-filter";

    /// <summary>
    /// The selector of the input.
    /// </summary>
    private const string InputSelector = "#folder-filter";

    /// <summary>
    /// The selector of the options of the open list.
    /// </summary>
    private const string OptionSelector = "[role='option']";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The delay after the last keystroke, after which a typed text takes effect.
    /// </summary>
    private static readonly TimeSpan _debounce = TimeSpan.FromMilliseconds(300);

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RouteFilterFieldTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public RouteFilterFieldTests(TestContext testContext)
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
    /// A typed text narrows the options 300 ms after the last keystroke: an exact one first, at most 100 with the line
    /// telling how many match, or the line that none does.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="text">The typed text</param>
    /// <param name="expected">The number of options, the first two and the line below or instead of them, joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC13")]
    [DataRow(UiLanguage.English, "  wOOd ", "2|Wood1;Woodcutter2|")]
    [DataRow(UiLanguage.English, "harbour", "100|Harbour0001;Harbour0011|Showing 100 of 101.")]
    [DataRow(UiLanguage.German, "harbour", "100|Harbour0001;Harbour0011|100 von 101 angezeigt.")]
    [DataRow(UiLanguage.English, "zz", "0||No matches.")]
    [DataRow(UiLanguage.German, "zz", "0||Keine Treffer.")]
    public async Task RouteFilterFieldTypedTextNarrowsOptions(UiLanguage language, string text, string expected)
    {
        // Arrange
        var clock = new RecordingTimeProvider(new DateTimeOffset(2026, 11, 13, 12, 0, 0, TimeSpan.Zero));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, configureServices: services => services.AddSingleton<TimeProvider>(clock));

        var popovers = host.Context.Render<MudPopoverProvider>();
        IReadOnlyList<RouteFilterOption<int>> options = [
                                                            CreateOption(1, "Woodcutter", 2),
                                                            CreateOption(2, "Wood", 1),
                                                            CreateOption(3, "Stone", 3),
                                                            .. Enumerable.Range(0, 101).Select(index => CreateOption(10 + index, string.Create(CultureInfo.InvariantCulture, $"Harbour {index:D3}"), 1))
                                                        ];
        var field = Render(host, language, options, [], false, []);
        var delays = clock.Delays.Count(delay => delay == _debounce);

        await field.Find(InputSelector).FocusAsync(new FocusEventArgs());
        await field.Find(InputSelector).InputAsync(text);
        await clock.WaitForDelaysAsync(_debounce, delays + 1, TestContext.CancellationToken).WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);

        // Act
        clock.Advance(_debounce);

        // Assert
        await popovers.WaitForAssertionAsync(() => Assert.AreEqual(expected, DescribeList(popovers), "The list should show the options matching the typed text"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A name that looks like markup shows its characters in the options, in the chosen value and in the name of its remove
    /// button.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC14")]
    public async Task RouteFilterFieldMarkupNameShownAsText()
    {
        // Arrange
        const string name = "<b>x</b>&<i>y</i>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var option = CreateOption(1, name, 4);
        var field = Render(host, UiLanguage.English, [option], [option], false, []);

        // Act
        await PressAsync(field, "Enter");

        // Assert
        await popovers.WaitForAssertionAsync(() => Assert.AreEqual($"{name}4", Despace(popovers.Find(OptionSelector).TextContent), "The option should show the name's characters"), PageTestHost.WaitBound);
        Assert.Contains(name, field.Find("li").TextContent, "The chosen value should show the name's characters");
        Assert.AreEqual($"Remove {name}", field.Find("button[aria-label^='Remove ']").GetAttribute("aria-label"), "The remove button should be named by the name's characters");
        Assert.IsEmpty(popovers.FindAll("b, i").Concat(field.FindAll("b, i")).ToList(), "No name should be rendered as markup");
    }

    /// <summary>
    /// The keyboard opens the list and chooses an option, which is added to the chosen ones or, in a single field,
    /// replaces it, and the field is emptied; input, arrow button and remove button have accessible names.
    /// </summary>
    /// <param name="isSingle">Whether only one option can be chosen</param>
    /// <param name="language">The language shown</param>
    /// <param name="removeName">The name of the remove button of the chosen option</param>
    /// <param name="expected">The keys handed on</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC15")]
    [DataRow(false, UiLanguage.English, "Remove Alpha", "1,2")]
    [DataRow(true, UiLanguage.German, "Alpha entfernen", "2")]
    public async Task RouteFilterFieldKeyboardChoosesAndNamesControls(bool isSingle, UiLanguage language, string removeName, string expected)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var alpha = CreateOption(1, "Alpha", 1);
        var changes = new List<IReadOnlyList<RouteFilterOption<int>>>();
        var field = Render(host, language, [alpha, CreateOption(2, "Beta", 1)], [alpha], isSingle, changes);

        // Act
        await PressAsync(field, "Enter");
        await popovers.WaitForStateAsync(() => popovers.FindAll(OptionSelector).Count == 2, PageTestHost.WaitBound);
        await PressAsync(field, "ArrowDown");
        await PressAsync(field, "Enter");

        // Assert
        await field.WaitForAssertionAsync(() => Assert.HasCount(1, changes, "The choice should be handed on once"), PageTestHost.WaitBound);

        var input = field.Find(InputSelector);
        var remove = field.Find($"button[aria-label='{removeName}']");

        Assert.AreEqual(expected, string.Join(',', changes[0].Select(option => option.Key.ToString(CultureInfo.InvariantCulture))), "The choice should be added, or replace the chosen one in a single field");
        Assert.AreEqual(string.Empty, input.GetAttribute("value") ?? string.Empty, "The field should be emptied after a choice");
        Assert.AreEqual("combobox", input.GetAttribute("role"), "The input should be a combo box");
        Assert.AreEqual("Folder", field.Find($"label[for='{InputId}']").TextContent.Trim(), "The input should be named by its label");
        Assert.IsNotEmpty(field.FindAll("button[aria-label='Folder']"), "The arrow button should have an accessible name");
        Assert.AreNotEqual("-1", remove.GetAttribute("tabindex"), "The remove button should be reachable with Tab");
    }

    /// <summary>
    /// Removing a chosen value hands on the rest and puts the focus into the field through the page's script, which does not
    /// scroll, never through the component library's focus.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC17")]
    public async Task RouteFilterFieldRemoveFocusesFieldWithoutScroll()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var alpha = CreateOption(1, "Alpha", 1);
        var changes = new List<IReadOnlyList<RouteFilterOption<int>>>();
        var field = Render(host, UiLanguage.English, [alpha], [alpha], false, changes);

        // Act
        await field.Find("button[aria-label='Remove Alpha']").ClickAsync(new MouseEventArgs());

        // Assert
        await field.WaitForAssertionAsync(() => Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.focusField"], "The script should be asked to focus the field once"), PageTestHost.WaitBound);

        Assert.AreEqual(InputId, host.Context.JSInterop.Invocations["censio.focusField"][0].Arguments[0], "The script should focus the input of the field");
        Assert.IsEmpty(host.Context.JSInterop.Invocations["Blazor._internal.domWrapper.focus"], "The library's scrolling focus should not be used");
        Assert.HasCount(1, changes, "The removal should be handed on once");
        Assert.IsEmpty(changes[0], "No option should remain chosen");
    }

    /// <summary>
    /// The field empties itself after a choice while the callback that takes it is still running, and a text typed
    /// meanwhile stays once the callback ends.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC18")]
    public async Task RouteFilterFieldEmptiesWhileChoiceIsHandled()
    {
        // Arrange
        var clock = new RecordingTimeProvider(new DateTimeOffset(2026, 11, 13, 12, 0, 0, TimeSpan.Zero));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, configureServices: services => services.AddSingleton<TimeProvider>(clock));

        var popovers = host.Context.Render<MudPopoverProvider>();
        var handled = new TaskCompletionSource();
        var field = RenderPending(host, [CreateOption(1, "Alpha", 1)], [], handled.Task);

        await PageTestHost.TypeFilterAsync(field, clock, InputId, "Al", TestContext.CancellationToken);

        var option = await PageTestHost.FilterOptionAsync(popovers, "Alpha");

        // Act
        var click = option.ClickAsync(new MouseEventArgs());

        try
        {
            // Assert
            await field.WaitForAssertionAsync(() => Assert.AreEqual(string.Empty, field.Find(InputSelector).GetAttribute("value") ?? string.Empty, "The field should be emptied while the choice is handled"), PageTestHost.WaitBound);
            Assert.IsFalse(click.IsCompleted, "The choice should still be running, or the test would prove less");
            await PageTestHost.TypeFilterAsync(field, clock, InputId, "Be", TestContext.CancellationToken);
        }
        finally
        {
            handled.SetResult();
        }

        await click.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
        Assert.AreEqual("Be", field.Find(InputSelector).GetAttribute("value"), "A text typed while the choice was handled should stay");
    }

    /// <summary>
    /// The field takes the focus after a removal while the callback that takes it is still running.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC18")]
    public async Task RouteFilterFieldFocusesWhileRemovalIsHandled()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var handled = new TaskCompletionSource();
        var alpha = CreateOption(1, "Alpha", 1);
        var field = RenderPending(host, [alpha], [alpha], handled.Task);

        // Act
        var click = field.Find("button[aria-label='Remove Alpha']").ClickAsync(new MouseEventArgs());

        try
        {
            // Assert
            await field.WaitForAssertionAsync(() => Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.focusField"], "The field should take the focus while the removal is handled"), PageTestHost.WaitBound);
            Assert.IsFalse(click.IsCompleted, "The removal should still be running, or the test would prove less");
        }
        finally
        {
            handled.SetResult();
        }

        await click.WaitAsync(PageTestHost.WaitBound, TestContext.CancellationToken);
    }

    /// <summary>
    /// Renders the field with a callback that ends only when a task does.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="options">The options</param>
    /// <param name="chosen">The chosen options</param>
    /// <param name="handled">The task the callback waits for</param>
    /// <returns>The rendered field</returns>
    private static IRenderedComponent<RouteFilterField<int>> RenderPending(PageTestHost host, IReadOnlyList<RouteFilterOption<int>> options, IReadOnlyList<RouteFilterOption<int>> chosen, Task handled)
    {
        return host.Render<RouteFilterField<int>>(UiLanguage.English,
                                                  parameters => parameters.Add(field => field.InputId, InputId)
                                                                          .Add(field => field.Label, "Folder")
                                                                          .Add(field => field.Options, options)
                                                                          .Add(field => field.Chosen, chosen)
                                                                          .Add(field => field.ChosenChanged, _ => handled));
    }

    /// <summary>
    /// Creates an option.
    /// </summary>
    /// <param name="key">The key</param>
    /// <param name="name">The name in both languages</param>
    /// <param name="routeCount">The number of routes</param>
    /// <returns>The option</returns>
    private static RouteFilterOption<int> CreateOption(int key, string name, int routeCount)
    {
        return new RouteFilterOption<int>
               {
                   Key = key,
                   Name = new ShownName
                          {
                              English = name,
                              German = name
                          },
                   RouteCount = routeCount
               };
    }

    /// <summary>
    /// Renders the field.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <param name="options">The options</param>
    /// <param name="chosen">The chosen options</param>
    /// <param name="isSingle">Whether only one option can be chosen</param>
    /// <param name="changes">The list that receives the handed on choices</param>
    /// <returns>The rendered field</returns>
    private static IRenderedComponent<RouteFilterField<int>> Render(PageTestHost host, UiLanguage language, IReadOnlyList<RouteFilterOption<int>> options, IReadOnlyList<RouteFilterOption<int>> chosen, bool isSingle, List<IReadOnlyList<RouteFilterOption<int>>> changes)
    {
        return host.Render<RouteFilterField<int>>(language,
                                                  parameters => parameters.Add(field => field.InputId, InputId)
                                                                          .Add(field => field.Label, "Folder")
                                                                          .Add(field => field.Options, options)
                                                                          .Add(field => field.Chosen, chosen)
                                                                          .Add(field => field.IsSingle, isSingle)
                                                                          .Add(field => field.ChosenChanged, changes.Add));
    }

    /// <summary>
    /// Presses a key in the input, down and up.
    /// </summary>
    /// <param name="field">The field</param>
    /// <param name="key">The key</param>
    /// <returns>A task that completes when both events are handled</returns>
    private static async Task PressAsync(IRenderedComponent<RouteFilterField<int>> field, string key)
    {
        await field.Find(InputSelector)
                   .KeyDownAsync(new KeyboardEventArgs
                                 {
                                     Key = key
                                 })
                   .ConfigureAwait(false);
        await field.Find(InputSelector)
                   .KeyUpAsync(new KeyboardEventArgs
                               {
                                   Key = key
                               })
                   .ConfigureAwait(false);
    }

    /// <summary>
    /// Describes the open list: the number of options, the first two and the line after them or in place of them.
    /// </summary>
    /// <param name="popovers">The popovers</param>
    /// <returns>The description</returns>
    private static string DescribeList(IRenderedComponent<MudPopoverProvider> popovers)
    {
        var options = popovers.FindAll(OptionSelector);
        var line = popovers.FindAll(".mud-autocomplete-after-items, .mud-autocomplete-no-items");

        return $"{options.Count.ToString(CultureInfo.InvariantCulture)}|{string.Join(';', options.Take(2).Select(option => Despace(option.TextContent)))}|{string.Concat(line.Select(element => element.TextContent)).Trim()}";
    }

    /// <summary>
    /// Removes all white space of a text.
    /// </summary>
    /// <param name="text">The text</param>
    /// <returns>The text without white space</returns>
    private static string Despace(string text)
    {
        return string.Concat(text.Where(character => char.IsWhiteSpace(character) == false));
    }

    #endregion // Methods
}