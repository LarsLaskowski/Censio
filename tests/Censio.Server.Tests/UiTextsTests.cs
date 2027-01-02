namespace Censio.Server.Tests;

/// <summary>
/// Tests for <see cref="UiTexts" />.
/// </summary>
[TestClass]
public sealed class UiTextsTests
{
    #region Methods

    /// <summary>
    /// Every text of the frame is exactly the one of the spec's table, in both languages.
    /// </summary>
    /// <param name="language">The language</param>
    /// <param name="textName">The name of the text property</param>
    /// <param name="expected">The text of the spec's table</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, nameof(UiTexts.NavigationButton), "Open or close the navigation")]
    [DataRow(UiLanguage.German, nameof(UiTexts.NavigationButton), "Navigation öffnen oder schließen")]
    [DataRow(UiLanguage.English, nameof(UiTexts.HomeEntry), "Home")]
    [DataRow(UiLanguage.German, nameof(UiTexts.HomeEntry), "Startseite")]
    [DataRow(UiLanguage.English, nameof(UiTexts.ProfileSwitch), "Profile")]
    [DataRow(UiLanguage.German, nameof(UiTexts.ProfileSwitch), "Profil")]
    [DataRow(UiLanguage.English, nameof(UiTexts.SwitchToDarkTheme), "Switch to the dark theme")]
    [DataRow(UiLanguage.German, nameof(UiTexts.SwitchToDarkTheme), "Zum dunklen Design wechseln")]
    [DataRow(UiLanguage.English, nameof(UiTexts.SwitchToLightTheme), "Switch to the light theme")]
    [DataRow(UiLanguage.German, nameof(UiTexts.SwitchToLightTheme), "Zum hellen Design wechseln")]
    [DataRow(UiLanguage.English, nameof(UiTexts.LanguageSwitch), "Language")]
    [DataRow(UiLanguage.German, nameof(UiTexts.LanguageSwitch), "Sprache")]
    public void UiTextsForLanguageReturnsSpecTexts(UiLanguage language, string textName, string expected)
    {
        // Act
        var texts = UiTexts.For(language);

        // Assert
        Assert.AreEqual(expected, ReadText(texts, textName), $"The text {textName} in {language} should be the one of the spec");
    }

    /// <summary>
    /// The language options carry the name of each language in that language, whatever language is shown.
    /// </summary>
    /// <param name="language">The language of the option</param>
    /// <param name="expected">The name of the spec's table</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(UiLanguage.English, "English")]
    [DataRow(UiLanguage.German, "Deutsch")]
    public void UiTextsLanguageNameReturnsSpecName(UiLanguage language, string expected)
    {
        // Act
        var name = UiTexts.LanguageName(language);

        // Assert
        Assert.AreEqual(expected, name, $"The option of {language} should read {expected}");
    }

    /// <summary>
    /// Every text the data pages, their banner and the profile switch add exists in English and German, each exactly the
    /// one of the spec and the plan's layout.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC10")]
    [TestCategory("AC15")]
    [TestCategory("AC13")]
    [TestCategory("AC1")]
    [DataRow(nameof(UiTexts.RegionsEntry), "Regions", "Regionen")]
    [DataRow(nameof(UiTexts.MoreProfilesFormat), "{0} more profiles", "{0} weitere Profile")]
    [DataRow(nameof(UiTexts.UnnamedIsland), "Unnamed island", "Unbenannte Insel")]
    [DataRow(nameof(UiTexts.UnnamedProfile), "Unnamed profile", "Unbenanntes Profil")]
    [DataRow(nameof(UiTexts.GoodFallbackFormat), "Good {0}", "Ware {0}")]
    [DataRow(nameof(UiTexts.ColumnRegion), "Region", "Region")]
    [DataRow(nameof(UiTexts.ColumnIslands), "Islands", "Inseln")]
    [DataRow(nameof(UiTexts.ColumnBuildings), "Buildings", "Gebäude")]
    [DataRow(nameof(UiTexts.ColumnProducedGoods), "Produced goods", "Produzierte Waren")]
    [DataRow(nameof(UiTexts.ColumnGoodsInDeficit), "Goods in deficit", "Waren im Defizit")]
    [DataRow(nameof(UiTexts.ColumnIsland), "Island", "Insel")]
    [DataRow(nameof(UiTexts.ColumnGood), "Good", "Ware")]
    [DataRow(nameof(UiTexts.ColumnProduction), "Production", "Produktion")]
    [DataRow(nameof(UiTexts.ColumnConsumption), "Consumption", "Verbrauch")]
    [DataRow(nameof(UiTexts.ColumnDelta), "Delta", "Delta")]
    [DataRow(nameof(UiTexts.ColumnProductivity), "Productivity", "Produktivität")]
    [DataRow(nameof(UiTexts.AllRegions), "All regions", "Alle Regionen")]
    [DataRow(nameof(UiTexts.NoData), "No data yet. The pages fill once the Companion sends data.", "Noch keine Daten. Die Seiten füllen sich, sobald der Companion Daten sendet.")]
    [DataRow(nameof(UiTexts.NoIslandValues), "No values for this island in the latest tick.", "Keine Werte für diese Insel im letzten Tick.")]
    [DataRow(nameof(UiTexts.NotFound), "Not found.", "Nicht gefunden.")]
    [DataRow(nameof(UiTexts.Loading), "Loading…", "Wird geladen…")]
    [DataRow(nameof(UiTexts.ReadFailed), "The data cannot be read right now. Reload the page to try again.", "Die Daten können gerade nicht gelesen werden. Laden Sie die Seite neu, um es erneut zu versuchen.")]
    [DataRow(nameof(UiTexts.ShowingGoodsFormat), "Showing {0} of {1} goods.", "{0} von {1} Waren angezeigt.")]
    [DataRow(nameof(UiTexts.AsOfFormat), "As of {0}", "Stand: {0}")]
    [DataRow(nameof(UiTexts.CompanionNotConnected), "The Companion is not connected.", "Der Companion ist nicht verbunden.")]
    [DataRow(nameof(UiTexts.GameNotRunning), "The game is not running.", "Das Spiel läuft nicht.")]
    [DataRow(nameof(UiTexts.StatisticsUnreadable), "The Companion cannot read the game's statistics.", "Der Companion kann die Statistik des Spiels nicht lesen.")]
    [DataRow(nameof(UiTexts.ColumnTrend), "Trend", "Trend")]
    [DataRow(nameof(UiTexts.TrendColumnTooltip), "Last 4 hours up to the latest tick", "Letzte 4 Stunden bis zum letzten Tick")]
    [DataRow(nameof(UiTexts.TrendRising), "Rising", "Steigend")]
    [DataRow(nameof(UiTexts.TrendFalling), "Falling", "Fallend")]
    [DataRow(nameof(UiTexts.TrendStable), "Stable", "Gleichbleibend")]
    [DataRow(nameof(UiTexts.TrendsReadFailed), "The trends cannot be read right now. Reload the page to try again.", "Die Trends können gerade nicht gelesen werden. Laden Sie die Seite neu, um es erneut zu versuchen.")]
    [DataRow(nameof(UiTexts.ResetFilters), "Reset filters", "Filter zurücksetzen")]
    [DataRow(nameof(UiTexts.RemoveFilterFormat), "Remove {0}", "{0} entfernen")]
    [DataRow(nameof(UiTexts.NoRouteMatches), "No trade route matches the filters.", "Keine Handelsroute passt zu den Filtern.")]
    [DataRow(nameof(UiTexts.ShowingOptionsFormat), "Showing {0} of {1}.", "{0} von {1} angezeigt.")]
    [DataRow(nameof(UiTexts.NoOptionMatches), "No matches.", "Keine Treffer.")]
    [DataRow(nameof(UiTexts.FilteredFigureFormat), "{0} of {1}", "{0} von {1}")]
    [DataRow(nameof(UiTexts.FilteredRoutesFormat), "{0} of {1} trade routes", "{0} von {1} Handelsrouten")]
    [DataRow(nameof(UiTexts.FilteredRoutesOneFormat), "{0} of {1} trade route", "{0} von {1} Handelsroute")]
    [DataRow(nameof(UiTexts.FilteredSummaryFormat), "{0} of {1} trade routes, {2} with problems or lost ships.", "{0} von {1} Handelsrouten, {2} mit Problemen oder verlorenen Schiffen.")]
    [DataRow(nameof(UiTexts.FilteredSummaryOneFormat), "{0} of {1} trade route, {2} with problems or lost ships.", "{0} von {1} Handelsroute, {2} mit Problemen oder verlorenen Schiffen.")]
    [DataRow(nameof(UiTexts.CoveredByTradeRoute), "Covered by trade route", "Durch Handelsroute gedeckt")]
    [DataRow(nameof(UiTexts.SufficientAtFullProduction), "Sufficient at full production", "Bei voller Produktion ausreichend")]
    [DataRow(nameof(UiTexts.LineNegativeDelta), "Goods with negative delta", "Waren mit negativem Delta")]
    public void UiTextsEveryPageTextHasBothLanguages(string textName, string english, string german)
    {
        // Act
        var texts = $"{ReadText(UiTexts.For(UiLanguage.English), textName)}|{ReadText(UiTexts.For(UiLanguage.German), textName)}";

        // Assert
        Assert.AreEqual($"{english}|{german}", texts, $"The text {textName} should exist in English and German as the spec gives it");
    }

    /// <summary>
    /// Every text of the island pages' trade routes column, deliveries and section exists in English and German, each
    /// exactly the one of the spec.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC14")]
    [TestCategory("AC1")]
    [DataRow(nameof(UiTexts.ColumnTradeRoutes), "Trade routes", "Handelsrouten")]
    [DataRow(nameof(UiTexts.ColumnDeliveredBy), "Delivered by", "Geliefert von")]
    [DataRow(nameof(UiTexts.ColumnDeliveredTo), "Delivered to", "Geliefert an")]
    [DataRow(nameof(UiTexts.NoDeliveringRoute), "No route", "Keine Route")]
    [DataRow(nameof(UiTexts.DeliverySourcesPrefix), "from", "von")]
    [DataRow(nameof(UiTexts.DeliveryDestinationsPrefix), "to", "nach")]
    [DataRow(nameof(UiTexts.MoreRoutesFormat), "and {0} more", "und {0} weitere")]
    [DataRow(nameof(UiTexts.NoIslandTradeRoutes), "No trade route stops at this island.", "Keine Handelsroute hält auf dieser Insel.")]
    public void UiTextsTradeRouteLinksInBothLanguages(string textName, string english, string german)
    {
        // Arrange
        UiLanguage[] languages = [UiLanguage.English, UiLanguage.German];

        // Act
        string[] shown = [.. languages.Select(language => $"{ReadText(UiTexts.For(language), textName)}")];

        // Assert
        Assert.AreSequenceEqual(PageTestHost.Expect(english, german), shown, $"The text {textName} should exist in both languages as the spec gives it");
    }

    /// <summary>
    /// Every text of the deletion exists in English and German, each exactly the one of spec AC9 and E9.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC9")]
    [DataRow(nameof(UiTexts.DeleteHistory), "Delete history", "Verlauf löschen")]
    [DataRow(nameof(UiTexts.DeleteHistoryTitle), "Delete history?", "Verlauf löschen?")]
    [DataRow(nameof(UiTexts.DeleteHistoryTextFormat), "All data of the profile {0} is removed from the server: its regions, islands, goods, trade routes and history. This cannot be undone.", "Alle Daten des Profils {0} werden vom Server entfernt: seine Regionen, Inseln, Waren, Handelsrouten und sein Verlauf. Das lässt sich nicht rückgängig machen.")]
    [DataRow(nameof(UiTexts.DeleteHistoryConfirm), "Delete", "Löschen")]
    [DataRow(nameof(UiTexts.DeleteHistoryCancel), "Cancel", "Abbrechen")]
    [DataRow(nameof(UiTexts.DeleteHistoryFailed), "The history could not be deleted.", "Der Verlauf konnte nicht gelöscht werden.")]
    [DataRow(nameof(UiTexts.DeleteHistoryHostRefused), "Deleting needs this page opened by IP address or as localhost, or by a host name the setting AllowedHosts lists.", "Löschen setzt voraus, dass diese Seite über die IP-Adresse oder localhost geöffnet wurde, oder über einen Hostnamen, den die Einstellung AllowedHosts nennt.")]
    public void UiTextsForDeletionTextsMatchSpec(string textName, string english, string german)
    {
        // Act
        var texts = $"{ReadText(UiTexts.For(UiLanguage.English), textName)}|{ReadText(UiTexts.For(UiLanguage.German), textName)}";

        // Assert
        Assert.AreEqual($"{english}|{german}", texts, $"The text {textName} should exist in English and German as spec AC9 and E9 give it");
    }

    /// <summary>
    /// Every fixed text of the trade-routes page and its navigation entry exists in English and German, each exactly the
    /// one of the spec and the plan's layout.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC5")]
    [TestCategory("AC3")]
    [DataRow(nameof(UiTexts.TradeRoutesEntry), "Trade routes", "Handelsrouten")]
    [DataRow(nameof(UiTexts.ColumnRoute), "Route", "Route")]
    [DataRow(nameof(UiTexts.ColumnFolder), "Folder", "Ordner")]
    [DataRow(nameof(UiTexts.ColumnShips), "Ships", "Schiffe")]
    [DataRow(nameof(UiTexts.ColumnLostShips), "Lost ships", "Verlorene Schiffe")]
    [DataRow(nameof(UiTexts.ColumnMajorProblems), "Major problems", "Große Probleme")]
    [DataRow(nameof(UiTexts.ColumnMinorProblems), "Minor problems", "Kleine Probleme")]
    [DataRow(nameof(UiTexts.ColumnStations), "Stations", "Stationen")]
    [DataRow(nameof(UiTexts.UnnamedRoute), "Unnamed route", "Unbenannte Route")]
    [DataRow(nameof(UiTexts.NoTradeRoutes), "No trade routes received yet.", "Noch keine Handelsrouten empfangen.")]
    [DataRow(nameof(UiTexts.EmptyTradeRoutes), "No trade routes in the latest data.", "Keine Handelsrouten in den letzten Daten.")]
    [DataRow(nameof(UiTexts.TradeRoutesFigureLabel), "Trade routes", "Handelsrouten")]
    [DataRow(nameof(UiTexts.TradeRoutesFigureOneLabel), "Trade route", "Handelsroute")]
    [DataRow(nameof(UiTexts.TradeRoutesProblemsFigureLabel), "with problems or lost ships", "mit Problemen oder verlorenen Schiffen")]
    public void UiTextsTradeRoutesTextsMatchSpec(string textName, string english, string german)
    {
        // Act
        var shownInEnglish = ReadText(UiTexts.For(UiLanguage.English), textName);
        var shownInGerman = ReadText(UiTexts.For(UiLanguage.German), textName);

        // Assert
        Assert.AreEqual(english, shownInEnglish, $"The trade-routes text {textName} should read as the spec gives it in English");
        Assert.AreEqual(german, shownInGerman, $"The trade-routes text {textName} should read as the spec gives it in German");
    }

    /// <summary>
    /// Every fixed text of the goods balance and its link on the island list exists in English and German, each exactly the
    /// one of the spec and the plan.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(nameof(UiTexts.GoodsBalance), "Goods balance", "Warenbilanz")]
    [DataRow(nameof(UiTexts.ColumnStatus), "Status", "Status")]
    [DataRow(nameof(UiTexts.ColumnIslandsInDeficit), "Islands in deficit", "Inseln im Defizit")]
    [DataRow(nameof(UiTexts.ColumnIslandsInSurplus), "Islands in surplus", "Inseln im Überschuss")]
    [DataRow(nameof(UiTexts.StatusDeficit), "Deficit", "Defizit")]
    [DataRow(nameof(UiTexts.StatusCoverable), "Coverable", "Ausgleichbar")]
    [DataRow(nameof(UiTexts.StatusSurplus), "Surplus", "Überschuss")]
    [DataRow(nameof(UiTexts.NoRegionValues), "No values for this region in the latest tick.", "Keine Werte für diese Region im letzten Tick.")]
    [DataRow(nameof(UiTexts.NoBalance), "No deficits or surpluses in this region.", "Keine Defizite oder Überschüsse in dieser Region.")]
    [DataRow(nameof(UiTexts.MoreIslandsFormat), "+{0} more", "+{0} weitere")]
    public void UiTextsBalanceTextsMatchSpec(string textName, string english, string german)
    {
        // Act
        var shownInEnglish = ReadText(UiTexts.For(UiLanguage.English), textName);
        var shownInGerman = ReadText(UiTexts.For(UiLanguage.German), textName);

        // Assert
        Assert.AreEqual(english, shownInEnglish, $"The goods-balance text {textName} should read as the spec gives it in English");
        Assert.AreEqual(german, shownInGerman, $"The goods-balance text {textName} should read as the spec gives it in German");
    }

    /// <summary>
    /// Every text of the region page filters exists in English and German, each exactly the one of the spec.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC14")]
    [DataRow(nameof(UiTexts.NoFilteredGood), "No good matches the filters.", "Keine Ware passt zu den Filtern.")]
    [DataRow(nameof(UiTexts.NoFilteredRow), "No row matches the filters.", "Keine Zeile passt zu den Filtern.")]
    [DataRow(nameof(UiTexts.FilteredGoodsFormat), "{0} of {1} goods", "{0} von {1} Waren")]
    [DataRow(nameof(UiTexts.FilteredGoodsOneFormat), "{0} of {1} good", "{0} von {1} Ware")]
    [DataRow(nameof(UiTexts.FilteredRowsFormat), "{0} of {1} rows", "{0} von {1} Zeilen")]
    [DataRow(nameof(UiTexts.FilteredRowsOneFormat), "{0} of {1} row", "{0} von {1} Zeile")]
    [DataRow(nameof(UiTexts.ColumnStatus), "Status", "Status")]
    [DataRow(nameof(UiTexts.GoodsEntry), "Goods", "Waren")]
    [DataRow(nameof(UiTexts.ColumnIslands), "Islands", "Inseln")]
    [DataRow(nameof(UiTexts.ResetFilters), "Reset filters", "Filter zurücksetzen")]
    public void UiTextsRegionFilterTextsMatchSpec(string textName, string english, string german)
    {
        // Act
        var shownInEnglish = ReadText(UiTexts.For(UiLanguage.English), textName);
        var shownInGerman = ReadText(UiTexts.For(UiLanguage.German), textName);

        // Assert
        Assert.AreEqual(english, shownInEnglish, $"The region-filter text {textName} should read as the spec gives it in English");
        Assert.AreEqual(german, shownInGerman, $"The region-filter text {textName} should read as the spec gives it in German");
    }

    /// <summary>
    /// Every text of the efficiency view exists in English and German, each exactly the one of the spec.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC6")]
    [TestCategory("AC5")]
    [DataRow(nameof(UiTexts.Efficiency), "Efficiency", "Effizienz")]
    [DataRow(nameof(UiTexts.ColumnPerfectProduction), "Perfect production", "Optimale Produktion")]
    [DataRow(nameof(UiTexts.RegionProductivityFormat), "Productivity of the region: {0}", "Produktivität der Region: {0}")]
    [DataRow(nameof(UiTexts.ShowingRowsFormat), "Showing {0} of {1} rows.", "{0} von {1} Zeilen angezeigt.")]
    public void UiTextsEfficiencyTextsMatchSpec(string textName, string english, string german)
    {
        // Act
        var shownInEnglish = ReadText(UiTexts.For(UiLanguage.English), textName);
        var shownInGerman = ReadText(UiTexts.For(UiLanguage.German), textName);

        // Assert
        Assert.AreEqual(english, shownInEnglish, $"The efficiency text {textName} should read as the spec gives it in English");
        Assert.AreEqual(german, shownInGerman, $"The efficiency text {textName} should read as the spec gives it in German");
    }

    /// <summary>
    /// Every text of the economics view exists in English and German, each exactly the one of the spec.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(nameof(UiTexts.Economics), "Economics", "Wirtschaft")]
    [DataRow(nameof(UiTexts.ColumnMaintenance), "Maintenance", "Unterhalt")]
    [DataRow(nameof(UiTexts.ColumnIncome), "Income", "Einkommen")]
    [DataRow(nameof(UiTexts.ColumnProfit), "Profit", "Gewinn")]
    [DataRow(nameof(UiTexts.RegionTotal), "Region total:", "Summe der Region:")]
    [DataRow(nameof(UiTexts.TotalMaintenance), "maintenance", "Unterhalt")]
    [DataRow(nameof(UiTexts.TotalIncome), "income", "Einkommen")]
    [DataRow(nameof(UiTexts.TotalProfit), "profit", "Gewinn")]
    public void UiTextsEconomicsTextsMatchSpec(string textName, string english, string german)
    {
        // Act
        var shownInEnglish = ReadText(UiTexts.For(UiLanguage.English), textName);
        var shownInGerman = ReadText(UiTexts.For(UiLanguage.German), textName);

        // Assert
        Assert.AreEqual(english, shownInEnglish, $"The economics text {textName} should read as the spec gives it in English");
        Assert.AreEqual(german, shownInGerman, $"The economics text {textName} should read as the spec gives it in German");
    }

    /// <summary>
    /// Every new text of the workforce view exists in English and German, each exactly the one of the spec; the formats
    /// carry their numbers as <c>{0}</c> and <c>{1}</c>.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(nameof(UiTexts.Workforce), "Workforce", "Arbeitskräfte")]
    [DataRow(nameof(UiTexts.WorkforceFallbackFormat), "Workforce {0}", "Arbeitskraft {0}")]
    [DataRow(nameof(UiTexts.ColumnAmount), "Amount", "Menge")]
    [DataRow(nameof(UiTexts.RegionTotalRow), "Region total", "Summe der Region")]
    [DataRow(nameof(UiTexts.NoRegionWorkforce), "No workforce in this region in the latest tick.", "Keine Arbeitskräfte in dieser Region im letzten Tick.")]
    [DataRow(nameof(UiTexts.ShowingWorkforceTypesFormat), "Showing {0} of {1} workforce types.", "{0} von {1} Arbeitskraftarten angezeigt.")]
    public void UiTextsWorkforceTextsMatchSpec(string textName, string english, string german)
    {
        // Act
        var shownInEnglish = ReadText(UiTexts.For(UiLanguage.English), textName);
        var shownInGerman = ReadText(UiTexts.For(UiLanguage.German), textName);

        // Assert
        Assert.AreEqual(english, shownInEnglish, $"The workforce text {textName} should read as the spec gives it in English");
        Assert.AreEqual(german, shownInGerman, $"The workforce text {textName} should read as the spec gives it in German");
    }

    /// <summary>
    /// Every text of the trend charts exists in English and German, each exactly the one of the spec.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC7")]
    [DataRow(nameof(UiTexts.ChartThisIsland), "This island", "Diese Insel")]
    [DataRow(nameof(UiTexts.ChartRegionTotal), "All islands of the region", "Alle Inseln der Region")]
    [DataRow(nameof(UiTexts.ChartOverview), "Overview", "Übersicht")]
    [DataRow(nameof(UiTexts.ChartNoValues), "No values in this period.", "Keine Werte in diesem Zeitraum.")]
    [DataRow(nameof(UiTexts.ChartCapFormat), "Showing the newest 2,880 of {0} points.", "Die neuesten 2.880 von {0} Punkten angezeigt.")]
    [DataRow(nameof(UiTexts.HourlyAverage), "Hourly average", "Stundenmittel")]
    public void UiTextsChartTextsInBothLanguages(string textName, string english, string german)
    {
        // Act
        var shownInEnglish = ReadText(UiTexts.For(UiLanguage.English), textName);
        var shownInGerman = ReadText(UiTexts.For(UiLanguage.German), textName);

        // Assert
        Assert.AreEqual(english, shownInEnglish, $"The chart text {textName} should read as the spec gives it in English");
        Assert.AreEqual(german, shownInGerman, $"The chart text {textName} should read as the spec gives it in German");
    }

    /// <summary>
    /// Every text of the chart controls exists in English and German, each exactly the one of spec AC6.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC6")]
    [DataRow(nameof(UiTexts.ChartRangeFormat), "{0} up to the latest tick", "{0} bis zum letzten Tick")]
    [DataRow(nameof(UiTexts.RangeLastHour), "Last hour", "Letzte Stunde")]
    [DataRow(nameof(UiTexts.RangeLastDay), "Last 24 hours", "Letzte 24 Stunden")]
    [DataRow(nameof(UiTexts.RangeLastWeek), "Last 7 days", "Letzte 7 Tage")]
    [DataRow(nameof(UiTexts.RangeAll), "All", "Gesamt")]
    [DataRow(nameof(UiTexts.RangeAllHistory), "All history", "Gesamter Verlauf")]
    [DataRow(nameof(UiTexts.AxisRealTime), "Real time", "Echtzeit")]
    [DataRow(nameof(UiTexts.AxisGameTime), "Game time", "Spielzeit")]
    [DataRow(nameof(UiTexts.ChartRangeLabel), "Period", "Zeitraum")]
    [DataRow(nameof(UiTexts.ChartAxisLabel), "Time axis", "Zeitachse")]
    [DataRow(nameof(UiTexts.GameTimeFormat), "Game time {0}", "Spielzeit {0}")]
    public void UiTextsChartControlTextsInBothLanguages(string textName, string english, string german)
    {
        // Act
        var shownInEnglish = ReadText(UiTexts.For(UiLanguage.English), textName);
        var shownInGerman = ReadText(UiTexts.For(UiLanguage.German), textName);

        // Assert
        Assert.AreEqual(english, shownInEnglish, $"The chart control text {textName} should read as the spec gives it in English");
        Assert.AreEqual(german, shownInGerman, $"The chart control text {textName} should read as the spec gives it in German");
    }

    /// <summary>
    /// Every fixed text of the goods search and its navigation entry exists in English and German, each exactly the one
    /// of the spec (S1, S3, S4, S8, E1, E2, E3).
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC5")]
    [DataRow(nameof(UiTexts.GoodsEntry), "Goods", "Waren")]
    [DataRow(nameof(UiTexts.SearchGoods), "Search goods", "Waren suchen")]
    [DataRow(nameof(UiTexts.NoGoodMatches), "No good matches the search.", "Keine Ware passt zur Suche.")]
    [DataRow(nameof(UiTexts.NoIslandCarriesGood), "No island carries this good in the latest tick.", "Keine Insel führt diese Ware im letzten Tick.")]
    [DataRow(nameof(UiTexts.NoGoodsInTick), "No goods in the latest tick.", "Keine Waren im letzten Tick.")]
    [DataRow(nameof(UiTexts.RowSum), "Sum", "Summe")]
    [DataRow(nameof(UiTexts.RowTotal), "Total", "Gesamt")]
    [DataRow(nameof(UiTexts.ChartsLink), "Charts", "Diagramme")]
    [DataRow(nameof(UiTexts.GoodsCountFormat), "{0} goods", "{0} Waren")]
    [DataRow(nameof(UiTexts.GoodsCountOneFormat), "{0} good", "{0} Ware")]
    [DataRow(nameof(UiTexts.ClearSearch), "Clear search", "Suche leeren")]
    public void UiTextsGoodsTextsMatchSpec(string textName, string english, string german)
    {
        // Act
        var shownInEnglish = ReadText(UiTexts.For(UiLanguage.English), textName);
        var shownInGerman = ReadText(UiTexts.For(UiLanguage.German), textName);

        // Assert
        Assert.AreEqual(english, shownInEnglish, $"The goods-search text {textName} should read as the spec gives it in English");
        Assert.AreEqual(german, shownInGerman, $"The goods-search text {textName} should read as the spec gives it in German");
    }

    /// <summary>
    /// Every fixed text of the start page exists in English and German, each exactly the one of the spec's table.
    /// </summary>
    /// <param name="textName">The name of the text property</param>
    /// <param name="english">The English text</param>
    /// <param name="german">The German text</param>
    [TestMethod]
    [TestCategory("AC2")]
    [DataRow(nameof(UiTexts.StartWelcome), "Censio shows the live state and the history of your Anno 117 game, sent by the Companion.", "Censio zeigt den aktuellen Stand und den Verlauf Ihres Anno-117-Spiels, gesendet vom Companion.")]
    [DataRow(nameof(UiTexts.StartLatestData), "Latest data", "Neueste Daten")]
    [DataRow(nameof(UiTexts.StartCompanionSetup), "How to set up the Companion", "So richten Sie den Companion ein")]
    [DataRow(nameof(UiTexts.StartRegionsText), "Islands, buildings and goods of every region.", "Inseln, Gebäude und Waren jeder Region.")]
    [DataRow(nameof(UiTexts.StartGoodsText), "Find a good and see which islands produce or consume it.", "Eine Ware finden und sehen, welche Inseln sie produzieren oder verbrauchen.")]
    [DataRow(nameof(UiTexts.StartTradeRoutesText), "Routes with their ships, stations and problems.", "Routen mit ihren Schiffen, Stationen und Problemen.")]
    public void UiTextsStartPageTextsMatchSpec(string textName, string english, string german)
    {
        // Act
        var texts = $"{ReadText(UiTexts.For(UiLanguage.English), textName)}|{ReadText(UiTexts.For(UiLanguage.German), textName)}";

        // Assert
        Assert.AreEqual($"{english}|{german}", texts, $"The start page text {textName} should exist in English and German as the spec gives it");
    }

    /// <summary>
    /// Reads a text property by its name.
    /// </summary>
    /// <param name="texts">The texts</param>
    /// <param name="textName">The name of the text property</param>
    /// <returns>The text</returns>
    private static string? ReadText(UiTexts texts, string textName)
    {
        return (string?)typeof(UiTexts).GetProperty(textName)?.GetValue(texts);
    }

    #endregion // Methods
}