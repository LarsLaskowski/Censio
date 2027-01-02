using System.Globalization;
using System.Text.RegularExpressions;

using AngleSharp.Dom;

using Bunit;
using Bunit.JSInterop;

using Censio.Server.Components;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

using TestContext = Microsoft.VisualStudio.TestTools.UnitTesting.TestContext;

namespace Censio.Server.Tests;

/// <summary>
/// Tests for the trend chart of a data page, <see cref="TrendChart" />.
/// </summary>
[TestClass]
public sealed partial class TrendChartTests
{
    #region Constants

    /// <summary>
    /// The browser function that gives the UTC offset of an instant.
    /// </summary>
    private const string UtcOffsetMinutes = "censio.utcOffsetMinutes";

    /// <summary>
    /// The selector of the drawn chart.
    /// </summary>
    private const string ChartSelector = "svg.mud-chart-line";

    /// <summary>
    /// The selector of the hover points of the drawn chart.
    /// </summary>
    private const string PointSelector = "svg.mud-chart-line circle";

    /// <summary>
    /// The heading of the charts of the tests.
    /// </summary>
    private const string Heading = "This island";

    /// <summary>
    /// How long the test waits to see that nothing changes, in milliseconds.
    /// </summary>
    private const int NegativeWaitMilliseconds = 300;

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The receive time of the latest tick of the first read.
    /// </summary>
    private static readonly DateTimeOffset _asOf = new(2026, 11, 13, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// The receive time of the latest tick of the second read.
    /// </summary>
    private static readonly DateTimeOffset _laterAsOf = new(2026, 11, 13, 12, 2, 0, TimeSpan.Zero);

    /// <summary>
    /// The time of the first point of the charts.
    /// </summary>
    private static readonly DateTimeOffset _start = new(2026, 11, 13, 11, 0, 0, TimeSpan.Zero);

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TrendChartTests" /> class.
    /// </summary>
    /// <param name="testContext">The test context</param>
    public TrendChartTests(TestContext testContext)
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
    /// A chart whose range holds more points than it shows names the newest 2,880 and the count under the chart, in the
    /// language shown; a chart that shows every point of its range has no such line.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="totalCount">The number of points the range holds</param>
    /// <param name="expectedPattern">The pattern of the line, or an empty text for none</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(UiLanguage.English, 3000, "Showing the newest 2,880 of 3[,.]?000 points\\.")]
    [DataRow(UiLanguage.German, 3000, "Die neuesten 2\\.880 von 3[,.]?000 Punkten angezeigt\\.")]
    [DataRow(UiLanguage.English, 10, "")]
    [DataRow(UiLanguage.German, 10, "")]
    public async Task TrendChartOverCapShowsNewestAndCapLine(UiLanguage language, int totalCount, string expectedPattern)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        // Act
        var chart = RenderChart(host, language, TrendKind.Good, CreateRead(TickView(10, totalCount)), _asOf, 1);

        // Assert
        await chart.WaitForAssertionAsync(() => Assert.HasCount(1, chart.FindAll(ChartSelector), "The chart should be drawn"), PageTestHost.WaitBound);

        var text = PageTestHost.Text(chart);

        if (expectedPattern.Length > 0)
        {
            Assert.IsTrue(Regex.IsMatch(text, expectedPattern), $"The chart should name the cap and the count in {language}, but shows '{text}'");
        }
        else
        {
            Assert.DoesNotContain("newest", text, StringComparison.OrdinalIgnoreCase, "A chart that shows all its points should have no cap line");
            Assert.DoesNotContain("neuesten", text, StringComparison.OrdinalIgnoreCase, "A chart that shows all its points should have no cap line");
        }
    }

    /// <summary>
    /// While the chart shows its loading text, before the read or before the browser's offset, the text reserves the
    /// chart's height and the legend stands directly under it, so that a target below the chart stays where the page
    /// scrolled to it.
    /// </summary>
    /// <param name="hasRead">Whether the chart has a read and waits for the browser's offset</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC6")]
    [TestCategory("AC1")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task TrendChartLoadingTextReservesChartHeight(bool hasRead)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        SetupOffsetFor(host, _asOf);

        var style = RepositoryDocument.Read("src/Censio.Server/wwwroot/css/censio.css");

        // Act
        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, hasRead ? CreateRead(TickView(3, 3)) : null, _asOf, 1);

        // Assert
        var loading = chart.Find("p.censio-chart-loading");

        Assert.AreEqual(UiTexts.For(UiLanguage.English).Loading, loading.TextContent.Trim(), "The reserved element should be the loading text");
        Assert.MatchesRegex(@"\.censio-chart-loading\s*\{[^{}]*min-height\s*:\s*300px", style, "The loading text should reserve the chart's height");

        var legend = chart.Find(".censio-chart-legend");

        Assert.AreEqual("censio-chart-loading", legend.PreviousElementSibling?.ClassName, "The legend should follow the loading text directly");
        Assert.AreSequenceEqual(["Production", "Consumption", "Delta"], LegendNames(legend), "The legend should name the three lines while loading");
    }

    /// <summary>
    /// The legend of a chart is the same while the chart waits for the browser's offset and once it is drawn: the names of
    /// the kind's lines in the language shown, directly under the chart's area, and MudBlazor's own legend is not drawn.
    /// </summary>
    /// <param name="kind">The kind of the chart</param>
    /// <param name="language">The language shown</param>
    /// <param name="names">The names of the lines, joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    [DataRow(TrendKind.Good, UiLanguage.English, "Production|Consumption|Delta")]
    [DataRow(TrendKind.Good, UiLanguage.German, "Produktion|Verbrauch|Delta")]
    [DataRow(TrendKind.Figures, UiLanguage.English, "Buildings|Produced goods|Goods with negative delta")]
    [DataRow(TrendKind.Figures, UiLanguage.German, "Gebäude|Produzierte Waren|Waren mit negativem Delta")]
    public async Task TrendChartLoadingAndDrawnShowSameLegend(TrendKind kind, UiLanguage language, string names)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var pending = SetupOffsetFor(host, _asOf);
        var chart = RenderChart(host, language, kind, CreateRead(TickView(3, 3)), _asOf, 1);
        var loadingLegend = chart.Find(".censio-chart-legend");
        var loadingMarkup = loadingLegend.OuterHtml;
        var loadingArea = loadingLegend.PreviousElementSibling?.ClassName;
        var loadingNames = LegendNames(loadingLegend);

        // Act
        pending.SetResult(60);

        // Assert
        await chart.WaitForAssertionAsync(() => Assert.HasCount(1, chart.FindAll(ChartSelector), "The chart should be drawn"), PageTestHost.WaitBound);

        var drawnLegends = chart.FindAll(".censio-chart-legend");

        Assert.AreSequenceEqual(names.Split('|'), loadingNames, "The legend should name the lines in line order while loading");
        Assert.AreEqual("censio-chart-loading", loadingArea, "The legend should follow the loading text directly");
        Assert.HasCount(1, drawnLegends, "The drawn chart should have one legend");
        Assert.AreEqual("censio-chart", drawnLegends[0].PreviousElementSibling?.ClassName, "The legend should follow the drawn chart directly");
        Assert.AreEqual(loadingMarkup, drawnLegends[0].OuterHtml, "The legend should not change when the chart is drawn");
        Assert.IsEmpty(chart.FindAll(".mud-chart-legend"), "MudBlazor's own legend should not be drawn");
    }

    /// <summary>
    /// A chart with a failed read, or whose read holds no value, shows its text and neither a legend nor a loading text.
    /// </summary>
    /// <param name="isFailed">Whether the read failed; otherwise it holds no point</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task TrendChartWithoutDrawingShowsNoLegend(bool isFailed)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var texts = UiTexts.For(UiLanguage.English);
        var read = isFailed
                       ? new TrendRead
                         {
                             View = null,
                             IsFailed = true
                         }
                       : CreateRead(TickView(0, 0));

        // Act
        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, read, _asOf, 1);

        // Assert
        var expected = isFailed ? texts.ReadFailed : texts.ChartNoValues;

        Assert.AreSequenceEqual([expected], [.. chart.FindAll("p").Select(paragraph => paragraph.TextContent.Trim())], "The chart should show only its text");
        Assert.IsEmpty(chart.FindAll(".censio-chart-legend"), "A chart without a drawing should have no legend");
    }

    /// <summary>
    /// A new read of the chart keeps the drawn chart while the browser's answer about the new instant is outstanding, then
    /// draws the new read.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    public async Task TrendChartNewReadKeepsChartUntilOffsetAnswers()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        SetupOffsetFor(host, _asOf).SetResult(60);

        var pending = SetupOffsetFor(host, _laterAsOf);
        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateRead(TickView(3, 3)), _asOf, 1);

        await chart.WaitForAssertionAsync(() => Assert.HasCount(9, chart.FindAll(PointSelector), "The first read should be drawn with three lines of three points"), PageTestHost.WaitBound);

        // Act
        chart.Render(parameters => parameters.Add(component => component.Read, CreateRead(TickView(4, 4))).Add(component => component.AsOf, _laterAsOf).Add(component => component.ReadNumber, 2));
        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        var pointsWhileAsking = chart.FindAll(PointSelector).Count;
        var textWhileAsking = PageTestHost.Text(chart);

        pending.SetResult(120);

        // Assert
        Assert.AreEqual(9, pointsWhileAsking, "The chart should keep showing the first read until the browser answers");
        Assert.DoesNotContain("Loading", textWhileAsking, "The chart should not fall back to the loading text while it asks");
        await chart.WaitForAssertionAsync(() => Assert.HasCount(12, chart.FindAll(PointSelector), "The new read should be drawn once the browser answered"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Hovering a point shows the time at the browser's offset, or in UTC without an answer, the mark of an hourly point and
    /// each line's value formatted for the language.
    /// </summary>
    /// <param name="kind">The kind of the chart</param>
    /// <param name="language">The language shown</param>
    /// <param name="offsetMinutes">The offset the browser gives, or <see langword="null" /> when it gives none</param>
    /// <param name="pointIndex">The index of the hovered point</param>
    /// <param name="expectedTexts">The texts the tooltip holds, joined by <c>|</c></param>
    /// <param name="unexpectedText">A text the tooltip does not hold, or an empty text</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(TrendKind.Good, UiLanguage.English, 60, 1, "2026-11-13 12:02|Production: 1,234.50|Consumption: 2.50|Delta: +1.25", "Hourly average")]
    [DataRow(TrendKind.Good, UiLanguage.German, 60, 1, "2026-11-13 12:02|Produktion: 1.234,50|Verbrauch: 2,50|Delta: +1,25", "Stundenmittel")]
    [DataRow(TrendKind.Good, UiLanguage.English, 60, 0, "2026-11-13 11:00|Hourly average|Production: 10.50|Consumption: 20.25|Delta: -3.00", "")]
    [DataRow(TrendKind.Good, UiLanguage.German, 60, 0, "2026-11-13 11:00|Stundenmittel|Produktion: 10,50|Verbrauch: 20,25|Delta: -3,00", "")]
    [DataRow(TrendKind.Good, UiLanguage.English, null, 1, "2026-11-13 11:02 UTC|Production: 1,234.50", "")]
    [DataRow(TrendKind.Figures, UiLanguage.English, 60, 1, "2026-11-13 12:02|Buildings: 3|Produced goods: 2|Goods with negative delta: 1", "Hourly average")]
    [DataRow(TrendKind.Figures, UiLanguage.German, 60, 1, "2026-11-13 12:02|Gebäude: 3|Produzierte Waren: 2|Waren mit negativem Delta: 1", "Stundenmittel")]
    public async Task TrendChartTooltipShowsTimeHourlyMarkAndValues(TrendKind kind, UiLanguage language, int? offsetMinutes, int pointIndex, string expectedTexts, string unexpectedText)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        if (offsetMinutes is { } offset)
        {
            host.Context.JSInterop.Setup<int>(UtcOffsetMinutes, _ => true).SetResult(offset);
        }
        else
        {
            host.Context.JSInterop.Setup<int>(UtcOffsetMinutes, _ => true).SetException(new JSException("no offset"));
        }

        var chart = RenderChart(host, language, kind, CreateRead(TooltipView(kind)), _asOf, 1);

        await chart.WaitForAssertionAsync(() => Assert.HasCount(9, chart.FindAll(PointSelector), "The chart should be drawn with three lines of three points"), PageTestHost.WaitBound);

        // Act
        await chart.FindAll(PointSelector)[pointIndex].TriggerEventAsync("onmouseover", new MouseEventArgs());

        // Assert
        var tooltip = chart.Find(".mud-charts-tooltip").TextContent;

        foreach (var expected in expectedTexts.Split('|'))
        {
            Assert.Contains(expected, tooltip, $"The tooltip should hold '{expected}', but holds '{tooltip}'");
        }

        if (unexpectedText.Length > 0)
        {
            Assert.DoesNotContain(unexpectedText, tooltip, $"The tooltip should not hold '{unexpectedText}'");
        }
    }

    /// <summary>
    /// A chart without a receive time asks the browser for no offset and shows its times in UTC.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task TrendChartWithoutAsOfShowsUtcTimes()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        host.Context.JSInterop.Setup<int>(UtcOffsetMinutes, _ => true).SetResult(60);

        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateRead(TooltipView(TrendKind.Good)), null, 1);

        await chart.WaitForAssertionAsync(() => Assert.HasCount(9, chart.FindAll(PointSelector), "The chart should be drawn"), PageTestHost.WaitBound);

        // Act
        await chart.FindAll(PointSelector)[1].TriggerEventAsync("onmouseover", new MouseEventArgs());

        // Assert
        Assert.Contains("2026-11-13 11:02 UTC", chart.Find(".mud-charts-tooltip").TextContent, "The time should be shown in UTC when there is no receive time to ask the offset at");
    }

    /// <summary>
    /// A chart of one point shows the tooltip of that point.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC9")]
    public async Task TrendChartSinglePointShowsTooltip()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        host.Context.JSInterop.Setup<int>(UtcOffsetMinutes, _ => true).SetResult(60);

        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateRead(TickView(1, 1)), _asOf, 1);

        await chart.WaitForAssertionAsync(() => Assert.IsNotEmpty(chart.FindAll(PointSelector), "The chart should be drawn"), PageTestHost.WaitBound);

        // Act
        await chart.FindAll(PointSelector)[0].TriggerEventAsync("onmouseover", new MouseEventArgs());

        // Assert
        Assert.Contains("Production: 1.50", chart.Find(".mud-charts-tooltip").TextContent, "The tooltip of the only point should show its values");
    }

    /// <summary>
    /// The chart's lines and legend carry the palette of the shown theme, in line order, and the chart sits in the element
    /// whose style animates the lines.
    /// </summary>
    /// <param name="kind">The kind of the chart</param>
    /// <param name="theme">The theme shown</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC10")]
    [TestCategory("AC2")]
    [DataRow(TrendKind.Good, UiTheme.Light)]
    [DataRow(TrendKind.Good, UiTheme.Dark)]
    [DataRow(TrendKind.Figures, UiTheme.Light)]
    [DataRow(TrendKind.Figures, UiTheme.Dark)]
    public async Task TrendChartCarriesThemePaletteAndAnimationClass(TrendKind kind, UiTheme theme)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        host.Theme = theme;

        // Act
        var chart = RenderChart(host, UiLanguage.English, kind, CreateRead(TickView(3, 3)), _asOf, 1);

        // Assert
        await chart.WaitForAssertionAsync(() => Assert.HasCount(1, chart.FindAll(ChartSelector), "The chart should be drawn"), PageTestHost.WaitBound);

        var expected = TrendPalette.For(kind, theme).ToList();

        Assert.AreSequenceEqual(expected, [.. chart.FindAll("path.mud-chart-line").Select(line => line.GetAttribute("stroke")!)], $"The lines should take the {theme} palette in line order");
        Assert.AreSequenceEqual(expected, LegendColours(chart.FindAll(".censio-chart-legend .censio-legend-marker")), $"The legend should take the {theme} palette in line order");
        Assert.HasCount(1, chart.FindAll(".censio-chart svg.mud-chart-line"), "The chart should sit in the element that animates its lines");
    }

    /// <summary>
    /// A heading with markup is shown as text, not as markup.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC11")]
    public async Task TrendChartMarkupInNamesIsText()
    {
        // Arrange
        const string heading = "<img src=x onerror=alert(1)> & <b>bold</b><script>alert(2)</script>";

        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        // Act
        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateRead(TickView(3, 3)), _asOf, 1, heading);

        // Assert
        await chart.WaitForAssertionAsync(() => Assert.HasCount(1, chart.FindAll(ChartSelector), "The chart should be drawn"), PageTestHost.WaitBound);

        Assert.AreEqual(heading, chart.Find("h2").TextContent.Trim(), "The heading should show its characters");
        Assert.IsEmpty(chart.FindAll("img, b, script, [onerror]"), "The chart should hold no element a name could bring in");
    }

    /// <summary>
    /// The labels of the axes hold only a number or an hour and minute: nothing else reaches the chart's raw markup.
    /// </summary>
    /// <param name="kind">The kind of the chart</param>
    /// <param name="language">The language shown</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC11")]
    [DataRow(TrendKind.Good, UiLanguage.English)]
    [DataRow(TrendKind.Good, UiLanguage.German)]
    [DataRow(TrendKind.Figures, UiLanguage.English)]
    [DataRow(TrendKind.Figures, UiLanguage.German)]
    public async Task TrendChartAxisLabelsHoldOnlyNumberAndTimeText(TrendKind kind, UiLanguage language)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var chart = RenderChart(host, language, kind, CreateRead(TooltipView(kind)), _asOf, 1, "<img src=x onerror=alert(1)>");

        // Act
        await chart.WaitForAssertionAsync(() => Assert.HasCount(1, chart.FindAll(ChartSelector), "The chart should be drawn"), PageTestHost.WaitBound);

        // Assert
        var valueLabels = chart.FindAll(".mud-charts-yaxis > *");
        var timeLabels = chart.FindAll(".mud-charts-xaxis > *");

        Assert.IsNotEmpty(valueLabels, "The value axis should have labels");
        Assert.IsNotEmpty(timeLabels, "The time axis should have labels");
        Assert.IsTrue(valueLabels.All(label => label.LocalName == "text" && NumberText().IsMatch(label.TextContent)), $"Each value label should be a number: {string.Join(" ", valueLabels.Select(label => label.OuterHtml))}");
        Assert.IsTrue(timeLabels.All(label => label.LocalName == "text" && TimeText().IsMatch(label.TextContent)), $"Each time label should be an hour and minute: {string.Join(" ", timeLabels.Select(label => label.OuterHtml))}");
    }

    /// <summary>
    /// On the game-time axis the tooltip shows the point's real time as on the real-time axis, the mark of an hourly point,
    /// then the game time as hours and minutes in the language shown, then the values.
    /// </summary>
    /// <param name="language">The language shown</param>
    /// <param name="pointIndex">The index of the hovered point</param>
    /// <param name="expectedLines">The lines the tooltip holds, joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    [DataRow(UiLanguage.English, 0, "2026-11-13 10:00 UTC|Hourly average|Game time 486:06|Production: 10.50|Consumption: 20.25|Delta: -3.00")]
    [DataRow(UiLanguage.English, 1, "2026-11-13 11:02 UTC|Game time 486:08|Production: 1,234.50|Consumption: 2.50|Delta: +1.25")]
    [DataRow(UiLanguage.German, 1, "2026-11-13 11:02 UTC|Spielzeit 486:08|Produktion: 1.234,50|Verbrauch: 2,50|Delta: +1,25")]
    public async Task TrendChartGameAxisTooltipShowsRealTimeThenGameTime(UiLanguage language, int pointIndex, string expectedLines)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var chart = RenderChart(host, language, TrendKind.Good, CreateRead(WithGameTimes(TooltipView(TrendKind.Good))), null, 1, axis: ChartAxis.GameTime);

        await chart.WaitForAssertionAsync(() => Assert.HasCount(9, chart.FindAll(PointSelector), "The chart should be drawn with three lines of three points"), PageTestHost.WaitBound);

        // Act
        await chart.FindAll(PointSelector)[pointIndex].TriggerEventAsync("onmouseover", new MouseEventArgs());

        // Assert
        var lines = chart.Find(".mud-charts-tooltip").QuerySelectorAll("text").Select(line => line.TextContent).ToList();

        Assert.AreSequenceEqual(expectedLines.Split('|'), lines, "The tooltip should name the real time, the hourly mark, the game time and the values, in this order");
    }

    /// <summary>
    /// The game-time axis writes no time label.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task TrendChartGameAxisLabelsCarryNoTime()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        // Act
        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateRead(WithGameTimes(TooltipView(TrendKind.Good))), _asOf, 1, axis: ChartAxis.GameTime);

        // Assert
        await chart.WaitForAssertionAsync(() => Assert.HasCount(1, chart.FindAll(ChartSelector), "The chart should be drawn"), PageTestHost.WaitBound);

        var timeAxes = chart.FindAll(".mud-charts-xaxis");

        Assert.HasCount(1, timeAxes, "The game-time axis element should exist");
        Assert.IsEmpty(chart.FindAll(".mud-charts-xaxis > *"), $"The game-time axis should carry no label and no guide line, but holds {timeAxes[0].InnerHtml}");
        Assert.IsNotEmpty(chart.FindAll(".mud-charts-gridlines-yaxis path"), "The value axis should keep its horizontal grid lines");
    }

    /// <summary>
    /// A change of the axis redraws the chart from the read it holds, without a new read or a new question to the browser:
    /// the labels change from times to none.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task TrendChartAxisChangeRedrawsSameRead()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        SetupOffsetFor(host, _asOf).SetResult(60);

        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateRead(WithGameTimes(TooltipView(TrendKind.Good))), _asOf, 1);

        await chart.WaitForAssertionAsync(() => Assert.Contains(label => TimeText().IsMatch(label.TextContent), chart.FindAll(".mud-charts-xaxis > *"), "The real-time axis should carry time labels"), PageTestHost.WaitBound);

        var asked = host.Context.JSInterop.Invocations.Count(invocation => invocation.Identifier == UtcOffsetMinutes);

        // Act
        chart.Render(parameters => parameters.Add(component => component.Axis, ChartAxis.GameTime));

        // Assert
        await chart.WaitForAssertionAsync(() =>
                                          {
                                              Assert.HasCount(1, chart.FindAll(".mud-charts-xaxis"), "The game-time axis element should still exist");
                                              Assert.IsEmpty(chart.FindAll(".mud-charts-xaxis > *"), "The game-time axis should carry no time label");
                                          },
                                          PageTestHost.WaitBound);

        Assert.HasCount(1, chart.FindAll(ChartSelector), "The chart should stay drawn from the same read");
        Assert.AreEqual(asked, host.Context.JSInterop.Invocations.Count(invocation => invocation.Identifier == UtcOffsetMinutes), "The browser should not be asked again for an axis change");
    }

    /// <summary>
    /// A switch to the game-time axis while a newer read waits for the browser's offset shows the loading text when the
    /// drawn read has no point on that axis, and draws the newer read on it once the offset arrives.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task TrendChartAxisSwitchWithoutDrawnPointsWaitsForNewRead()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        SetupOffsetFor(host, _asOf).SetResult(60);

        var pending = SetupOffsetFor(host, _laterAsOf);
        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateUnplacedRead(), _asOf, 1);

        await chart.WaitForAssertionAsync(() => Assert.HasCount(6, chart.FindAll(PointSelector), "The first read should be drawn with three lines of two points"), PageTestHost.WaitBound);

        TrendPoint[] placed = [GamePoint(72_000_000, 0, 1), GamePoint(72_120_000, 2, 2), GamePoint(72_240_000, 4, 3)];

        chart.Render(parameters => parameters.Add(component => component.Read, CreateRead(TrendSeriesBuilderTests.GameView(placed)))
                                             .Add(component => component.AsOf, _laterAsOf)
                                             .Add(component => component.ReadNumber, 2));

        // Act
        chart.Render(parameters => parameters.Add(component => component.Axis, ChartAxis.GameTime));

        var loadingWhileAsking = chart.FindAll("p.censio-chart-loading").Select(paragraph => paragraph.TextContent.Trim()).ToList();

        pending.SetResult(60);

        // Assert
        Assert.AreSequenceEqual([UiTexts.For(UiLanguage.English).Loading], loadingWhileAsking, "The chart should show the loading text while it waits for the newer read's offset");
        await chart.WaitForAssertionAsync(() => Assert.HasCount(9, chart.FindAll(PointSelector), "The newer read should be drawn once the browser answered"), PageTestHost.WaitBound);
        Assert.IsEmpty(chart.FindAll(".mud-charts-xaxis > *"), "The newer read should be drawn on the game-time axis, which carries no time label");
    }

    /// <summary>
    /// A switch to the game-time axis while a read without a point on that axis waits for the browser's offset shows that
    /// the period holds no value, also once the offset arrives, and raises no exception.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC2")]
    public async Task TrendChartAxisSwitchWhileAskingShowsNoValues()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        // Act
        var chart = await SwitchToGameAxisWhileAskingAsync(host);

        // Assert
        Assert.IsFalse(host.Context.Renderer.UnhandledException.IsCompleted, "The answer of the browser should raise no exception in the chart");
        Assert.AreSequenceEqual([UiTexts.For(UiLanguage.English).ChartNoValues], [.. chart.FindAll("p").Select(paragraph => paragraph.TextContent.Trim())], "The chart should show only that the period holds no value");
    }

    /// <summary>
    /// A switch back to the real-time axis, after the offset arrived on the game-time axis for a read without a point
    /// there, draws the read again.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC3")]
    public async Task TrendChartAxisSwitchBackDrawsReadAgain()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var chart = await SwitchToGameAxisWhileAskingAsync(host);

        Assert.IsFalse(host.Context.Renderer.UnhandledException.IsCompleted, "The answer of the browser should raise no exception in the chart");

        // Act
        chart.Render(parameters => parameters.Add(component => component.Axis, ChartAxis.RealTime));

        // Assert
        await chart.WaitForAssertionAsync(() => Assert.HasCount(6, chart.FindAll(PointSelector), "The read should be drawn again with three lines of two points"), PageTestHost.WaitBound);
    }

    /// <summary>
    /// Over a week of hourly points the labels carry the date and the step is a day, not three hours.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    public async Task TrendChartWeekSpanShowsDateLabels()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var view = new TrendView
                   {
                       Points = [
                                    .. Enumerable.Range(0, 169).Select(index => new TrendPoint
                                                                                {
                                                                                    Time = _start.AddHours(index),
                                                                                    IsHourly = true,
                                                                                    Values = [index + 1.5, 2, 3]
                                                                                })
                                ],
                       TotalCount = 169
                   };

        // Act
        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateRead(view), null, 1);

        // Assert
        await chart.WaitForAssertionAsync(() => Assert.HasCount(1, chart.FindAll(ChartSelector), "The chart should be drawn"), PageTestHost.WaitBound);

        var labels = chart.FindAll(".mud-charts-xaxis > *").Select(label => label.TextContent).ToList();

        Assert.IsNotEmpty(labels, "The time axis should have labels");
        Assert.IsLessThanOrEqualTo(9, labels.Count, "A step of a day should give at most nine labels over the week");
        Assert.IsTrue(labels.All(label => DateTimeText().IsMatch(label)), $"Each label should be a date and a time, but the labels are '{string.Join("', '", labels)}'");
    }

    /// <summary>
    /// On an open chart on the game-time axis, a tick that arrives after a jump back is drawn at the right end, and its
    /// tooltip names it.
    /// </summary>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC1")]
    public async Task TrendChartGameAxisNewTickAfterJumpBackIsRightmost()
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        TrendPoint[] first = [GamePoint(1_800_000_000, 0, 1), GamePoint(72_000_000, 2, 2)];
        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateRead(TrendSeriesBuilderTests.GameView(first)), null, 1, axis: ChartAxis.GameTime);

        await chart.WaitForAssertionAsync(() => Assert.HasCount(6, chart.FindAll(PointSelector), "The first read should be drawn"), PageTestHost.WaitBound);

        chart.Render(parameters => parameters.Add(component => component.Read, CreateRead(TrendSeriesBuilderTests.GameView([.. first, GamePoint(72_120_000, 4, 3)])))
                                             .Add(component => component.ReadNumber, 2));

        await chart.WaitForAssertionAsync(() => Assert.HasCount(9, chart.FindAll(PointSelector), "The new tick should be drawn"), PageTestHost.WaitBound);

        // Act
        await chart.FindAll(PointSelector).MaxBy(PlaceAcross)!.TriggerEventAsync("onmouseover", new MouseEventArgs());

        // Assert
        var tooltip = chart.Find(".mud-charts-tooltip").TextContent;

        Assert.Contains("Production: 3.00", tooltip, $"The rightmost point should be the tick received last, but the tooltip holds '{tooltip}'");
    }

    /// <summary>
    /// The tooltip of a point names that point, also when a point of another section has the same game time; of two points
    /// at the same place it names the first.
    /// </summary>
    /// <param name="pointIndex">The index of the hovered point of the first line, in the order received</param>
    /// <param name="expectedLines">The lines the tooltip holds, joined by <c>|</c></param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(1, "2026-11-13 11:02 UTC|Game time 11:00|Production: 2.00|Consumption: 2.00|Delta: +2.00")]
    [DataRow(3, "2026-11-13 11:06 UTC|Game time 11:00|Production: 4.00|Consumption: 4.00|Delta: +4.00")]
    [DataRow(4, "2026-11-13 11:06 UTC|Game time 11:00|Production: 4.00|Consumption: 4.00|Delta: +4.00")]
    public async Task TrendChartGameAxisTooltipNamesPointOfItsSection(int pointIndex, string expectedLines)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        var view = TrendSeriesBuilderTests.GameView(GamePoint(39_000_000, 0, 1),
                                                    GamePoint(39_600_000, 2, 2),
                                                    GamePoint(39_720_000, 4, 3),
                                                    GamePoint(39_600_000, 6, 4),
                                                    GamePoint(39_600_000, 8, 5),
                                                    GamePoint(39_660_000, 10, 6));
        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateRead(view), null, 1, axis: ChartAxis.GameTime);

        await chart.WaitForAssertionAsync(() => Assert.HasCount(18, chart.FindAll(PointSelector), "The chart should be drawn with three lines of six points"), PageTestHost.WaitBound);

        // Act
        await chart.FindAll(PointSelector)[pointIndex].TriggerEventAsync("onmouseover", new MouseEventArgs());

        // Assert
        var lines = chart.Find(".mud-charts-tooltip").QuerySelectorAll("text").Select(line => line.TextContent).ToList();

        Assert.AreSequenceEqual(expectedLines.Split('|'), lines, "The tooltip should name the hovered point's own real time, game time and values");
    }

    /// <summary>
    /// A full chart of game times that alternate between the ends of the accepted range is drawn, each point after the one
    /// received before it.
    /// </summary>
    /// <param name="first">The game time of the first tick</param>
    /// <param name="second">The game time of the second tick</param>
    /// <returns>A task that represents the asynchronous test</returns>
    [TestMethod]
    [TestCategory("AC8")]
    [DataRow(-62_135_596_800_000L, 253_402_300_799_999L)]
    [DataRow(253_402_300_799_999L, -62_135_596_800_000L)]
    public async Task TrendChartGameAxisAlternatingExtremesIsDrawn(long first, long second)
    {
        // Arrange
        await using var host = await PageTestHost.CreateAsync(TestContext.CancellationToken);

        const int count = 2_880;
        var view = TrendSeriesBuilderTests.GameView([.. Enumerable.Range(0, count).Select(index => GamePoint(index % 2 == 0 ? first : second, 2 * index, 1))]);

        // Act
        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateRead(view), null, 1, axis: ChartAxis.GameTime);

        // Assert
        await chart.WaitForAssertionAsync(() => Assert.HasCount(1, chart.FindAll(ChartSelector), "The chart should be drawn"), PageTestHost.WaitBound);

        var places = chart.FindAll(PointSelector).Take(count).Select(PlaceAcross).ToList();

        Assert.HasCount(count, places, "Every point of the first line should be drawn");
        Assert.IsTrue(places.Zip(places.Skip(1)).All(pair => pair.First < pair.Second), "Each point should lie to the right of the one received before it");
    }

    /// <summary>
    /// Gives the background colours of legend markers, in their order.
    /// </summary>
    /// <param name="markers">The markers</param>
    /// <returns>The colours</returns>
    internal static List<string> LegendColours(IEnumerable<IElement> markers)
    {
        return [.. markers.Select(marker => MarkerColor().Match(marker.GetAttribute("style") ?? string.Empty).Groups[1].Value.Trim())];
    }

    /// <summary>
    /// Gives the names a legend shows, in their order.
    /// </summary>
    /// <param name="legend">The legend</param>
    /// <returns>The names</returns>
    internal static List<string> LegendNames(IElement legend)
    {
        return [.. legend.QuerySelectorAll(".censio-legend-item").Select(item => item.TextContent.Trim())];
    }

    /// <summary>
    /// Gives the horizontal place of a hover point of the drawn chart.
    /// </summary>
    /// <param name="point">The hover point</param>
    /// <returns>The place</returns>
    private static double PlaceAcross(IElement point)
    {
        return double.Parse(point.GetAttribute("cx")!, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Creates a tick with a game time and the same value on every line.
    /// </summary>
    /// <param name="gameTime">The game time</param>
    /// <param name="minutes">The receive time in minutes after the first point of the charts</param>
    /// <param name="value">The value</param>
    /// <returns>The point</returns>
    private static TrendPoint GamePoint(long gameTime, int minutes, double value)
    {
        return new TrendPoint
               {
                   Time = _start.AddMinutes(minutes),
                   IsHourly = false,
                   Values = [value, value, value],
                   GameTime = gameTime
               };
    }

    /// <summary>
    /// Gives a view the game times of a view of ticks: the largest of an hourly point and the tick's own, 2 minutes of game
    /// time apart.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The view with game times</returns>
    private static TrendView WithGameTimes(TrendView view)
    {
        return new TrendView
               {
                   Points = [
                                .. view.Points.Select((point, index) => new TrendPoint
                                                                        {
                                                                            Time = point.Time,
                                                                            IsHourly = point.IsHourly,
                                                                            Values = point.Values,
                                                                            GameTime = 1_750_000_000 + (index * 120_000),
                                                                            FirstGameTime = point.IsHourly ? 1_740_000_000 : null
                                                                        })
                            ],
                   TotalCount = view.TotalCount
               };
    }

    /// <summary>
    /// Creates a read of two ticks whose game time has no place on the game-time axis.
    /// </summary>
    /// <returns>The read</returns>
    private static TrendRead CreateUnplacedRead()
    {
        return CreateRead(TrendSeriesBuilderTests.GameView(GamePoint(long.MaxValue, 0, 1), GamePoint(long.MaxValue, 2, 2)));
    }

    /// <summary>
    /// Sets up the answer of the browser for the offset at an instant; the answer is outstanding until it is given.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="instant">The instant the browser is asked about</param>
    /// <returns>The handler of the answer</returns>
    private static JSRuntimeInvocationHandler<int> SetupOffsetFor(PageTestHost host, DateTimeOffset instant)
    {
        var asked = instant.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

        return host.Context.JSInterop.Setup<int>(UtcOffsetMinutes, invocation => invocation.Arguments.Count == 1 && string.Equals(invocation.Arguments[0]?.ToString(), asked, StringComparison.Ordinal));
    }

    /// <summary>
    /// Creates a successful read of a view.
    /// </summary>
    /// <param name="view">The view</param>
    /// <returns>The read</returns>
    private static TrendRead CreateRead(TrendView view)
    {
        return new TrendRead
               {
                   View = view,
                   IsFailed = false
               };
    }

    /// <summary>
    /// Creates a view of ticks two minutes apart, with values that differ by point and line.
    /// </summary>
    /// <param name="count">The number of points</param>
    /// <param name="totalCount">The number of points the range holds</param>
    /// <returns>The view</returns>
    private static TrendView TickView(int count, int totalCount)
    {
        return new TrendView
               {
                   Points = [
                                .. Enumerable.Range(0, count).Select(index => new TrendPoint
                                                                              {
                                                                                  Time = _start.AddMinutes(2 * index),
                                                                                  IsHourly = false,
                                                                                  Values = [index + 1.5, index + 2.5, index - 1.0]
                                                                              })
                            ],
                   TotalCount = totalCount
               };
    }

    /// <summary>
    /// Creates a view of an hourly point and two ticks that follow it without a gap, with values of different size.
    /// </summary>
    /// <param name="kind">The kind of the chart</param>
    /// <returns>The view</returns>
    private static TrendView TooltipView(TrendKind kind)
    {
        double[][] good = [[10.5, 20.25, -3], [1234.5, 2.5, 1.25], [1.5, 1.5, 0]];
        double[][] figures = [[10, 5, 2], [3, 2, 1], [4, 3, 0]];
        var values = kind == TrendKind.Good ? good : figures;

        return new TrendView
               {
                   Points = [
                                new TrendPoint
                                {
                                    Time = _start.AddHours(-1),
                                    IsHourly = true,
                                    Values = [.. values[0].Select(value => (double?)value)]
                                },
                                new TrendPoint
                                {
                                    Time = _start.AddMinutes(2),
                                    IsHourly = false,
                                    Values = [.. values[1].Select(value => (double?)value)]
                                },
                                new TrendPoint
                                {
                                    Time = _start.AddMinutes(4),
                                    IsHourly = false,
                                    Values = [.. values[2].Select(value => (double?)value)]
                                }
                            ],
                   TotalCount = 3
               };
    }

    /// <summary>
    /// Renders a chart.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="language">The language shown</param>
    /// <param name="kind">The kind of the chart</param>
    /// <param name="read">The read the chart shows</param>
    /// <param name="asOf">The receive time of the latest tick</param>
    /// <param name="readNumber">The number of the read</param>
    /// <param name="heading">The heading of the chart</param>
    /// <param name="axis">The time axis</param>
    /// <returns>The rendered chart</returns>
    private static IRenderedComponent<TrendChart> RenderChart(PageTestHost host, UiLanguage language, TrendKind kind, TrendRead? read, DateTimeOffset? asOf, int readNumber, string heading = Heading, ChartAxis axis = ChartAxis.RealTime)
    {
        return host.Render<TrendChart>(language,
                                       parameters => parameters.Add(component => component.Heading, heading)
                                                               .Add(component => component.Kind, kind)
                                                               .Add(component => component.Read, read)
                                                               .Add(component => component.AsOf, asOf)
                                                               .Add(component => component.ReadNumber, readNumber)
                                                               .Add(component => component.Axis, axis));
    }

    /// <summary>
    /// Gets the expression of the background color of a legend marker.
    /// </summary>
    /// <returns>The expression</returns>
    [GeneratedRegex("background-color:\\s*([^;]+)")]
    private static partial Regex MarkerColor();

    /// <summary>
    /// Gets the expression of a value label: a signed number.
    /// </summary>
    /// <returns>The expression</returns>
    [GeneratedRegex("^[0-9.,+\\-–]+$")]
    private static partial Regex NumberText();

    /// <summary>
    /// Gets the expression of a time label with a date: month, day, hour and minute.
    /// </summary>
    /// <returns>The expression</returns>
    [GeneratedRegex("^[0-9]{2}-[0-9]{2} [0-9]{2}:[0-9]{2}$")]
    private static partial Regex DateTimeText();

    /// <summary>
    /// Gets the expression of a time label: an hour and a minute.
    /// </summary>
    /// <returns>The expression</returns>
    [GeneratedRegex("^[0-9]{2}:[0-9]{2}$")]
    private static partial Regex TimeText();

    /// <summary>
    /// Renders a chart of a read without a place on the game-time axis, switches to that axis while the browser's offset
    /// is outstanding, answers, and waits for what the answer brings about.
    /// </summary>
    /// <param name="host">The host</param>
    /// <returns>The rendered chart</returns>
    private async Task<IRenderedComponent<TrendChart>> SwitchToGameAxisWhileAskingAsync(PageTestHost host)
    {
        var pending = SetupOffsetFor(host, _asOf);
        var chart = RenderChart(host, UiLanguage.English, TrendKind.Good, CreateUnplacedRead(), _asOf, 1);

        chart.Render(parameters => parameters.Add(component => component.Axis, ChartAxis.GameTime));
        pending.SetResult(60);

        await Task.Delay(NegativeWaitMilliseconds, TestContext.CancellationToken);

        return chart;
    }

    #endregion // Methods
}