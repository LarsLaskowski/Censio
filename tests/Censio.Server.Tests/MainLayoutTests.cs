using System.Globalization;

using Bunit;
using Bunit.TestDoubles;

using Censio.Server.Components.Layout;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

using MudBlazor;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="MainLayout" />.
/// </summary>
[TestClass]
public sealed class MainLayoutTests
{
    #region Constants

    /// <summary>
    /// The browser function that stores a preference.
    /// </summary>
    private const string StorePreference = "censio.storePreference";

    /// <summary>
    /// The browser function that sets the document's language.
    /// </summary>
    private const string SetDocumentLanguage = "censio.setDocumentLanguage";

    /// <summary>
    /// The browser function that watches the system's colour scheme.
    /// </summary>
    private const string WatchDarkMode = "mudThemeProvider.watchDarkMode";

    /// <summary>
    /// The accessible name of the English navigation button.
    /// </summary>
    private const string EnglishNavigationButton = "Open or close the navigation";

    /// <summary>
    /// The accessible name of the English theme switch in the light theme.
    /// </summary>
    private const string EnglishSwitchToDark = "Switch to the dark theme";

    /// <summary>
    /// The accessible name of the English theme switch in the dark theme.
    /// </summary>
    private const string EnglishSwitchToLight = "Switch to the light theme";

    /// <summary>
    /// The accessible name of the English language switch.
    /// </summary>
    private const string EnglishLanguageSwitch = "Language";

    /// <summary>
    /// The accessible name of the German language switch.
    /// </summary>
    private const string GermanLanguageSwitch = "Sprache";

    /// <summary>
    /// The class of the drawer element.
    /// </summary>
    private const string DrawerSelector = ".mud-drawer";

    /// <summary>
    /// The identity of <see cref="_firstProfile" /> in the form the addresses carry.
    /// </summary>
    private const string FirstProfileText = "11111111-1111-4111-8111-111111111111";

    /// <summary>
    /// The address of the trade routes of <see cref="_firstProfile" />.
    /// </summary>
    private const string FirstTradeRoutesLink = "/profiles/" + FirstProfileText + "/trade-routes";

    /// <summary>
    /// The address of the goods search of <see cref="_firstProfile" />.
    /// </summary>
    private const string FirstGoodsLink = "/profiles/" + FirstProfileText + "/goods";

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The first profile of the tests, first among equal names.
    /// </summary>
    private static readonly Guid _firstProfile = new("11111111-1111-4111-8111-111111111111");

    /// <summary>
    /// The second profile of the tests.
    /// </summary>
    private static readonly Guid _secondProfile = new("22222222-2222-4222-8222-222222222222");

    /// <summary>
    /// The third profile of the tests.
    /// </summary>
    private static readonly Guid _thirdProfile = new("33333333-3333-4333-8333-333333333333");

    /// <summary>
    /// The fourth profile of the tests.
    /// </summary>
    private static readonly Guid _fourthProfile = new("44444444-4444-4444-8444-444444444444");

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="MainLayoutTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public MainLayoutTests(TestContext testContext)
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
    /// The theme switch turns the theme over without a navigation, and its accessible name follows the theme shown.
    /// </summary>
    /// <param name="startTheme">The theme the page starts with</param>
    /// <param name="language">The language shown</param>
    /// <param name="switchLabel">The accessible name of the theme switch before the click</param>
    /// <param name="expectedTheme">The theme expected after the click</param>
    /// <param name="expectedLabel">The accessible name of the theme switch after the click</param>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiTheme.Light, UiLanguage.English, EnglishSwitchToDark, UiTheme.Dark, EnglishSwitchToLight)]
    [DataRow(UiTheme.Dark, UiLanguage.English, EnglishSwitchToLight, UiTheme.Light, EnglishSwitchToDark)]
    [DataRow(UiTheme.Light, UiLanguage.German, "Zum dunklen Design wechseln", UiTheme.Dark, "Zum hellen Design wechseln")]
    [DataRow(UiTheme.Dark, UiLanguage.German, "Zum hellen Design wechseln", UiTheme.Light, "Zum dunklen Design wechseln")]
    public async Task MainLayoutThemeSwitchTogglesDarkModeWithoutReload(UiTheme startTheme, UiLanguage language, string switchLabel, UiTheme expectedTheme, string expectedLabel)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var context = host.Context;
        var layout = RenderLayout(context, startTheme, language);

        // Act
        await layout.Find(ByLabel(switchLabel)).ClickAsync(new MouseEventArgs());

        // Assert
        Assert.Contains(PaletteBackground(expectedTheme), layout.Markup, "The theme switch should show the palette of the other theme");
        Assert.DoesNotContain(PaletteBackground(startTheme), layout.Markup, "The theme switch should leave the palette of the start theme");
        Assert.HasCount(1, layout.FindAll(ByLabel(expectedLabel)), $"The theme switch should be named '{expectedLabel}' after the click");
        Assert.IsEmpty(context.Services.GetRequiredService<BunitNavigationManager>().History, "The theme switch should not navigate or reload");
    }

    /// <summary>
    /// The theme switch asks the browser to store the theme now shown.
    /// </summary>
    /// <param name="startTheme">The theme the page starts with</param>
    /// <param name="switchLabel">The accessible name of the theme switch</param>
    /// <param name="expectedValue">The stored value</param>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC4")]
    [DataRow(UiTheme.Light, EnglishSwitchToDark, "dark")]
    [DataRow(UiTheme.Dark, EnglishSwitchToLight, "light")]
    public async Task MainLayoutThemeSwitchStoresChoice(UiTheme startTheme, string switchLabel, string expectedValue)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var context = host.Context;
        var layout = RenderLayout(context, startTheme, UiLanguage.English);

        // Act
        await layout.Find(ByLabel(switchLabel)).ClickAsync(new MouseEventArgs());

        // Assert
        var invocations = context.JSInterop.Invocations[StorePreference];

        Assert.HasCount(1, invocations, "The theme switch should store the choice once");
        Assert.AreSequenceEqual([UiPreferences.ThemeCookieName, expectedValue], invocations[0].Arguments.ToArray(), "The theme switch should store the theme cookie with the theme shown");
    }

    /// <summary>
    /// When the browser cannot store the theme, the page keeps the new theme and logs only the kind of the choice.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC4")]
    public async Task MainLayoutThemeSwitchWhenStoreFailsKeepsThemeAndLogsKindOnly()
    {
        // Arrange
        var loggerProvider = new Censio.Server.Data.Tests.RecordingLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(loggerProvider).SetMinimumLevel(LogLevel.Trace));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, configureServices: services => services.AddSingleton(loggerFactory).AddSingleton(typeof(ILogger<>), typeof(Logger<>)));

        var context = host.Context;

        context.JSInterop.SetupVoid(StorePreference, _ => true).SetException(new JSException("The browser refused the cookie dark"));

        var layout = RenderLayout(context, UiTheme.Light, UiLanguage.English);

        // Act
        await layout.Find(ByLabel(EnglishSwitchToDark)).ClickAsync(new MouseEventArgs());

        // Assert
        var entries = loggerProvider.Logger.Entries;
        var choiceEntries = entries.Where(entry => entry.Message == "The browser did not store the theme choice.").ToList();

        Assert.Contains(PaletteBackground(UiTheme.Dark), layout.Markup, "The page should keep the dark theme although it was not stored");
        Assert.HasCount(1, choiceEntries, "The failed store should be logged exactly once");
        Assert.AreEqual(LogLevel.Debug, choiceEntries[0].Level, "The failed store should be logged at Debug");
        Assert.IsNull(choiceEntries[0].Exception, "The log entry should not carry the exception");
        Assert.IsEmpty(entries.Where(entry => entry.Message.Contains("dark", StringComparison.Ordinal)), "No log entry should hold the chosen value");
    }

    /// <summary>
    /// The language switch changes every text of the frame and the document's language without a navigation.
    /// </summary>
    /// <param name="startLanguage">The language the page starts with</param>
    /// <param name="menuLabel">The accessible name of the language switch before the choice</param>
    /// <param name="option">The option chosen</param>
    /// <param name="expectedLanguage">The language expected after the choice</param>
    /// <param name="expectedTag">The document language expected after the choice</param>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, EnglishLanguageSwitch, "Deutsch", UiLanguage.German, "de")]
    [DataRow(UiLanguage.German, GermanLanguageSwitch, "English", UiLanguage.English, "en")]
    public async Task MainLayoutLanguageSwitchChangesTextsAndDocumentLanguage(UiLanguage startLanguage, string menuLabel, string option, UiLanguage expectedLanguage, string expectedTag)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var context = host.Context;
        var layout = RenderLayout(context, UiTheme.Light, startLanguage);
        var expected = SpecTexts(expectedLanguage);

        // Act
        await ChooseLanguageAsync(layout, menuLabel, option);

        // Assert
        var documentLanguage = context.JSInterop.Invocations[SetDocumentLanguage];

        Assert.HasCount(1, layout.FindAll(ByLabel(expected.NavigationButton)), $"The navigation button should be named '{expected.NavigationButton}'");
        Assert.AreEqual(expected.HomeEntry, layout.Find(".mud-nav-link").TextContent.Trim(), "The start page's entry should be in the chosen language");
        Assert.HasCount(1, ProfileSwitches(layout, expected.ProfileSwitch), "The profile switch should be in the chosen language");
        Assert.HasCount(1, layout.FindAll(ByLabel(expected.SwitchToDarkTheme)), $"The theme switch should be named '{expected.SwitchToDarkTheme}'");
        Assert.HasCount(1, layout.FindAll(ByLabel(expected.LanguageSwitch)), $"The language switch should be named '{expected.LanguageSwitch}'");
        Assert.HasCount(1, documentLanguage, "The document language should be set once");
        Assert.AreSequenceEqual([expectedTag], documentLanguage[0].Arguments.ToArray(), "The document language should name the chosen language");
        Assert.IsEmpty(context.Services.GetRequiredService<BunitNavigationManager>().History, "The language switch should not navigate or reload");
    }

    /// <summary>
    /// The language switch asks the browser to store the language chosen.
    /// </summary>
    /// <param name="startLanguage">The language the page starts with</param>
    /// <param name="menuLabel">The accessible name of the language switch</param>
    /// <param name="option">The option chosen</param>
    /// <param name="expectedValue">The stored value</param>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, EnglishLanguageSwitch, "Deutsch", "de")]
    [DataRow(UiLanguage.German, GermanLanguageSwitch, "English", "en")]
    public async Task MainLayoutLanguageSwitchStoresChoice(UiLanguage startLanguage, string menuLabel, string option, string expectedValue)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var context = host.Context;
        var layout = RenderLayout(context, UiTheme.Light, startLanguage);

        // Act
        await ChooseLanguageAsync(layout, menuLabel, option);

        // Assert
        var invocations = context.JSInterop.Invocations[StorePreference];

        Assert.HasCount(1, invocations, "The language switch should store the choice once");
        Assert.AreSequenceEqual([UiPreferences.LanguageCookieName, expectedValue], invocations[0].Arguments.ToArray(), "The language switch should store the language cookie with the language chosen");
    }

    /// <summary>
    /// The page inside the frame receives the language and the texts shown, not the language the page started with.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task MainLayoutLanguageSwitchCascadesCurrentLanguageToPage()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var context = host.Context;
        var layout = RenderLayout(context, UiTheme.Light, UiLanguage.English, RenderProbe);

        // Act
        await ChooseLanguageAsync(layout, EnglishLanguageSwitch, "Deutsch");

        // Assert
        Assert.AreEqual(nameof(UiLanguage.German), layout.Find(".probe-language").TextContent, "The page should receive the language shown");
        Assert.AreEqual("Startseite", layout.Find(".probe-home-entry").TextContent, "The page should receive the texts of the language shown");
    }

    /// <summary>
    /// A choice of range and axis, handed to the callback the frame cascades, stores both cookies with the fixed values.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task MainLayoutChartChoiceStoresBothCookies()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var context = host.Context;
        var layout = RenderLayout(context, UiTheme.Light, UiLanguage.English, RenderChoiceProbe);

        // Act
        await layout.Find(".probe-choose").ClickAsync(new MouseEventArgs());

        // Assert
        var stored = context.JSInterop.Invocations[StorePreference].Select(invocation => $"{invocation.Arguments[0]}={invocation.Arguments[1]}").Order().ToList();
        var expected = new[] { $"{UiPreferences.ChartAxisCookieName}=game", $"{UiPreferences.ChartRangeCookieName}=week" };

        Assert.AreSequenceEqual(expected, stored, "The choice should store the axis cookie and the range cookie once each, with their fixed values");
    }

    /// <summary>
    /// When the browser cannot store the choice, the page keeps it and logs only the kinds of the two choices.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task MainLayoutChartChoiceWhenStoreFailsKeepsChoiceAndLogsKindOnly()
    {
        // Arrange
        var loggerProvider = new Censio.Server.Data.Tests.RecordingLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(loggerProvider).SetMinimumLevel(LogLevel.Trace));

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken, configureServices: services => services.AddSingleton(loggerFactory).AddSingleton(typeof(ILogger<>), typeof(Logger<>)));

        var context = host.Context;

        context.JSInterop.SetupVoid(StorePreference, _ => true).SetException(new JSException("The browser refused the cookie week"));

        var layout = RenderLayout(context, UiTheme.Light, UiLanguage.English, RenderChoiceProbe);

        // Act
        await layout.Find(".probe-choose").ClickAsync(new MouseEventArgs());

        // Assert
        var entries = loggerProvider.Logger.Entries;
        var choiceEntries = entries.Where(entry => entry.Message.StartsWith("The browser did not store", StringComparison.Ordinal)).ToList();

        Assert.AreEqual("LastWeek GameTime", layout.Find(".probe-choice").TextContent, "The page should keep the choice although it was not stored");

        var expectedMessages = new[] { "The browser did not store the chart range choice.", "The browser did not store the time axis choice." };

        Assert.AreSequenceEqual(expectedMessages, choiceEntries.Select(entry => entry.Message).Order(StringComparer.Ordinal).ToList(), "Each failed store should be logged once, by its kind");
        Assert.IsTrue(choiceEntries.All(entry => entry.Level == LogLevel.Debug && entry.Exception is null), "The failed stores should be logged at Debug without the exception");
        Assert.IsEmpty(entries.Where(entry => entry.Message.Contains("week", StringComparison.Ordinal) || entry.Message.Contains("game", StringComparison.Ordinal)), "No log entry should hold a chosen value");
    }

    /// <summary>
    /// The page inside the frame receives the choice the page started with, then the choice made, not the one it started with.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC5")]
    public async Task MainLayoutChartChoiceCascadesToPage()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var context = host.Context;
        var start = new ChartChoice
                    {
                        Range = ChartRange.LastHour,
                        Axis = ChartAxis.RealTime
                    };
        var layout = RenderLayout(context, UiTheme.Light, UiLanguage.English, RenderChoiceProbe, start);
        var before = layout.Find(".probe-choice").TextContent;

        // Act
        await layout.Find(".probe-choose").ClickAsync(new MouseEventArgs());

        // Assert
        Assert.AreEqual("LastHour RealTime", before, "The page should start with the choice the frame was given");
        Assert.AreEqual("LastWeek GameTime", layout.Find(".probe-choice").TextContent, "The page should receive the choice made");
    }

    /// <summary>
    /// Without a profile the profile switch is disabled and shows only its label.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="expectedLabel">The label of the spec's table</param>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(UiLanguage.English, "Profile")]
    [DataRow(UiLanguage.German, "Profil")]
    public async Task MainLayoutProfileSwitchDisabledWithoutProfiles(UiLanguage language, string expectedLabel)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var context = host.Context;

        // Act
        var layout = RenderLayout(context, UiTheme.Light, language);

        // Assert
        var disabledButtons = layout.FindAll("button[disabled]");

        Assert.HasCount(1, disabledButtons, "The profile switch should be the one disabled button");
        Assert.AreEqual(expectedLabel, disabledButtons[0].TextContent.Trim(), "The profile switch should show only its label");
    }

    /// <summary>
    /// Once profiles exist, the profile switch is enabled and lists them by shown name, the unnamed one under the unnamed
    /// text and equal names told apart by the first eight characters of their identity, each a link to its overview.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task MainLayoutProfileSwitchListsByNameWithIdentityForEqualNames()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreProfileAsync(_secondProfile, "Beta");
        await host.StoreProfileAsync(_fourthProfile, string.Empty);
        await host.StoreProfileAsync(_thirdProfile, "alpha");
        await host.StoreProfileAsync(_firstProfile, "Beta");

        var layout = RenderLayout(host.Context, UiTheme.Light, UiLanguage.English);

        // Act
        await OpenProfileSwitchAsync(layout);

        // Assert
        Assert.IsFalse(ProfileSwitches(layout, "Profile").Single().HasAttribute("disabled"), "The profile switch should be enabled once a profile exists");
        Assert.AreSequenceEqual(PageTestHost.Expect("alpha", "Beta (11111111)", "Beta (22222222)", "Unnamed profile"), ProfileItems(layout), "The profiles should be listed by shown name");
        Assert.AreSequenceEqual(PageTestHost.Expect(ProfileLink(_thirdProfile), ProfileLink(_firstProfile), ProfileLink(_secondProfile), ProfileLink(_fourthProfile)), ProfileItemLinks(layout), "Each profile should link to its region overview");
    }

    /// <summary>
    /// The profile switch lists at most 100 profiles, then the line with the number of the others, which links nowhere.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task MainLayoutProfileSwitchListsAtMost100()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await StoreNumberedProfilesAsync(host, 101);

        var layout = RenderLayout(host.Context, UiTheme.Light, UiLanguage.English);

        // Act
        await OpenProfileSwitchAsync(layout);

        // Assert
        var expected = Enumerable.Range(1, 100).Select(number => string.Create(CultureInfo.InvariantCulture, $"Profile {number:000}")).Append("1 more profiles").ToList();
        var links = ProfileItemLinks(layout);

        Assert.AreSequenceEqual(expected, ProfileItems(layout), "The switch should list the first 100 profiles and then the number of the others");
        Assert.IsNull(links[^1], "The line with the number of the others should link nowhere");
    }

    /// <summary>
    /// A tick of a new profile stored while the frame is open adds the profile to the profile switch without a reload.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task MainLayoutProfileSwitchListsNewProfileLive()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreProfileAsync(_firstProfile, "First");

        var layout = RenderLayout(host.Context, UiTheme.Light, UiLanguage.English);

        await OpenProfileSwitchAsync(layout);

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_secondProfile, 0, PageTestHost.Island(3245, 1, "Isle A", PageTestHost.Entry(1, 1f, 1f, 0f, 1, 100f))));

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("First", "Unnamed profile"), ProfileItems(layout), "The new profile should be listed without a reload"), PageTestHost.WaitBound);
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// On a page whose address carries a profile, the Regions entry of the navigation links to that profile's overview;
    /// after a navigation to an address without a profile it links to <c>/regions</c> again.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task MainLayoutRegionsEntryCarriesShownProfile()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var navigation = host.Context.Services.GetRequiredService<BunitNavigationManager>();

        navigation.NavigateTo($"/profiles/{_firstProfile}/islands/3245/1/0");

        var layout = RenderLayout(host.Context, UiTheme.Light, UiLanguage.English);

        Assert.AreEqual(ProfileLink(_firstProfile), RegionsEntryLink(layout), "The Regions entry should carry the profile of the address");

        // Act
        navigation.NavigateTo("/");

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreEqual("/regions", RegionsEntryLink(layout), "The Regions entry should lead to /regions on an address without a profile"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// The navigation lists the trade-routes entry after the Regions and goods entries in the language shown, leading to the trade
    /// routes of the profile the address carries, or to <c>/trade-routes</c> elsewhere, and marked on its own address.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="address">The address of the page</param>
    /// <param name="entries">The texts of the navigation entries in order</param>
    /// <param name="expectedLink">The address the trade-routes entry should lead to</param>
    /// <param name="marked">Whether the trade-routes entry should be marked</param>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, "/profiles/" + FirstProfileText + "/islands/3245/1/0", "Home|Regions|Goods|Trade routes", FirstTradeRoutesLink, false)]
    [DataRow(UiLanguage.German, "/", "Startseite|Regionen|Waren|Handelsrouten", "/trade-routes", false)]
    [DataRow(UiLanguage.English, FirstTradeRoutesLink, "Home|Regions|Goods|Trade routes", FirstTradeRoutesLink, true)]
    [DataRow(UiLanguage.German, "/trade-routes", "Startseite|Regionen|Waren|Handelsrouten", "/trade-routes", true)]
    public async Task MainLayoutListsTradeRoutesEntryAfterRegions(UiLanguage language, string address, string entries, string expectedLink, bool marked)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        host.Context.Services.GetRequiredService<BunitNavigationManager>().NavigateTo(address);

        // Act
        var layout = RenderLayout(host.Context, UiTheme.Light, language);

        // Assert
        var links = layout.FindAll(".mud-nav-link");
        var entry = links[^1];

        Assert.AreEqual(entries, string.Join('|', links.Select(link => link.TextContent.Trim())), "The navigation should list the trade-routes entry last, after the Regions and goods entries");
        Assert.AreEqual(expectedLink, entry.GetAttribute("href"), "The trade-routes entry should lead to the trade routes of the shown profile, or of the newest");
        Assert.AreEqual(marked, entry.ClassList.Contains("active"), "The trade-routes entry should be marked on its own address only");
    }

    /// <summary>
    /// The navigation lists the goods entry in the language shown between the Regions and trade-routes entries, leading to the
    /// goods search of the profile the address carries, or to <c>/goods</c> elsewhere, and marked on the goods addresses only.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="address">The address of the page</param>
    /// <param name="neighbours">The texts of the entries before the goods entry, the goods entry and the entry after it</param>
    /// <param name="expectedLink">The address the goods entry should lead to</param>
    /// <param name="marked">Whether the goods entry should be marked</param>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(UiLanguage.English, "/profiles/" + FirstProfileText + "/islands/3245/1/0", "Regions|Goods|Trade routes", FirstGoodsLink, false, DisplayName = "Island address, English")]
    [DataRow(UiLanguage.German, "/", "Regionen|Waren|Handelsrouten", "/goods", false, DisplayName = "Start page, German")]
    [DataRow(UiLanguage.German, FirstTradeRoutesLink, "Regionen|Waren|Handelsrouten", FirstGoodsLink, false, DisplayName = "Trade routes of a profile, German")]
    [DataRow(UiLanguage.English, FirstGoodsLink, "Regions|Goods|Trade routes", FirstGoodsLink, true, DisplayName = "Goods of a profile, English")]
    [DataRow(UiLanguage.German, FirstGoodsLink + "/7", "Regionen|Waren|Handelsrouten", FirstGoodsLink, true, DisplayName = "Result of a profile, German")]
    [DataRow(UiLanguage.English, "/goods", "Regions|Goods|Trade routes", "/goods", true, DisplayName = "Goods of the newest profile, English")]
    public async Task MainLayoutListsGoodsEntryBetweenRegionsAndTradeRoutes(UiLanguage language, string address, string neighbours, string expectedLink, bool marked)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        host.Context.Services.GetRequiredService<BunitNavigationManager>().NavigateTo(address);

        var goodsText = neighbours.Split('|')[1];

        // Act
        var layout = RenderLayout(host.Context, UiTheme.Light, language);

        // Assert
        var links = layout.FindAll(".mud-nav-link");
        var index = links.ToList().FindIndex(link => link.TextContent.Trim() == goodsText);

        Assert.IsGreaterThan(0, index, "The navigation should list the goods entry after another entry");
        Assert.IsLessThan(links.Count - 1, index, "The navigation should list another entry after the goods entry");
        Assert.AreEqual(neighbours, string.Join('|', links.Skip(index - 1).Take(3).Select(link => link.TextContent.Trim())), "The goods entry should stand between the Regions and trade-routes entries");
        Assert.AreEqual(expectedLink, links[index].GetAttribute("href"), "The goods entry should lead to the goods search of the shown profile, or of the newest");
        Assert.AreEqual(marked, links[index].ClassList.Contains("active"), "The goods entry should be marked on the goods addresses only");
    }

    /// <summary>
    /// A hello that renames a listed profile changes its line in the profile switch without a reload.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task MainLayoutProfileSwitchShowsHelloRenameLive()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreProfileAsync(_firstProfile, "Old name");

        var layout = RenderLayout(host.Context, UiTheme.Light, UiLanguage.English);

        await OpenProfileSwitchAsync(layout);

        // Act
        await host.StoreProfileAsync(_firstProfile, "New name");

        // Assert
        await layout.WaitForAssertionAsync(() => Assert.AreSequenceEqual(PageTestHost.Expect("New name"), ProfileItems(layout), "The renamed profile should be listed under its new name without a reload"), PageTestHost.WaitBound);
        Assert.IsEmpty(host.Context.Services.GetRequiredService<BunitNavigationManager>().History, "The update should not navigate or reload");
    }

    /// <summary>
    /// A tick of a listed profile keeps the profile switch's lines and links as they were.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC6")]
    public async Task MainLayoutProfileSwitchKeepsLinesOnTickOfListedProfile()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreProfileAsync(_firstProfile, "First");

        var layout = RenderLayout(host.Context, UiTheme.Light, UiLanguage.English);

        await OpenProfileSwitchAsync(layout);

        var rendersBefore = layout.RenderCount;

        // Act
        await host.StoreTicksAsync(PageTestHost.Tick(_firstProfile, 0, PageTestHost.Island(3245, 1, "Isle A", PageTestHost.Entry(1, 1f, 1f, 0f, 1, 100f))));

        // Assert
        await layout.WaitForStateAsync(() => layout.RenderCount > rendersBefore, PageTestHost.WaitBound);

        Assert.AreSequenceEqual(PageTestHost.Expect("First"), ProfileItems(layout), "The listed profile should keep its line");
        Assert.AreSequenceEqual(PageTestHost.Expect(ProfileLink(_firstProfile)), ProfileItemLinks(layout), "The listed profile should keep its link");
    }

    /// <summary>
    /// A profile name with markup shows its characters in the profile switch, not markup.
    /// </summary>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC10")]
    public async Task MainLayoutProfileNameWithMarkupShowsCharacters()
    {
        // Arrange
        const string name = "<b>Bold</b> & <img src=x>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        await host.StoreProfileAsync(_firstProfile, name);

        var layout = RenderLayout(host.Context, UiTheme.Light, UiLanguage.English);

        // Act
        await OpenProfileSwitchAsync(layout);

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect(name), ProfileItems(layout), "The profile name should show its characters");
        Assert.IsEmpty(layout.FindAll(".mud-menu-item b, .mud-menu-item img"), "The profile name should not be rendered as markup");
    }

    /// <summary>
    /// The navigation starts open; the navigation button closes it and opens it again.
    /// </summary>
    /// <param name="clicks">The number of clicks on the navigation button</param>
    /// <param name="expectedState">The class of the drawer's state after the clicks</param>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC8")]
    [DataRow(1, "mud-drawer--closed")]
    [DataRow(2, "mud-drawer--open")]
    public async Task MainLayoutNavigationButtonClosesAndOpensDrawer(int clicks, string expectedState)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var context = host.Context;
        var layout = RenderLayout(context, UiTheme.Light, UiLanguage.English);

        // Act
        await ClickNavigationButtonAsync(layout, clicks);

        // Assert
        Assert.Contains(expectedState, layout.Find(DrawerSelector).ClassList, $"The drawer should carry {expectedState} after {clicks} click(s)");
    }

    /// <summary>
    /// The layout does not observe the system's colour scheme, so only the stored or default theme decides the palette.
    /// </summary>
    /// <param name="theme">The theme the page starts with</param>
    /// <returns>A task that completes when the test is done</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(UiTheme.Light)]
    [DataRow(UiTheme.Dark)]
    public async Task MainLayoutRenderDoesNotWatchSystemDarkMode(UiTheme theme)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var context = host.Context;

        // Act
        RenderLayout(context, theme, UiLanguage.English);

        // Assert
        Assert.IsEmpty(context.JSInterop.Invocations.Where(invocation => invocation.Identifier == WatchDarkMode).Select(invocation => invocation.Identifier), "The layout should not watch the system's colour scheme");
    }

    /// <summary>
    /// Renders the layout with the cascaded start values and a page body.
    /// </summary>
    /// <param name="context">The bUnit context</param>
    /// <param name="theme">The theme the page starts with</param>
    /// <param name="language">The language the page starts with</param>
    /// <param name="body">The page body, or <c>null</c> for a plain text</param>
    /// <param name="choice">The chart choice the page starts with, or <see langword="null" /> for none</param>
    /// <returns>The rendered layout</returns>
    private static IRenderedComponent<MainLayout> RenderLayout(BunitContext context, UiTheme theme, UiLanguage language, RenderFragment? body = null, ChartChoice? choice = null)
    {
        return context.Render<MainLayout>(parameters =>
                                          {
                                              parameters.AddCascadingValue(theme)
                                                        .AddCascadingValue(language)
                                                        .Add(layout => layout.Body, body ?? RenderPlainBody);

                                              if (choice is not null)
                                              {
                                                  parameters.AddCascadingValue(choice);
                                              }
                                          });
    }

    /// <summary>
    /// Renders a plain page body.
    /// </summary>
    /// <param name="builder">The render tree builder</param>
    private static void RenderPlainBody(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
    {
        builder.AddContent(0, "Page");
    }

    /// <summary>
    /// Renders a page stand-in that shows the chart choice it receives and chooses a week on the game-time axis.
    /// </summary>
    /// <param name="builder">The render tree builder</param>
    private static void RenderChoiceProbe(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
    {
        builder.OpenComponent<CascadedChartChoiceProbe>(0);
        builder.CloseComponent();
    }

    /// <summary>
    /// Renders the probe that shows the cascaded language as the page body.
    /// </summary>
    /// <param name="builder">The render tree builder</param>
    private static void RenderProbe(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
    {
        builder.OpenComponent<CascadedLanguageProbe>(0);
        builder.CloseComponent();
    }

    /// <summary>
    /// Opens the language switch and chooses an option.
    /// </summary>
    /// <param name="layout">The rendered layout</param>
    /// <param name="menuLabel">The accessible name of the language switch</param>
    /// <param name="option">The option chosen</param>
    /// <returns>A task that completes when the option is chosen</returns>
    private static async Task ChooseLanguageAsync(IRenderedComponent<MainLayout> layout, string menuLabel, string option)
    {
        await layout.Find(ByLabel(menuLabel)).ClickAsync(new MouseEventArgs());
        await layout.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == option).ClickAsync(new MouseEventArgs());
    }

    /// <summary>
    /// Clicks the navigation button a number of times.
    /// </summary>
    /// <param name="layout">The rendered layout</param>
    /// <param name="clicks">The number of clicks</param>
    /// <returns>A task that completes after the last click</returns>
    private static async Task ClickNavigationButtonAsync(IRenderedComponent<MainLayout> layout, int clicks)
    {
        for (var click = 0; click < clicks; click++)
        {
            await layout.Find(ByLabel(EnglishNavigationButton)).ClickAsync(new MouseEventArgs());
        }
    }

    /// <summary>
    /// Gets the declaration of the background variable the theme provider writes for a theme's palette.
    /// </summary>
    /// <param name="theme">The theme</param>
    /// <returns>The declaration</returns>
    private static string PaletteBackground(UiTheme theme)
    {
        var mudTheme = CensioTheme.Create();
        var color = theme == UiTheme.Dark ? mudTheme.PaletteDark.Background : mudTheme.PaletteLight.Background;

        return string.Create(CultureInfo.InvariantCulture, $"--mud-palette-background: rgba({color.R},{color.G},{color.B},1)");
    }

    /// <summary>
    /// Stores profiles named <c>Profile 001</c> and onwards, each with a new identity.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="count">The number of profiles</param>
    /// <returns>A task that completes when the profiles are stored</returns>
    private static async Task StoreNumberedProfilesAsync(PageTestHost host, int count)
    {
        foreach (var number in Enumerable.Range(1, count))
        {
            await host.StoreProfileAsync(Guid.NewGuid(), string.Create(CultureInfo.InvariantCulture, $"Profile {number:000}"));
        }
    }

    /// <summary>
    /// Gives the buttons of the app bar whose text is the profile switch's label.
    /// </summary>
    /// <param name="layout">The rendered layout</param>
    /// <param name="label">The label of the profile switch</param>
    /// <returns>The buttons</returns>
    private static List<AngleSharp.Dom.IElement> ProfileSwitches(IRenderedComponent<MainLayout> layout, string label)
    {
        return [.. layout.FindAll(".mud-appbar button").Where(button => button.TextContent.Trim() == label)];
    }

    /// <summary>
    /// Opens the English profile switch.
    /// </summary>
    /// <param name="layout">The rendered layout</param>
    /// <returns>A task that completes when the switch is open</returns>
    private static async Task OpenProfileSwitchAsync(IRenderedComponent<MainLayout> layout)
    {
        await ProfileSwitches(layout, "Profile").Single().ClickAsync(new MouseEventArgs());
    }

    /// <summary>
    /// Gives the texts of the open profile switch's lines.
    /// </summary>
    /// <param name="layout">The rendered layout</param>
    /// <returns>The texts</returns>
    private static List<string> ProfileItems(IRenderedComponent<MainLayout> layout)
    {
        return [.. layout.FindAll(".mud-menu-item").Select(item => item.TextContent.Trim())];
    }

    /// <summary>
    /// Gives the addresses the open profile switch's lines link to, <see langword="null" /> for a line without a link.
    /// </summary>
    /// <param name="layout">The rendered layout</param>
    /// <returns>The addresses</returns>
    private static List<string?> ProfileItemLinks(IRenderedComponent<MainLayout> layout)
    {
        return [.. layout.FindAll(".mud-menu-item").Select(item => item.GetAttribute("href") ?? item.QuerySelector("a")?.GetAttribute("href") ?? item.Closest("a")?.GetAttribute("href"))];
    }

    /// <summary>
    /// Gives the address the Regions entry of the navigation links to.
    /// </summary>
    /// <param name="layout">The rendered layout</param>
    /// <returns>The address, or <see langword="null" /> when the entry has none</returns>
    private static string? RegionsEntryLink(IRenderedComponent<MainLayout> layout)
    {
        return layout.FindAll(".mud-nav-link").Single(link => link.TextContent.Trim() == "Regions").GetAttribute("href");
    }

    /// <summary>
    /// Gives the address of a profile's region overview.
    /// </summary>
    /// <param name="profileId">The profile identity</param>
    /// <returns>The address</returns>
    private static string ProfileLink(Guid profileId)
    {
        return $"/profiles/{profileId}/regions";
    }

    /// <summary>
    /// Gets the selector of a button by its accessible name.
    /// </summary>
    /// <param name="label">The accessible name</param>
    /// <returns>The selector</returns>
    private static string ByLabel(string label)
    {
        return $"button[aria-label='{label}']";
    }

    /// <summary>
    /// Gets the texts of the spec's table for a language.
    /// </summary>
    /// <param name="language">The language</param>
    /// <returns>
    /// The navigation button, start page entry, profile switch, theme switch in the light theme and language
    /// switch texts
    /// </returns>
    private static (string NavigationButton, string HomeEntry, string ProfileSwitch, string SwitchToDarkTheme, string LanguageSwitch) SpecTexts(UiLanguage language)
    {
        return language == UiLanguage.German
                   ? ("Navigation öffnen oder schließen", "Startseite", "Profil", "Zum dunklen Design wechseln", GermanLanguageSwitch)
                   : (EnglishNavigationButton, "Home", "Profile", EnglishSwitchToDark, EnglishLanguageSwitch);
    }

    #endregion // Methods
}