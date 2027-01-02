namespace Censio.Server;

/// <summary>
/// The texts of the web UI in one language.
/// </summary>
public sealed class UiTexts
{
    #region Fields

    /// <summary>
    /// The English texts.
    /// </summary>
    private static readonly UiTexts _english = new()
                                               {
                                                   NavigationButton = "Open or close the navigation",
                                                   HomeEntry = "Home",
                                                   RegionsEntry = "Regions",
                                                   TradeRoutesEntry = "Trade routes",
                                                   ColumnRoute = "Route",
                                                   ColumnFolder = "Folder",
                                                   ColumnShips = "Ships",
                                                   ColumnLostShips = "Lost ships",
                                                   ColumnMajorProblems = "Major problems",
                                                   ColumnMinorProblems = "Minor problems",
                                                   ColumnStations = "Stations",
                                                   UnnamedRoute = "Unnamed route",
                                                   StationFallbackFormat = "Island {0}/{1}/{2}",
                                                   NoTradeRoutes = "No trade routes received yet.",
                                                   EmptyTradeRoutes = "No trade routes in the latest data.",
                                                   TradeRoutesSummaryFormat = "{0} trade routes, {1} with problems or lost ships.",
                                                   TradeRoutesSummaryOneFormat = "{0} trade route, {1} with problems or lost ships.",
                                                   TradeRoutesFigureLabel = "Trade routes",
                                                   TradeRoutesFigureOneLabel = "Trade route",
                                                   TradeRoutesProblemsFigureLabel = "with problems or lost ships",
                                                   ProfileSwitch = "Profile",
                                                   SwitchToDarkTheme = "Switch to the dark theme",
                                                   SwitchToLightTheme = "Switch to the light theme",
                                                   LanguageSwitch = "Language",
                                                   MoreProfilesFormat = "{0} more profiles",
                                                   UnnamedIsland = "Unnamed island",
                                                   UnnamedProfile = "Unnamed profile",
                                                   GoodFallbackFormat = "Good {0}",
                                                   ColumnRegion = "Region",
                                                   ColumnIslands = "Islands",
                                                   ColumnBuildings = "Buildings",
                                                   ColumnProducedGoods = "Produced goods",
                                                   ColumnGoodsInDeficit = "Goods in deficit",
                                                   CoveredByTradeRoute = "Covered by trade route",
                                                   SufficientAtFullProduction = "Sufficient at full production",
                                                   LineNegativeDelta = "Goods with negative delta",
                                                   ColumnIsland = "Island",
                                                   ColumnTrend = "Trend",
                                                   TrendColumnTooltip = "Last 4 hours up to the latest tick",
                                                   TrendRising = "Rising",
                                                   TrendFalling = "Falling",
                                                   TrendStable = "Stable",
                                                   TrendsReadFailed = "The trends cannot be read right now. Reload the page to try again.",
                                                   ColumnGood = "Good",
                                                   ColumnProduction = "Production",
                                                   ColumnConsumption = "Consumption",
                                                   ColumnDelta = "Delta",
                                                   ColumnProductivity = "Productivity",
                                                   AllRegions = "All regions",
                                                   NoData = "No data yet. The pages fill once the Companion sends data.",
                                                   NoIslandValues = "No values for this island in the latest tick.",
                                                   NotFound = "Not found.",
                                                   Loading = "Loading…",
                                                   ReadFailed = "The data cannot be read right now. Reload the page to try again.",
                                                   ShowingGoodsFormat = "Showing {0} of {1} goods.",
                                                   Efficiency = "Efficiency",
                                                   Economics = "Economics",
                                                   Workforce = "Workforce",
                                                   WorkforceFallbackFormat = "Workforce {0}",
                                                   ColumnAmount = "Amount",
                                                   RegionTotalRow = "Region total",
                                                   NoRegionWorkforce = "No workforce in this region in the latest tick.",
                                                   ShowingWorkforceTypesFormat = "Showing {0} of {1} workforce types.",
                                                   ColumnMaintenance = "Maintenance",
                                                   ColumnIncome = "Income",
                                                   ColumnProfit = "Profit",
                                                   RegionTotal = "Region total:",
                                                   TotalMaintenance = "maintenance",
                                                   TotalIncome = "income",
                                                   TotalProfit = "profit",
                                                   ColumnPerfectProduction = "Perfect production",
                                                   RegionProductivityFormat = "Productivity of the region: {0}",
                                                   ShowingRowsFormat = "Showing {0} of {1} rows.",
                                                   GoodsEntry = "Goods",
                                                   SearchGoods = "Search goods",
                                                   NoGoodMatches = "No good matches the search.",
                                                   NoIslandCarriesGood = "No island carries this good in the latest tick.",
                                                   NoGoodsInTick = "No goods in the latest tick.",
                                                   GoodsCountFormat = "{0} goods",
                                                   GoodsCountOneFormat = "{0} good",
                                                   ClearSearch = "Clear search",
                                                   RowSum = "Sum",
                                                   RowTotal = "Total",
                                                   ChartsLink = "Charts",
                                                   GoodsBalance = "Goods balance",
                                                   ColumnStatus = "Status",
                                                   ColumnIslandsInDeficit = "Islands in deficit",
                                                   ColumnIslandsInSurplus = "Islands in surplus",
                                                   StatusDeficit = "Deficit",
                                                   StatusCoverable = "Coverable",
                                                   StatusSurplus = "Surplus",
                                                   NoRegionValues = "No values for this region in the latest tick.",
                                                   NoBalance = "No deficits or surpluses in this region.",
                                                   MoreIslandsFormat = "+{0} more",
                                                   AsOfFormat = "As of {0}",
                                                   CompanionNotConnected = "The Companion is not connected.",
                                                   GameNotRunning = "The game is not running.",
                                                   StatisticsUnreadable = "The Companion cannot read the game's statistics.",
                                                   DeleteHistory = "Delete history",
                                                   DeleteHistoryTitle = "Delete history?",
                                                   DeleteHistoryTextFormat = "All data of the profile {0} is removed from the server: its regions, islands, goods, trade routes and history. This cannot be undone.",
                                                   DeleteHistoryConfirm = "Delete",
                                                   DeleteHistoryCancel = "Cancel",
                                                   DeleteHistoryFailed = "The history could not be deleted.",
                                                   DeleteHistoryHostRefused = "Deleting needs this page opened by IP address or as localhost, or by a host name the setting AllowedHosts lists.",
                                                   ChartRangeFormat = "{0} up to the latest tick",
                                                   RangeLastHour = "Last hour",
                                                   RangeLastDay = "Last 24 hours",
                                                   RangeLastWeek = "Last 7 days",
                                                   RangeAll = "All",
                                                   RangeAllHistory = "All history",
                                                   AxisRealTime = "Real time",
                                                   AxisGameTime = "Game time",
                                                   ChartRangeLabel = "Period",
                                                   ChartAxisLabel = "Time axis",
                                                   GameTimeFormat = "Game time {0}",
                                                   ChartThisIsland = "This island",
                                                   ChartRegionTotal = "All islands of the region",
                                                   ChartOverview = "Overview",
                                                   ChartNoValues = "No values in this period.",
                                                   ChartCapFormat = "Showing the newest 2,880 of {0} points.",
                                                   HourlyAverage = "Hourly average",
                                                   StartWelcome = "Censio shows the live state and the history of your Anno 117 game, sent by the Companion.",
                                                   StartLatestData = "Latest data",
                                                   StartCompanionSetup = "How to set up the Companion",
                                                   StartRegionsText = "Islands, buildings and goods of every region.",
                                                   StartGoodsText = "Find a good and see which islands produce or consume it.",
                                                   StartTradeRoutesText = "Routes with their ships, stations and problems.",
                                                   ColumnTradeRoutes = "Trade routes",
                                                   ColumnDeliveredBy = "Delivered by",
                                                   ColumnDeliveredTo = "Delivered to",
                                                   NoDeliveringRoute = "No route",
                                                   DeliverySourcesPrefix = "from",
                                                   DeliveryDestinationsPrefix = "to",
                                                   MoreRoutesFormat = "and {0} more",
                                                   NoIslandTradeRoutes = "No trade route stops at this island.",
                                                   ResetFilters = "Reset filters",
                                                   RemoveFilterFormat = "Remove {0}",
                                                   NoRouteMatches = "No trade route matches the filters.",
                                                   ShowingOptionsFormat = "Showing {0} of {1}.",
                                                   NoOptionMatches = "No matches.",
                                                   FilteredFigureFormat = "{0} of {1}",
                                                   FilteredRoutesFormat = "{0} of {1} trade routes",
                                                   FilteredRoutesOneFormat = "{0} of {1} trade route",
                                                   FilteredSummaryFormat = "{0} of {1} trade routes, {2} with problems or lost ships.",
                                                   FilteredSummaryOneFormat = "{0} of {1} trade route, {2} with problems or lost ships.",
                                                   NoFilteredGood = "No good matches the filters.",
                                                   NoFilteredRow = "No row matches the filters.",
                                                   FilteredGoodsFormat = "{0} of {1} goods",
                                                   FilteredGoodsOneFormat = "{0} of {1} good",
                                                   FilteredRowsFormat = "{0} of {1} rows",
                                                   FilteredRowsOneFormat = "{0} of {1} row"
                                               };

    /// <summary>
    /// The German texts.
    /// </summary>
    private static readonly UiTexts _german = new()
                                              {
                                                  NavigationButton = "Navigation öffnen oder schließen",
                                                  HomeEntry = "Startseite",
                                                  RegionsEntry = "Regionen",
                                                  TradeRoutesEntry = "Handelsrouten",
                                                  ColumnRoute = "Route",
                                                  ColumnFolder = "Ordner",
                                                  ColumnShips = "Schiffe",
                                                  ColumnLostShips = "Verlorene Schiffe",
                                                  ColumnMajorProblems = "Große Probleme",
                                                  ColumnMinorProblems = "Kleine Probleme",
                                                  ColumnStations = "Stationen",
                                                  UnnamedRoute = "Unbenannte Route",
                                                  StationFallbackFormat = "Insel {0}/{1}/{2}",
                                                  NoTradeRoutes = "Noch keine Handelsrouten empfangen.",
                                                  EmptyTradeRoutes = "Keine Handelsrouten in den letzten Daten.",
                                                  TradeRoutesSummaryFormat = "{0} Handelsrouten, {1} mit Problemen oder verlorenen Schiffen.",
                                                  TradeRoutesSummaryOneFormat = "{0} Handelsroute, {1} mit Problemen oder verlorenen Schiffen.",
                                                  TradeRoutesFigureLabel = "Handelsrouten",
                                                  TradeRoutesFigureOneLabel = "Handelsroute",
                                                  TradeRoutesProblemsFigureLabel = "mit Problemen oder verlorenen Schiffen",
                                                  ProfileSwitch = "Profil",
                                                  SwitchToDarkTheme = "Zum dunklen Design wechseln",
                                                  SwitchToLightTheme = "Zum hellen Design wechseln",
                                                  LanguageSwitch = "Sprache",
                                                  MoreProfilesFormat = "{0} weitere Profile",
                                                  UnnamedIsland = "Unbenannte Insel",
                                                  UnnamedProfile = "Unbenanntes Profil",
                                                  GoodFallbackFormat = "Ware {0}",
                                                  ColumnRegion = "Region",
                                                  ColumnIslands = "Inseln",
                                                  ColumnBuildings = "Gebäude",
                                                  ColumnProducedGoods = "Produzierte Waren",
                                                  ColumnGoodsInDeficit = "Waren im Defizit",
                                                  CoveredByTradeRoute = "Durch Handelsroute gedeckt",
                                                  SufficientAtFullProduction = "Bei voller Produktion ausreichend",
                                                  LineNegativeDelta = "Waren mit negativem Delta",
                                                  ColumnIsland = "Insel",
                                                  ColumnTrend = "Trend",
                                                  TrendColumnTooltip = "Letzte 4 Stunden bis zum letzten Tick",
                                                  TrendRising = "Steigend",
                                                  TrendFalling = "Fallend",
                                                  TrendStable = "Gleichbleibend",
                                                  TrendsReadFailed = "Die Trends können gerade nicht gelesen werden. Laden Sie die Seite neu, um es erneut zu versuchen.",
                                                  ColumnGood = "Ware",
                                                  ColumnProduction = "Produktion",
                                                  ColumnConsumption = "Verbrauch",
                                                  ColumnDelta = "Delta",
                                                  ColumnProductivity = "Produktivität",
                                                  AllRegions = "Alle Regionen",
                                                  NoData = "Noch keine Daten. Die Seiten füllen sich, sobald der Companion Daten sendet.",
                                                  NoIslandValues = "Keine Werte für diese Insel im letzten Tick.",
                                                  NotFound = "Nicht gefunden.",
                                                  Loading = "Wird geladen…",
                                                  ReadFailed = "Die Daten können gerade nicht gelesen werden. Laden Sie die Seite neu, um es erneut zu versuchen.",
                                                  ShowingGoodsFormat = "{0} von {1} Waren angezeigt.",
                                                  Efficiency = "Effizienz",
                                                  Economics = "Wirtschaft",
                                                  Workforce = "Arbeitskräfte",
                                                  WorkforceFallbackFormat = "Arbeitskraft {0}",
                                                  ColumnAmount = "Menge",
                                                  RegionTotalRow = "Summe der Region",
                                                  NoRegionWorkforce = "Keine Arbeitskräfte in dieser Region im letzten Tick.",
                                                  ShowingWorkforceTypesFormat = "{0} von {1} Arbeitskraftarten angezeigt.",
                                                  ColumnMaintenance = "Unterhalt",
                                                  ColumnIncome = "Einkommen",
                                                  ColumnProfit = "Gewinn",
                                                  RegionTotal = "Summe der Region:",
                                                  TotalMaintenance = "Unterhalt",
                                                  TotalIncome = "Einkommen",
                                                  TotalProfit = "Gewinn",
                                                  ColumnPerfectProduction = "Optimale Produktion",
                                                  RegionProductivityFormat = "Produktivität der Region: {0}",
                                                  ShowingRowsFormat = "{0} von {1} Zeilen angezeigt.",
                                                  GoodsEntry = "Waren",
                                                  SearchGoods = "Waren suchen",
                                                  NoGoodMatches = "Keine Ware passt zur Suche.",
                                                  NoIslandCarriesGood = "Keine Insel führt diese Ware im letzten Tick.",
                                                  NoGoodsInTick = "Keine Waren im letzten Tick.",
                                                  GoodsCountFormat = "{0} Waren",
                                                  GoodsCountOneFormat = "{0} Ware",
                                                  ClearSearch = "Suche leeren",
                                                  RowSum = "Summe",
                                                  RowTotal = "Gesamt",
                                                  ChartsLink = "Diagramme",
                                                  GoodsBalance = "Warenbilanz",
                                                  ColumnStatus = "Status",
                                                  ColumnIslandsInDeficit = "Inseln im Defizit",
                                                  ColumnIslandsInSurplus = "Inseln im Überschuss",
                                                  StatusDeficit = "Defizit",
                                                  StatusCoverable = "Ausgleichbar",
                                                  StatusSurplus = "Überschuss",
                                                  NoRegionValues = "Keine Werte für diese Region im letzten Tick.",
                                                  NoBalance = "Keine Defizite oder Überschüsse in dieser Region.",
                                                  MoreIslandsFormat = "+{0} weitere",
                                                  AsOfFormat = "Stand: {0}",
                                                  CompanionNotConnected = "Der Companion ist nicht verbunden.",
                                                  GameNotRunning = "Das Spiel läuft nicht.",
                                                  StatisticsUnreadable = "Der Companion kann die Statistik des Spiels nicht lesen.",
                                                  DeleteHistory = "Verlauf löschen",
                                                  DeleteHistoryTitle = "Verlauf löschen?",
                                                  DeleteHistoryTextFormat = "Alle Daten des Profils {0} werden vom Server entfernt: seine Regionen, Inseln, Waren, Handelsrouten und sein Verlauf. Das lässt sich nicht rückgängig machen.",
                                                  DeleteHistoryConfirm = "Löschen",
                                                  DeleteHistoryCancel = "Abbrechen",
                                                  DeleteHistoryFailed = "Der Verlauf konnte nicht gelöscht werden.",
                                                  DeleteHistoryHostRefused = "Löschen setzt voraus, dass diese Seite über die IP-Adresse oder localhost geöffnet wurde, oder über einen Hostnamen, den die Einstellung AllowedHosts nennt.",
                                                  ChartRangeFormat = "{0} bis zum letzten Tick",
                                                  RangeLastHour = "Letzte Stunde",
                                                  RangeLastDay = "Letzte 24 Stunden",
                                                  RangeLastWeek = "Letzte 7 Tage",
                                                  RangeAll = "Gesamt",
                                                  RangeAllHistory = "Gesamter Verlauf",
                                                  AxisRealTime = "Echtzeit",
                                                  AxisGameTime = "Spielzeit",
                                                  ChartRangeLabel = "Zeitraum",
                                                  ChartAxisLabel = "Zeitachse",
                                                  GameTimeFormat = "Spielzeit {0}",
                                                  ChartThisIsland = "Diese Insel",
                                                  ChartRegionTotal = "Alle Inseln der Region",
                                                  ChartOverview = "Übersicht",
                                                  ChartNoValues = "Keine Werte in diesem Zeitraum.",
                                                  ChartCapFormat = "Die neuesten 2.880 von {0} Punkten angezeigt.",
                                                  HourlyAverage = "Stundenmittel",
                                                  StartWelcome = "Censio zeigt den aktuellen Stand und den Verlauf Ihres Anno-117-Spiels, gesendet vom Companion.",
                                                  StartLatestData = "Neueste Daten",
                                                  StartCompanionSetup = "So richten Sie den Companion ein",
                                                  StartRegionsText = "Inseln, Gebäude und Waren jeder Region.",
                                                  StartGoodsText = "Eine Ware finden und sehen, welche Inseln sie produzieren oder verbrauchen.",
                                                  StartTradeRoutesText = "Routen mit ihren Schiffen, Stationen und Problemen.",
                                                  ColumnTradeRoutes = "Handelsrouten",
                                                  ColumnDeliveredBy = "Geliefert von",
                                                  ColumnDeliveredTo = "Geliefert an",
                                                  NoDeliveringRoute = "Keine Route",
                                                  DeliverySourcesPrefix = "von",
                                                  DeliveryDestinationsPrefix = "nach",
                                                  MoreRoutesFormat = "und {0} weitere",
                                                  NoIslandTradeRoutes = "Keine Handelsroute hält auf dieser Insel.",
                                                  ResetFilters = "Filter zurücksetzen",
                                                  RemoveFilterFormat = "{0} entfernen",
                                                  NoRouteMatches = "Keine Handelsroute passt zu den Filtern.",
                                                  ShowingOptionsFormat = "{0} von {1} angezeigt.",
                                                  NoOptionMatches = "Keine Treffer.",
                                                  FilteredFigureFormat = "{0} von {1}",
                                                  FilteredRoutesFormat = "{0} von {1} Handelsrouten",
                                                  FilteredRoutesOneFormat = "{0} von {1} Handelsroute",
                                                  FilteredSummaryFormat = "{0} von {1} Handelsrouten, {2} mit Problemen oder verlorenen Schiffen.",
                                                  FilteredSummaryOneFormat = "{0} von {1} Handelsroute, {2} mit Problemen oder verlorenen Schiffen.",
                                                  NoFilteredGood = "Keine Ware passt zu den Filtern.",
                                                  NoFilteredRow = "Keine Zeile passt zu den Filtern.",
                                                  FilteredGoodsFormat = "{0} von {1} Waren",
                                                  FilteredGoodsOneFormat = "{0} von {1} Ware",
                                                  FilteredRowsFormat = "{0} von {1} Zeilen",
                                                  FilteredRowsOneFormat = "{0} von {1} Zeile"
                                              };

    #endregion // Fields

    #region Properties

    /// <summary>
    /// Gets the name shown for an island without a name.
    /// </summary>
    public required string UnnamedIsland { get; init; }

    /// <summary>
    /// Gets the name shown for a profile without a name.
    /// </summary>
    public required string UnnamedProfile { get; init; }

    /// <summary>
    /// Gets the format of the name of a good the catalog does not name, with the product GUID as its argument.
    /// </summary>
    public required string GoodFallbackFormat { get; init; }

    /// <summary>
    /// Gets the label of the button that closes and opens the navigation.
    /// </summary>
    public required string NavigationButton { get; init; }

    /// <summary>
    /// Gets the text of the navigation entry of the start page.
    /// </summary>
    public required string HomeEntry { get; init; }

    /// <summary>
    /// Gets the text of the navigation entry of the region overview, also its heading.
    /// </summary>
    public required string RegionsEntry { get; init; }

    /// <summary>
    /// Gets the text of the navigation entry of the trade routes, also their heading.
    /// </summary>
    public required string TradeRoutesEntry { get; init; }

    /// <summary>
    /// Gets the heading of the route column.
    /// </summary>
    public required string ColumnRoute { get; init; }

    /// <summary>
    /// Gets the heading of the folder column.
    /// </summary>
    public required string ColumnFolder { get; init; }

    /// <summary>
    /// Gets the heading of the ships column.
    /// </summary>
    public required string ColumnShips { get; init; }

    /// <summary>
    /// Gets the heading of the lost-ships column.
    /// </summary>
    public required string ColumnLostShips { get; init; }

    /// <summary>
    /// Gets the heading of the major-problems column.
    /// </summary>
    public required string ColumnMajorProblems { get; init; }

    /// <summary>
    /// Gets the heading of the minor-problems column.
    /// </summary>
    public required string ColumnMinorProblems { get; init; }

    /// <summary>
    /// Gets the heading of the stations column.
    /// </summary>
    public required string ColumnStations { get; init; }

    /// <summary>
    /// Gets the shown name of a route without a name.
    /// </summary>
    public required string UnnamedRoute { get; init; }

    /// <summary>
    /// Gets the format of the shown name of a station no island list entry names.
    /// </summary>
    public required string StationFallbackFormat { get; init; }

    /// <summary>
    /// Gets the text when no trade routes were received yet.
    /// </summary>
    public required string NoTradeRoutes { get; init; }

    /// <summary>
    /// Gets the text when the latest trade routes hold no route.
    /// </summary>
    public required string EmptyTradeRoutes { get; init; }

    /// <summary>
    /// Gets the format of the summary of the trade routes.
    /// </summary>
    public required string TradeRoutesSummaryFormat { get; init; }

    /// <summary>
    /// Gets the format of the summary of one trade route.
    /// </summary>
    public required string TradeRoutesSummaryOneFormat { get; init; }

    /// <summary>
    /// Gets the label of the route figure of the trade routes summary.
    /// </summary>
    public required string TradeRoutesFigureLabel { get; init; }

    /// <summary>
    /// Gets the label of the route figure of the trade routes summary for one route.
    /// </summary>
    public required string TradeRoutesFigureOneLabel { get; init; }

    /// <summary>
    /// Gets the label of the problem figure of the trade routes summary.
    /// </summary>
    public required string TradeRoutesProblemsFigureLabel { get; init; }

    /// <summary>
    /// Gets the text of the profile switch.
    /// </summary>
    public required string ProfileSwitch { get; init; }

    /// <summary>
    /// Gets the label of the button that switches to the dark theme.
    /// </summary>
    public required string SwitchToDarkTheme { get; init; }

    /// <summary>
    /// Gets the label of the button that switches to the light theme.
    /// </summary>
    public required string SwitchToLightTheme { get; init; }

    /// <summary>
    /// Gets the label of the language menu.
    /// </summary>
    public required string LanguageSwitch { get; init; }

    /// <summary>
    /// Gets the format of the line that counts the profiles the switch does not list; the count is argument 0.
    /// </summary>
    public required string MoreProfilesFormat { get; init; }

    /// <summary>
    /// Gets the heading of the region column.
    /// </summary>
    public required string ColumnRegion { get; init; }

    /// <summary>
    /// Gets the heading of the island count column.
    /// </summary>
    public required string ColumnIslands { get; init; }

    /// <summary>
    /// Gets the heading of the buildings column.
    /// </summary>
    public required string ColumnBuildings { get; init; }

    /// <summary>
    /// Gets the heading of the produced goods column.
    /// </summary>
    public required string ColumnProducedGoods { get; init; }

    /// <summary>
    /// Gets the heading of the goods in deficit column.
    /// </summary>
    public required string ColumnGoodsInDeficit { get; init; }

    /// <summary>
    /// Gets the text that marks a deficit the trade routes cover.
    /// </summary>
    public required string CoveredByTradeRoute { get; init; }

    /// <summary>
    /// Gets the text that marks a deficit the island's production at full output would meet.
    /// </summary>
    public required string SufficientAtFullProduction { get; init; }

    /// <summary>
    /// Gets the name of the chart line that counts the goods with a negative delta.
    /// </summary>
    public required string LineNegativeDelta { get; init; }

    /// <summary>
    /// Gets the heading of the island column.
    /// </summary>
    public required string ColumnIsland { get; init; }

    /// <summary>
    /// Gets the heading of the trend column.
    /// </summary>
    public required string ColumnTrend { get; init; }

    /// <summary>
    /// Gets the tooltip of the trend column heading.
    /// </summary>
    public required string TrendColumnTooltip { get; init; }

    /// <summary>
    /// Gets the text of a rising trend.
    /// </summary>
    public required string TrendRising { get; init; }

    /// <summary>
    /// Gets the text of a falling trend.
    /// </summary>
    public required string TrendFalling { get; init; }

    /// <summary>
    /// Gets the text of a stable trend.
    /// </summary>
    public required string TrendStable { get; init; }

    /// <summary>
    /// Gets the text shown when the trends cannot be read.
    /// </summary>
    public required string TrendsReadFailed { get; init; }

    /// <summary>
    /// Gets the heading of the good column.
    /// </summary>
    public required string ColumnGood { get; init; }

    /// <summary>
    /// Gets the heading of the production column.
    /// </summary>
    public required string ColumnProduction { get; init; }

    /// <summary>
    /// Gets the heading of the consumption column.
    /// </summary>
    public required string ColumnConsumption { get; init; }

    /// <summary>
    /// Gets the heading of the delta column.
    /// </summary>
    public required string ColumnDelta { get; init; }

    /// <summary>
    /// Gets the heading of the productivity column.
    /// </summary>
    public required string ColumnProductivity { get; init; }

    /// <summary>
    /// Gets the text of the link to the region overview.
    /// </summary>
    public required string AllRegions { get; init; }

    /// <summary>
    /// Gets the text of a page without data.
    /// </summary>
    public required string NoData { get; init; }

    /// <summary>
    /// Gets the text of an island detail without values.
    /// </summary>
    public required string NoIslandValues { get; init; }

    /// <summary>
    /// Gets the text of a page whose address names nothing known.
    /// </summary>
    public required string NotFound { get; init; }

    /// <summary>
    /// Gets the text of a page that waits for its data.
    /// </summary>
    public required string Loading { get; init; }

    /// <summary>
    /// Gets the text of a page whose read failed.
    /// </summary>
    public required string ReadFailed { get; init; }

    /// <summary>
    /// Gets the format of the line under a cut goods table; the shown count is argument 0, the total argument 1.
    /// </summary>
    public required string ShowingGoodsFormat { get; init; }

    /// <summary>
    /// Gets the heading of the efficiency page of a region and the text of its link.
    /// </summary>
    public required string Efficiency { get; init; }

    /// <summary>
    /// Gets the heading of the economics page of a region and the text of its link.
    /// </summary>
    public required string Economics { get; init; }

    /// <summary>
    /// Gets the heading of the workforce page of a region and the text of its link.
    /// </summary>
    public required string Workforce { get; init; }

    /// <summary>
    /// Gets the format of the name of a workforce the catalog does not know, with the GUID as {0}.
    /// </summary>
    public required string WorkforceFallbackFormat { get; init; }

    /// <summary>
    /// Gets the heading of the amount column.
    /// </summary>
    public required string ColumnAmount { get; init; }

    /// <summary>
    /// Gets the label of the region total row.
    /// </summary>
    public required string RegionTotalRow { get; init; }

    /// <summary>
    /// Gets the text shown when a region has no workforce in the latest tick.
    /// </summary>
    public required string NoRegionWorkforce { get; init; }

    /// <summary>
    /// Gets the format of the note that the workforce types are limited, with the shown number as {0} and the total as {1}.
    /// </summary>
    public required string ShowingWorkforceTypesFormat { get; init; }

    /// <summary>
    /// Gets the heading of the maintenance column.
    /// </summary>
    public required string ColumnMaintenance { get; init; }

    /// <summary>
    /// Gets the heading of the income column.
    /// </summary>
    public required string ColumnIncome { get; init; }

    /// <summary>
    /// Gets the heading of the profit column.
    /// </summary>
    public required string ColumnProfit { get; init; }

    /// <summary>
    /// Gets the label of the total line of a region.
    /// </summary>
    public required string RegionTotal { get; init; }

    /// <summary>
    /// Gets the label of the maintenance sum in the total line.
    /// </summary>
    public required string TotalMaintenance { get; init; }

    /// <summary>
    /// Gets the label of the income sum in the total line.
    /// </summary>
    public required string TotalIncome { get; init; }

    /// <summary>
    /// Gets the label of the profit sum in the total line.
    /// </summary>
    public required string TotalProfit { get; init; }

    /// <summary>
    /// Gets the heading of the perfect production column.
    /// </summary>
    public required string ColumnPerfectProduction { get; init; }

    /// <summary>
    /// Gets the format of the productivity line of a region; the formatted productivity is argument 0.
    /// </summary>
    public required string RegionProductivityFormat { get; init; }

    /// <summary>
    /// Gets the format of the line under a cut efficiency table; the shown count is argument 0, the total argument 1.
    /// </summary>
    public required string ShowingRowsFormat { get; init; }

    /// <summary>
    /// Gets the text of the navigation entry of the goods search, also its heading.
    /// </summary>
    public required string GoodsEntry { get; init; }

    /// <summary>
    /// Gets the label of the goods search field.
    /// </summary>
    public required string SearchGoods { get; init; }

    /// <summary>
    /// Gets the text shown when no good matches the search.
    /// </summary>
    public required string NoGoodMatches { get; init; }

    /// <summary>
    /// Gets the text shown when no island carries the good of the address.
    /// </summary>
    public required string NoIslandCarriesGood { get; init; }

    /// <summary>
    /// Gets the text shown when the latest tick carries no goods.
    /// </summary>
    public required string NoGoodsInTick { get; init; }

    /// <summary>
    /// Gets the format of the count of the listed goods when there is not exactly one; the count is argument 0.
    /// </summary>
    public required string GoodsCountFormat { get; init; }

    /// <summary>
    /// Gets the format of the count of the listed goods when there is exactly one; the count is argument 0.
    /// </summary>
    public required string GoodsCountOneFormat { get; init; }

    /// <summary>
    /// Gets the name of the button that empties the goods search field.
    /// </summary>
    public required string ClearSearch { get; init; }

    /// <summary>
    /// Gets the label of the sum row of a region in the goods search result.
    /// </summary>
    public required string RowSum { get; init; }

    /// <summary>
    /// Gets the label of the total row of the goods search result.
    /// </summary>
    public required string RowTotal { get; init; }

    /// <summary>
    /// Gets the text of the link to the good's page of an island.
    /// </summary>
    public required string ChartsLink { get; init; }

    /// <summary>
    /// Gets the heading of the goods balance of a region.
    /// </summary>
    public required string GoodsBalance { get; init; }

    /// <summary>
    /// Gets the heading of the status column.
    /// </summary>
    public required string ColumnStatus { get; init; }

    /// <summary>
    /// Gets the heading of the column of the islands in deficit.
    /// </summary>
    public required string ColumnIslandsInDeficit { get; init; }

    /// <summary>
    /// Gets the heading of the column of the islands in surplus.
    /// </summary>
    public required string ColumnIslandsInSurplus { get; init; }

    /// <summary>
    /// Gets the status of a good whose region delta is below zero.
    /// </summary>
    public required string StatusDeficit { get; init; }

    /// <summary>
    /// Gets the status of a good that islands in surplus can cover.
    /// </summary>
    public required string StatusCoverable { get; init; }

    /// <summary>
    /// Gets the status of a good without an island in deficit.
    /// </summary>
    public required string StatusSurplus { get; init; }

    /// <summary>
    /// Gets the text when no island of the region has values in the latest tick.
    /// </summary>
    public required string NoRegionValues { get; init; }

    /// <summary>
    /// Gets the text when the region has no deficit or surplus.
    /// </summary>
    public required string NoBalance { get; init; }

    /// <summary>
    /// Gets the format of the note on islands beyond the shown ones; the number of them is argument 0.
    /// </summary>
    public required string MoreIslandsFormat { get; init; }

    /// <summary>
    /// Gets the format of the as-of line; the time is argument 0.
    /// </summary>
    public required string AsOfFormat { get; init; }

    /// <summary>
    /// Gets the banner while no Companion is connected.
    /// </summary>
    public required string CompanionNotConnected { get; init; }

    /// <summary>
    /// Gets the banner while the Companion waits for the game.
    /// </summary>
    public required string GameNotRunning { get; init; }

    /// <summary>
    /// Gets the banner while the Companion cannot read the statistics.
    /// </summary>
    public required string StatisticsUnreadable { get; init; }

    /// <summary>
    /// Gets the label of the button that deletes a profile's history.
    /// </summary>
    public required string DeleteHistory { get; init; }

    /// <summary>
    /// Gets the title of the deletion dialog.
    /// </summary>
    public required string DeleteHistoryTitle { get; init; }

    /// <summary>
    /// Gets the text of the deletion dialog; the profile name is argument 0.
    /// </summary>
    public required string DeleteHistoryTextFormat { get; init; }

    /// <summary>
    /// Gets the label of the button that confirms the deletion.
    /// </summary>
    public required string DeleteHistoryConfirm { get; init; }

    /// <summary>
    /// Gets the label of the button that cancels the deletion.
    /// </summary>
    public required string DeleteHistoryCancel { get; init; }

    /// <summary>
    /// Gets the text shown when the deletion failed.
    /// </summary>
    public required string DeleteHistoryFailed { get; init; }

    /// <summary>
    /// Gets the text shown when the page was opened by a host that may not delete.
    /// </summary>
    public required string DeleteHistoryHostRefused { get; init; }

    /// <summary>
    /// Gets the chart text ChartRangeFormat.
    /// </summary>
    public required string ChartRangeFormat { get; init; }

    /// <summary>
    /// Gets the chart text RangeLastHour.
    /// </summary>
    public required string RangeLastHour { get; init; }

    /// <summary>
    /// Gets the chart text RangeLastDay.
    /// </summary>
    public required string RangeLastDay { get; init; }

    /// <summary>
    /// Gets the chart text RangeLastWeek.
    /// </summary>
    public required string RangeLastWeek { get; init; }

    /// <summary>
    /// Gets the chart text RangeAll.
    /// </summary>
    public required string RangeAll { get; init; }

    /// <summary>
    /// Gets the chart text RangeAllHistory.
    /// </summary>
    public required string RangeAllHistory { get; init; }

    /// <summary>
    /// Gets the chart text AxisRealTime.
    /// </summary>
    public required string AxisRealTime { get; init; }

    /// <summary>
    /// Gets the chart text AxisGameTime.
    /// </summary>
    public required string AxisGameTime { get; init; }

    /// <summary>
    /// Gets the chart text ChartRangeLabel.
    /// </summary>
    public required string ChartRangeLabel { get; init; }

    /// <summary>
    /// Gets the chart text ChartAxisLabel.
    /// </summary>
    public required string ChartAxisLabel { get; init; }

    /// <summary>
    /// Gets the chart text GameTimeFormat.
    /// </summary>
    public required string GameTimeFormat { get; init; }

    /// <summary>
    /// Gets the chart text ChartThisIsland.
    /// </summary>
    public required string ChartThisIsland { get; init; }

    /// <summary>
    /// Gets the chart text ChartRegionTotal.
    /// </summary>
    public required string ChartRegionTotal { get; init; }

    /// <summary>
    /// Gets the chart text ChartOverview.
    /// </summary>
    public required string ChartOverview { get; init; }

    /// <summary>
    /// Gets the chart text ChartNoValues.
    /// </summary>
    public required string ChartNoValues { get; init; }

    /// <summary>
    /// Gets the chart text ChartCapFormat.
    /// </summary>
    public required string ChartCapFormat { get; init; }

    /// <summary>
    /// Gets the chart text HourlyAverage.
    /// </summary>
    public required string HourlyAverage { get; init; }

    /// <summary>
    /// Gets the welcome sentence of the start page.
    /// </summary>
    public required string StartWelcome { get; init; }

    /// <summary>
    /// Gets the heading of the latest data on the start page.
    /// </summary>
    public required string StartLatestData { get; init; }

    /// <summary>
    /// Gets the link to the Companion setup on the start page.
    /// </summary>
    public required string StartCompanionSetup { get; init; }

    /// <summary>
    /// Gets the description of the regions card.
    /// </summary>
    public required string StartRegionsText { get; init; }

    /// <summary>
    /// Gets the description of the goods card.
    /// </summary>
    public required string StartGoodsText { get; init; }

    /// <summary>
    /// Gets the description of the trade routes card.
    /// </summary>
    public required string StartTradeRoutesText { get; init; }

    /// <summary>
    /// Gets the heading of the trade routes column and section.
    /// </summary>
    public required string ColumnTradeRoutes { get; init; }

    /// <summary>
    /// Gets the heading of the column of the delivering routes.
    /// </summary>
    public required string ColumnDeliveredBy { get; init; }

    /// <summary>
    /// Gets the heading of the column of the routes that take a good away.
    /// </summary>
    public required string ColumnDeliveredTo { get; init; }

    /// <summary>
    /// Gets the text of a good in deficit that no route delivers.
    /// </summary>
    public required string NoDeliveringRoute { get; init; }

    /// <summary>
    /// Gets the word before the islands a route loads a good at.
    /// </summary>
    public required string DeliverySourcesPrefix { get; init; }

    /// <summary>
    /// Gets the word before the islands a route unloads a good at.
    /// </summary>
    public required string DeliveryDestinationsPrefix { get; init; }

    /// <summary>
    /// Gets the format of the count of a good's routes that are not named.
    /// </summary>
    public required string MoreRoutesFormat { get; init; }

    /// <summary>
    /// Gets the text when no trade route stops at the island.
    /// </summary>
    public required string NoIslandTradeRoutes { get; init; }

    /// <summary>
    /// Gets the text of the button that clears the filters.
    /// </summary>
    public required string ResetFilters { get; init; }

    /// <summary>
    /// Gets the format of the name of the button that removes a chosen value.
    /// </summary>
    public required string RemoveFilterFormat { get; init; }

    /// <summary>
    /// Gets the text when no trade route meets the filters.
    /// </summary>
    public required string NoRouteMatches { get; init; }

    /// <summary>
    /// Gets the format of the line when not all matching options are shown.
    /// </summary>
    public required string ShowingOptionsFormat { get; init; }

    /// <summary>
    /// Gets the text when no option matches the typed text.
    /// </summary>
    public required string NoOptionMatches { get; init; }

    /// <summary>
    /// Gets the format of the route figure while a filter is set.
    /// </summary>
    public required string FilteredFigureFormat { get; init; }

    /// <summary>
    /// Gets the format of the number of listed routes.
    /// </summary>
    public required string FilteredRoutesFormat { get; init; }

    /// <summary>
    /// Gets the format of the number of listed routes of a set with one route.
    /// </summary>
    public required string FilteredRoutesOneFormat { get; init; }

    /// <summary>
    /// Gets the format of the summary sentence while a filter is set.
    /// </summary>
    public required string FilteredSummaryFormat { get; init; }

    /// <summary>
    /// Gets the format of the summary sentence while a filter is set on a set with one route.
    /// </summary>
    public required string FilteredSummaryOneFormat { get; init; }

    /// <summary>
    /// Gets the text in place of the table when no good matches the filters.
    /// </summary>
    public required string NoFilteredGood { get; init; }

    /// <summary>
    /// Gets the text in place of the table when no row matches the filters.
    /// </summary>
    public required string NoFilteredRow { get; init; }

    /// <summary>
    /// Gets the format of the number of listed goods while a filter is set.
    /// </summary>
    public required string FilteredGoodsFormat { get; init; }

    /// <summary>
    /// Gets the format of the number of listed goods of a set with one good.
    /// </summary>
    public required string FilteredGoodsOneFormat { get; init; }

    /// <summary>
    /// Gets the format of the number of listed rows while a filter is set.
    /// </summary>
    public required string FilteredRowsFormat { get; init; }

    /// <summary>
    /// Gets the format of the number of listed rows of a set with one row.
    /// </summary>
    public required string FilteredRowsOneFormat { get; init; }

    #endregion // Properties

    #region Methods

    /// <summary>
    /// Gets the texts of a language.
    /// </summary>
    /// <param name="language">The language.</param>
    /// <returns>The texts.</returns>
    public static UiTexts For(UiLanguage language)
    {
        return language == UiLanguage.German ? _german : _english;
    }

    /// <summary>
    /// Gets the name of a language in that language.
    /// </summary>
    /// <param name="language">The language.</param>
    /// <returns>The name.</returns>
    public static string LanguageName(UiLanguage language)
    {
        return language == UiLanguage.German ? "Deutsch" : "English";
    }

    #endregion // Methods
}