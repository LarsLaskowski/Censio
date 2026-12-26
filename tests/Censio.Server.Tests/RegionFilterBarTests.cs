using Bunit;

using Censio.Server.Components;

using Microsoft.AspNetCore.Components.Web;

using MudBlazor;

using static Censio.Server.Tests.RegionFilterPageScenarios;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the filter fields of a region page, <see cref="RegionFilterBar" />.
/// </summary>
[TestClass]
public sealed class RegionFilterBarTests
{
    #region Constants

    /// <summary>
    /// The ID of the status field's input.
    /// </summary>
    private const string StatusInput = "status-filter";

    #endregion // Constants

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RegionFilterBarTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public RegionFilterBarTests(TestContext testContext)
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
    /// Removing a chosen value hands on a narrower choice, and resetting clears every field, each calling the change.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionFilterBarRemoveAndResetWiden()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var options = Options();
        var choices = new RegionFilterChoices
                      {
                          Statuses = [options.Statuses[0]],
                          Goods = [options.Goods[0], options.Goods[1]],
                          Islands = [options.Islands[0]]
                      };
        var changes = new List<int>();
        var bar = Render(host, UiLanguage.English, options, choices, changes);

        // Act
        await bar.Find("button[aria-label='Remove Wood']").ClickAsync(new MouseEventArgs());

        var goodsAfterRemove = string.Join(';', choices.Goods.Select(option => option.Key));

        await PageTestHost.ResetButtons(bar).Single().ClickAsync(new MouseEventArgs());

        // Assert
        await bar.WaitForAssertionAsync(() => Assert.HasCount(2, changes, "Each change should be called"), PageTestHost.WaitBound);
        Assert.AreEqual("2", goodsAfterRemove, "Removing a value should keep the others");
        Assert.IsEmpty(choices.Statuses, "The reset should clear the statuses");
        Assert.IsEmpty(choices.Goods, "The reset should clear the goods");
        Assert.IsEmpty(choices.Islands, "The reset should clear the islands");
        Assert.IsEmpty(PageTestHost.ChosenButtons(bar), "No chosen value should be shown after the reset");
        Assert.IsEmpty(PageTestHost.ResetButtons(bar), "The reset button should be gone without a choice");
    }

    /// <summary>
    /// The reset puts the focus into the first field.
    /// </summary>
    /// <param name="hasStatuses">Whether the bar offers statuses, as on the balance</param>
    /// <param name="expected">The input of the first field</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(true, StatusInput)]
    [DataRow(false, GoodInput)]
    public async Task RegionFilterBarResetFocusesFirstField(bool hasStatuses, string expected)
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var options = Options(hasStatuses);
        var choices = new RegionFilterChoices
                      {
                          Goods = [options.Goods[0]]
                      };
        var bar = Render(host, UiLanguage.English, options, choices, []);

        // Act
        await PageTestHost.ResetButtons(bar).Single().ClickAsync(new MouseEventArgs());

        // Assert
        await bar.WaitForAssertionAsync(() => Assert.HasCount(1, host.Context.JSInterop.Invocations["censio.focusField"], "The focus should be moved once"), PageTestHost.WaitBound);
        Assert.AreEqual(expected, host.Context.JSInterop.Invocations["censio.focusField"][0].Arguments[0], "The first field should take the focus");
    }

    /// <summary>
    /// Without a choice the fields are shown without a reset button.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionFilterBarWithoutChoiceShowsNoReset()
    {
        // Arrange
        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        // Act
        var bar = Render(host, UiLanguage.English, Options(), new RegionFilterChoices(), []);

        // Assert
        Assert.HasCount(3, bar.FindAll($"#{StatusInput}, #{GoodInput}, #{IslandInput}"), "Each field with options should be shown");
        Assert.IsEmpty(PageTestHost.ResetButtons(bar), "No reset button should be shown without a choice");
    }

    /// <summary>
    /// The reset empties a typed text.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task RegionFilterBarResetEmptiesTypedText()
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(TestContext.CancellationToken, clock);

        var options = Options();
        var choices = new RegionFilterChoices
                      {
                          Goods = [options.Goods[0]]
                      };
        var bar = Render(host, UiLanguage.English, options, choices, []);

        await PageTestHost.TypeFilterAsync(bar, clock, IslandInput, "Isl", TestContext.CancellationToken);

        var typed = bar.Find($"#{IslandInput}").GetAttribute("value");

        // Act
        await PageTestHost.ResetButtons(bar).Single().ClickAsync(new MouseEventArgs());

        // Assert
        await bar.WaitForAssertionAsync(() => Assert.AreEqual(string.Empty, bar.Find($"#{IslandInput}").GetAttribute("value") ?? string.Empty, "The typed text should be emptied"), PageTestHost.WaitBound);
        Assert.AreEqual("Isl", typed, "The text should have stood in the field, or the test would prove less");
    }

    /// <summary>
    /// A good is found by its English and by its German name.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="text">The typed text</param>
    /// <param name="expected">The name of the option found</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC11")]
    [DataRow(UiLanguage.English, "Holz", "Wood")]
    [DataRow(UiLanguage.German, "Wood", "Holz")]
    public async Task RegionFilterBarGoodFoundByBothNames(UiLanguage language, string text, string expected)
    {
        // Arrange
        var clock = CreateClock();

        await using var host = await CreateHostAsync(TestContext.CancellationToken, clock);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var bar = Render(host, language, Options(), new RegionFilterChoices(), []);

        // Act
        await PageTestHost.TypeFilterAsync(bar, clock, GoodInput, text, TestContext.CancellationToken);

        // Assert
        await popovers.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect(expected), [.. popovers.FindAll($"{PageTestHost.FilterOptionSelector} .censio-route-option-name").Select(name => name.TextContent.Trim())], "The good should be found by either name"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// A name that looks like markup shows its characters in the options and in the chosen values.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC15")]
    public async Task RegionFilterBarMarkupNameShownAsText()
    {
        // Arrange
        const string name = "<b>x</b>&<i>y</i>";

        await using var host = await CreateHostAsync(TestContext.CancellationToken);

        var popovers = host.Context.Render<MudPopoverProvider>();
        var options = new RegionFilterOptions
                      {
                          Statuses = [],
                          Goods = [Option(1, name, name)],
                          Islands = []
                      };
        var choices = new RegionFilterChoices
                      {
                          Goods = [options.Goods[0]]
                      };
        var bar = Render(host, UiLanguage.English, options, choices, []);

        // Act
        await PageTestHost.OpenFilterAsync(bar, GoodInput);

        // Assert
        await popovers.WaitForAssertionAsync(() => Assert.AreEqual(name, popovers.Find($"{PageTestHost.FilterOptionSelector} .censio-route-option-name").TextContent, "The option should show the name's characters"), PageTestHost.WaitBound);
        Assert.AreEqual(name, bar.Find(".censio-route-chosen .censio-route-option-name").TextContent, "The chosen value should show the name's characters");
        Assert.IsEmpty(popovers.FindAll("b, i").Concat(bar.FindAll("b, i")).ToList(), "No name should be rendered as markup");
    }

    /// <summary>
    /// Creates the options of the tests: three statuses when asked for, the goods wood and clay and one island.
    /// </summary>
    /// <param name="hasStatuses">Whether statuses are offered</param>
    /// <returns>The options</returns>
    private static RegionFilterOptions Options(bool hasStatuses = true)
    {
        return new RegionFilterOptions
               {
                   Statuses = hasStatuses ? [Option(BalanceStatus.Deficit, "Deficit", "Defizit")] : [],
                   Goods = [Option(1, "Wood", "Holz"), Option(2, "Clay", "Lehm")],
                   Islands = [Option(new IslandKey(Session, 1, 0), "Isle 1", "Isle 1")]
               };
    }

    /// <summary>
    /// Creates an option.
    /// </summary>
    /// <typeparam name="TKey">The type of the key</typeparam>
    /// <param name="key">The key</param>
    /// <param name="english">The English name</param>
    /// <param name="german">The German name</param>
    /// <returns>The option</returns>
    private static RouteFilterOption<TKey> Option<TKey>(TKey key, string english, string german)
        where TKey : notnull
    {
        return new RouteFilterOption<TKey>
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

    /// <summary>
    /// Renders the bar.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <param name="options">The offered options</param>
    /// <param name="choices">The chosen values</param>
    /// <param name="changes">The list that gets an entry per change</param>
    /// <returns>The rendered bar</returns>
    private static IRenderedComponent<RegionFilterBar> Render(PageTestHost host, UiLanguage language, RegionFilterOptions options, RegionFilterChoices choices, List<int> changes)
    {
        return host.Render<RegionFilterBar>(language,
                                            parameters => parameters.Add(bar => bar.Options, options)
                                                                    .Add(bar => bar.Choices, choices)
                                                                    .Add(bar => bar.Message, string.Empty)
                                                                    .Add(bar => bar.Changed, () => changes.Add(changes.Count)));
    }

    #endregion // Methods
}