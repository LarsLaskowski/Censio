using System.Globalization;
using System.Text.RegularExpressions;

using MudBlazor;
using MudBlazor.Utilities;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="CensioTheme" />.
/// </summary>
[TestClass]
public sealed class CensioThemeTests
{
    #region Constants

    /// <summary>
    /// The WCAG 2.1 level AA contrast of text against its background.
    /// </summary>
    private const double TextContrast = 4.5;

    /// <summary>
    /// The WCAG 2.1 level AA contrast of a control boundary, an icon or a focus indicator against its surroundings.
    /// </summary>
    private const double LineContrast = 3.0;

    /// <summary>
    /// The highest value of a colour channel.
    /// </summary>
    private const double ChannelMaximum = 255.0;

    /// <summary>
    /// The opacity of an alert's icon, set by <c>.mud-alert-icon</c> in MudBlazor's stylesheet.
    /// </summary>
    private const double AlertIconOpacity = 0.9;

    #endregion // Constants

    #region Methods

    /// <summary>
    /// Every text-background pair, control boundary, icon and focus indicator of both palettes meets the contrast level of
    /// WCAG 2.1 AA against the surface it lies on; both colours of a pair are opaque, so the ratio is the rendered one.
    /// </summary>
    /// <param name="theme">The theme whose palette is checked</param>
    /// <param name="foregroundName">The name of the foreground colour of the palette</param>
    /// <param name="backgroundName">The name of the background colour of the palette</param>
    /// <param name="minimum">The lowest contrast ratio allowed</param>
    [TestMethod]
    [TestCategory("AC7")]
    [TestCategory("AC10")]
    [DataRow(UiTheme.Light, nameof(Palette.TextPrimary), nameof(Palette.Background), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.TextPrimary), nameof(Palette.Surface), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.TextSecondary), nameof(Palette.Background), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.TextSecondary), nameof(Palette.Surface), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.AppbarText), nameof(Palette.AppbarBackground), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.DrawerText), nameof(Palette.DrawerBackground), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.Primary), nameof(Palette.Background), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.Primary), nameof(Palette.Surface), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.Primary), nameof(Palette.DrawerBackground), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.PrimaryContrastText), nameof(Palette.Primary), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.SecondaryContrastText), nameof(Palette.Secondary), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.Secondary), nameof(Palette.Background), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.Secondary), nameof(Palette.Surface), TextContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.DrawerIcon), nameof(Palette.DrawerBackground), LineContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.ActionDefault), nameof(Palette.Background), LineContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.ActionDefault), nameof(Palette.Surface), LineContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.LinesInputs), nameof(Palette.Background), LineContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.LinesInputs), nameof(Palette.Surface), LineContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.AppbarText), nameof(Palette.AppbarBackground), LineContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.Primary), nameof(Palette.DrawerBackground), LineContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.Primary), nameof(Palette.Background), LineContrast)]
    [DataRow(UiTheme.Light, nameof(Palette.Primary), nameof(Palette.Surface), LineContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.TextPrimary), nameof(Palette.Background), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.TextPrimary), nameof(Palette.Surface), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.TextSecondary), nameof(Palette.Background), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.TextSecondary), nameof(Palette.Surface), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.AppbarText), nameof(Palette.AppbarBackground), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.DrawerText), nameof(Palette.DrawerBackground), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.Primary), nameof(Palette.Background), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.Primary), nameof(Palette.Surface), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.Primary), nameof(Palette.DrawerBackground), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.PrimaryContrastText), nameof(Palette.Primary), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.SecondaryContrastText), nameof(Palette.Secondary), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.Secondary), nameof(Palette.Background), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.Secondary), nameof(Palette.Surface), TextContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.DrawerIcon), nameof(Palette.DrawerBackground), LineContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.ActionDefault), nameof(Palette.Background), LineContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.ActionDefault), nameof(Palette.Surface), LineContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.LinesInputs), nameof(Palette.Background), LineContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.LinesInputs), nameof(Palette.Surface), LineContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.AppbarText), nameof(Palette.AppbarBackground), LineContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.Primary), nameof(Palette.DrawerBackground), LineContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.Primary), nameof(Palette.Background), LineContrast)]
    [DataRow(UiTheme.Dark, nameof(Palette.Primary), nameof(Palette.Surface), LineContrast)]
    public void CensioThemeCreatePalettesMeetContrastLevels(UiTheme theme, string foregroundName, string backgroundName, double minimum)
    {
        // Act
        var palette = SelectPalette(CensioTheme.Create(), theme);

        // Assert
        var foreground = ReadColor(palette, foregroundName);
        var background = ReadColor(palette, backgroundName);

        Assert.AreEqual(byte.MaxValue, foreground.A, $"{foregroundName} of the {theme} palette should be opaque");
        Assert.AreEqual(byte.MaxValue, background.A, $"{backgroundName} of the {theme} palette should be opaque");
        Assert.IsGreaterThanOrEqualTo(minimum, ContrastRatio(foreground, background), $"{foregroundName} on {backgroundName} of the {theme} palette should reach {minimum}:1");
    }

    /// <summary>
    /// The colours of a negative and a positive delta reach the text contrast of WCAG 2.1 AA against the surface and the
    /// background of both themes, and are opaque, so the ratio is the rendered one.
    /// </summary>
    /// <param name="theme">The theme whose palette is checked</param>
    /// <param name="deltaColorName">The name of the delta colour of the palette</param>
    /// <param name="expectedColor">The colour the plan sets, as <c>#RRGGBB</c></param>
    /// <param name="backgroundName">The name of the background colour of the palette</param>
    [TestMethod]
    [TestCategory("AC10")]
    [DataRow(UiTheme.Light, nameof(Palette.Error), "#A4161A", nameof(Palette.Surface))]
    [DataRow(UiTheme.Light, nameof(Palette.Error), "#A4161A", nameof(Palette.Background))]
    [DataRow(UiTheme.Light, nameof(Palette.Success), "#1B6B2F", nameof(Palette.Surface))]
    [DataRow(UiTheme.Light, nameof(Palette.Success), "#1B6B2F", nameof(Palette.Background))]
    [DataRow(UiTheme.Dark, nameof(Palette.Error), "#FF8A80", nameof(Palette.Surface))]
    [DataRow(UiTheme.Dark, nameof(Palette.Error), "#FF8A80", nameof(Palette.Background))]
    [DataRow(UiTheme.Dark, nameof(Palette.Success), "#7FD08E", nameof(Palette.Surface))]
    [DataRow(UiTheme.Dark, nameof(Palette.Success), "#7FD08E", nameof(Palette.Background))]
    public void CensioThemeDeltaColoursMeetTextContrast(UiTheme theme, string deltaColorName, string expectedColor, string backgroundName)
    {
        // Act
        var palette = SelectPalette(CensioTheme.Create(), theme);

        // Assert
        var delta = ReadColor(palette, deltaColorName);
        var background = ReadColor(palette, backgroundName);

        Assert.AreEqual(expectedColor, string.Create(CultureInfo.InvariantCulture, $"#{delta.R:X2}{delta.G:X2}{delta.B:X2}"), $"{deltaColorName} of the {theme} palette should be the plan's colour");
        Assert.AreEqual(byte.MaxValue, delta.A, $"{deltaColorName} of the {theme} palette should be opaque");
        Assert.AreEqual(byte.MaxValue, background.A, $"{backgroundName} of the {theme} palette should be opaque");
        Assert.IsGreaterThanOrEqualTo(TextContrast, ContrastRatio(delta, background), $"{deltaColorName} on {backgroundName} of the {theme} palette should reach {TextContrast}:1");
    }

    /// <summary>
    /// The text and the icon of the Companion's warning banner reach the contrast of WCAG 2.1 AA in both themes against the
    /// banner's tinted background, the warning colour at the hover opacity over the page background.
    /// </summary>
    /// <param name="theme">The theme whose palette is checked</param>
    /// <param name="expectedColor">The warning colour the plan sets, as <c>#RRGGBB</c></param>
    [TestMethod]
    [TestCategory("AC1")]
    [TestCategory("AC2")]
    [DataRow(UiTheme.Light, "#8A4B00")]
    [DataRow(UiTheme.Dark, "#FFB74D")]
    public void CensioThemeWarningBannerMeetsContrast(UiTheme theme, string expectedColor)
    {
        // Act
        var palette = SelectPalette(CensioTheme.Create(), theme);

        // Assert
        var warning = palette.Warning;
        var text = new MudColor(palette.WarningDarken);
        var page = palette.Background;

        Assert.AreEqual(expectedColor, string.Create(CultureInfo.InvariantCulture, $"#{warning.R:X2}{warning.G:X2}{warning.B:X2}"), $"Warning of the {theme} palette should be the plan's colour");
        Assert.AreEqual(byte.MaxValue, warning.A, $"Warning of the {theme} palette should be opaque");
        Assert.AreEqual(byte.MaxValue, text.A, $"WarningDarken of the {theme} palette should be opaque");
        Assert.AreEqual(byte.MaxValue, page.A, $"Background of the {theme} palette should be opaque");

        var banner = Compose(warning, palette.HoverOpacity, page);
        var icon = Compose(warning, AlertIconOpacity, banner);

        Assert.IsGreaterThanOrEqualTo(TextContrast, ContrastRatio(text, banner), $"The banner's text of the {theme} palette should reach {TextContrast}:1");
        Assert.IsGreaterThanOrEqualTo(LineContrast, ContrastRatio(icon, banner), $"The banner's icon of the {theme} palette should reach {LineContrast}:1");
    }

    /// <summary>
    /// The highlighted route row has the drawer background and a bar in the primary colour, and its text and problem counts
    /// reach the text contrast of WCAG 2.1 AA on that background in both themes.
    /// </summary>
    /// <param name="theme">The theme whose palette is checked</param>
    [TestMethod]
    [TestCategory("AC14")]
    [DataRow(UiTheme.Light)]
    [DataRow(UiTheme.Dark)]
    public void CensioThemeHighlightedRowMeetsContrast(UiTheme theme)
    {
        // Arrange
        var style = RepositoryDocument.Read("src/Censio.Server/wwwroot/css/censio.css");

        // Act
        var declarations = string.Concat(Regex.Matches(style, @"[^{}]*\.censio-route-highlight[^{}]*\{([^{}]*)\}", RegexOptions.None, TimeSpan.FromSeconds(1)).Select(match => match.Groups[1].Value));
        var palette = SelectPalette(CensioTheme.Create(), theme);

        // Assert
        Assert.MatchesRegex(@"background(-color)?\s*:\s*var\(--mud-palette-drawer-background\)", declarations, "The highlighted row should have the drawer background");
        Assert.Contains("var(--mud-palette-primary)", declarations, "The highlighted row should have its bar in the primary colour");
        Assert.IsGreaterThanOrEqualTo(TextContrast, ContrastRatio(palette.TextPrimary, palette.DrawerBackground), $"The row's text should reach {TextContrast}:1 in the {theme} theme");
        Assert.IsGreaterThanOrEqualTo(TextContrast, ContrastRatio(palette.Error, palette.DrawerBackground), $"The row's problem counts should reach {TextContrast}:1 in the {theme} theme");
    }

    /// <summary>
    /// Selects the palette of a theme.
    /// </summary>
    /// <param name="mudTheme">The MudBlazor theme</param>
    /// <param name="theme">The theme</param>
    /// <returns>The palette</returns>
    private static Palette SelectPalette(MudTheme mudTheme, UiTheme theme)
    {
        return theme == UiTheme.Dark ? mudTheme.PaletteDark : mudTheme.PaletteLight;
    }

    /// <summary>
    /// Reads a colour of a palette by its property name.
    /// </summary>
    /// <param name="palette">The palette</param>
    /// <param name="colorName">The name of the colour property</param>
    /// <returns>The colour</returns>
    private static MudColor ReadColor(Palette palette, string colorName)
    {
        return (MudColor)typeof(Palette).GetProperty(colorName)!.GetValue(palette)!;
    }

    /// <summary>
    /// Composes a translucent colour over an opaque background.
    /// </summary>
    /// <param name="source">The colour on top</param>
    /// <param name="opacity">The opacity of the colour on top, from 0 to 1</param>
    /// <param name="background">The opaque colour below</param>
    /// <returns>The opaque colour shown, each channel rounded to a byte</returns>
    private static MudColor Compose(MudColor source, double opacity, MudColor background)
    {
        return new MudColor(Blend(source.R, opacity, background.R), Blend(source.G, opacity, background.G), Blend(source.B, opacity, background.B), byte.MaxValue);
    }

    /// <summary>
    /// Blends one colour channel over another.
    /// </summary>
    /// <param name="source">The channel on top</param>
    /// <param name="opacity">The opacity of the channel on top, from 0 to 1</param>
    /// <param name="background">The channel below</param>
    /// <returns>The blended channel</returns>
    private static byte Blend(byte source, double opacity, byte background)
    {
        return (byte)Math.Round((source * opacity) + (background * (1 - opacity)));
    }

    /// <summary>
    /// Computes the WCAG 2.1 contrast ratio of two colours.
    /// </summary>
    /// <param name="first">The first colour</param>
    /// <param name="second">The second colour</param>
    /// <returns>The ratio of the lighter to the darker colour's relative luminance, each plus 0.05</returns>
    private static double ContrastRatio(MudColor first, MudColor second)
    {
        var firstLuminance = RelativeLuminance(first);
        var secondLuminance = RelativeLuminance(second);

        return (Math.Max(firstLuminance, secondLuminance) + 0.05) / (Math.Min(firstLuminance, secondLuminance) + 0.05);
    }

    /// <summary>
    /// Computes the WCAG 2.1 relative luminance of a colour.
    /// </summary>
    /// <param name="color">The colour</param>
    /// <returns>The relative luminance between 0 and 1</returns>
    private static double RelativeLuminance(MudColor color)
    {
        return (0.2126 * Linearize(color.R)) + (0.7152 * Linearize(color.G)) + (0.0722 * Linearize(color.B));
    }

    /// <summary>
    /// Converts an sRGB colour channel into its linear value.
    /// </summary>
    /// <param name="channel">The channel value from 0 to 255</param>
    /// <returns>The linear value between 0 and 1</returns>
    private static double Linearize(byte channel)
    {
        var value = channel / ChannelMaximum;

        return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    #endregion // Methods
}