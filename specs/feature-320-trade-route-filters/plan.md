# Plan: Folder, station and goods filters on the trade routes page

Source: Issue #320 | [spec.md](spec.md)
Tier: standard — a user-visible behavior change with production code that adds no route, setting, dependency or security control.
Security areas touched: Logging and showing external data (`TradeRoutes`, private names in options and chosen values); Parsing of external input (the typed text through `GoodsMatcher.Normalize`)

## Problem / root cause

The trade routes page lists every route and offers nothing to narrow the list ([spec.md](spec.md), *Problem*).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The stations of the held set carry their goods; the page's view drops them | `ContractTradeRouteStation.Loads`/`Unloads`; `TradeRouteStop` has `Island` and `Name` only | confirmed |
| 2 | Only this page builds the routes without a shown island | `ProfileViewBuilder.CreateTradeRoutes`, `island is null`; `IslandDetail` passes its island | confirmed |
| 3 | Every new view reaches `OnShown(mode, view)` before it is rendered; a view of another profile is dropped before the read | `DataPageBase.Show`, `IsShownViewStale` | confirmed |
| 4 | A language or theme switch renders without a read | `web-pages.md`, *Live updates*; `Language` is a cascading parameter outside `AddressKey` | confirmed |
| 5 | `AddressScroll` scrolls on its own first render only, and stands in the branch of the table | `AddressScroll.OnAfterRenderAsync`; `TradeRoutes.razor`, last branch | confirmed |
| 6 | `MudAutocomplete` 9.16.0 renders `role="combobox"` named by its label, a `role="listbox"` with `role="option"`; a click or Enter gives `ValueChanged` the option; `ClearAsync()` in that callback empties the text and closes the list, and calls `ValueChanged` once more with `null` | rendered bUnit probe in a scratch copy: open, click, type, arrow and Enter, no match | confirmed |
| 7 | Its `AfterItemsTemplate` stands below the options and `NoItemsTemplate` in place of them; `MaxLength` reaches the input | same probe | confirmed |
| 8 | Its arrow button has no accessible name and is out of the tab order | same probe: `button tabindex="-1"` without `aria-label` | confirmed |
| 9 | It renders without a `MudPopoverProvider`, so the existing page tests keep working; its list shows only inside one | second probe over `AddMudServices()` | confirmed |
| 10 | The popover provider of the frame lies inside `.censio-frame`, so our styles reach the list | `MainLayout.razor` | confirmed |
| 11 | Its public `FocusAsync()` has no argument that prevents scrolling | the probe's compiler error CS1501; the field and the reset button share one row | confirmed |
| 12 | The time and memory at the contract's bounds | to verify: the Dev measures them in step 6 (task 7) | unverified |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `TradeRouteOptionsBuilderFoldersListedOnceInOrderWithCounts` | `TradeRouteOptionsBuilderTests.cs` |
| AC2 | `TradeRouteFilterFolderMatchesExactly` (rows: `Albion` against `Albion > Latium`, `Albionx`, `albion`; empty) | `TradeRouteFilterTests.cs` |
| AC3 | `TradeRouteOptionsBuilderStationsNamedOrderedAndCounted`, `TradeRouteOptionsBuilderEqualIslandNamesGetTheirKey` | `TradeRouteOptionsBuilderTests.cs` |
| AC4 | `TradeRouteFilterStationsMustAllBeStops` | `TradeRouteFilterTests.cs` |
| AC5 | `TradeRouteOptionsBuilderGoodsNamedOrderedAndCounted`, `TradeRouteOptionsBuilderEqualGoodNamesGetTheirGuid`; `TradeRouteFilterGoodsMustAllBeCarried`; `ProfileViewBuilderTradeRoutesHoldDistinctGoods` | `TradeRouteOptionsBuilderTests.cs`; `TradeRouteFilterTests.cs`; `ProfileViewBuilderTests.cs` |
| AC6 | `TradeRoutesWithoutGoodsShowsNoGoodsField`, `TradeRoutesChosenGoodKeepsGoodsField` | `TradeRoutesFilterTests.cs` |
| AC7 | `TradeRoutesFiltersCombineAndKeepOrder` | `TradeRoutesFilterTests.cs` |
| AC8 | `PageNamesFilteredTradeRoutesSummaryGivesBothCounts`; `TradeRoutesFilteredSummaryFollowsFilter` | `PageNamesTests.cs`; `TradeRoutesFilterTests.cs` |
| AC9 | `TradeRoutesWithoutFilterRendersSummaryAndTableUnchanged` (against `PageNames.TradeRoutesSummary` and a `TradeRoutesTable` rendered alone), with the existing `TradeRoutesTests` unchanged | `TradeRoutesFilterTests.cs` |
| AC10 | `TradeRoutesNoMatchShowsTextAndResetRestoresList` | `TradeRoutesFilterTests.cs` |
| AC11 | `TradeRoutesNewMessageUpdatesOptionsAndKeepsFilters`, `TradeRoutesVanishedValueStaysChosenAndAppliesAgain` | `TradeRoutesFilterTests.cs` |
| AC12 | `TradeRoutesOtherProfileClearsFilters` (another address; the newest profile), `TradeRoutesFilterLeavesAddressUnchanged` | `TradeRoutesFilterTests.cs` |
| AC13 | `RouteFilterMatcherFindsByTextExactFirst`, `RouteFilterMatcherCapsShownOptions`; `RouteFilterFieldTypedTextNarrowsOptions` | `RouteFilterMatcherTests.cs`; `RouteFilterFieldTests.cs` |
| AC14 | `RouteFilterFieldMarkupNameShownAsText`, `TradeRoutesMarkupNamesShownAsTextWhenFiltered` | `RouteFilterFieldTests.cs`; `TradeRoutesFilterTests.cs` |
| AC15 | `RouteFilterFieldKeyboardChoosesAndNamesControls`; `TradeRoutesLanguageSwitchKeepsFilters`, `TradeRoutesStatusMessageFollowsFilter`; new rows of the existing texts test | `RouteFilterFieldTests.cs`; `TradeRoutesFilterTests.cs`; `UiTextsTests.cs` |
| AC16 | `TradeRoutesFilterChangeReadsNothingAndKeepsOptions` (`FakeProfileStateSource.Reads`, `TradeRoutesProbe.Builds`) | `TradeRoutesFilterTests.cs` |
| AC17 | `TradeRoutesHiddenHighlightReturnsWithoutScroll` (one `censio.scrollToElement` call over filter, no match and reset) | `TradeRoutesFilterTests.cs` |
| AC18 | manual: the Dev measures as task 7 says and reports commands and output; the Reviewer compares them with `web-trade-routes.md` | — |

## Approach

**View.** With no shown island, `ProfileViewBuilder` gives each `TradeRouteView` the distinct product GUIDs of its stations
(loads, then unloads, in station order, without 0) and `TradeRoutesView` one `GoodsItem` per distinct GUID, made by
`GoodsViewBuilder.CreateItem`, which becomes public for it. The island page's view keeps both empty.

**Options.** `TradeRouteOptionsBuilder.Build` derives the three lists from the view for a language. An option holds its key,
its name in both languages (key or GUID already appended where names are equal in that language, so a language switch
renames a chosen value), its icon and its number of routes. A route counts once per option. One private generic helper
appends the suffix for stations and goods.

**Matching.** `RouteFilterMatcher.Find` normalizes the text with `GoodsMatcher.Normalize`, compares ordinally without letter
case, puts options whose text equals the typed text first, keeps the order of the others and returns at most 100 with the
number of matches. Goods match in both languages, folders and stations in the shown one.

**Filter.** `TradeRouteFilter` holds the chosen options of each field. `Apply` returns the given list itself while nothing
is chosen; otherwise the routes with the chosen folder (ordinal), every chosen station and every chosen good, in the given
order. `Refresh` replaces each chosen option by the one of the same key in new options and keeps the old one when there is
none (E2).

**Page.** `TradeRoutes` keeps the filter, the options and what they were built from (the `TradeRoutesView` by reference and
the language), as `GoodsSearch.GetMatch` does, and calls `Refresh` right after building. `OnShown` drops the options when
the routes differ, and clears the filter when a view of another profile is shown (it remembers the last profile).
The filter row has the profile as its `@key`, so typed texts go with the profile. The page renders the summary and the table
from `Apply`'s result. `AddressScroll` moves out of the table branch to stand after it while the set has routes, its target
still taken from all routes, so a list that returns never scrolls again.

**Field.** `RouteFilterField` wraps `MudAutocomplete` with `Value` always `null`, `Strict` and `CoerceText` off, `MaxItems`
`null` (the matcher caps), `DebounceInterval` 300, `MaxLength` `GoodsMatcher.MaxTextLength`, outlined, and
`AdornmentAriaLabel` set to the label (fact 8). A choice adds the option unless it is chosen already, or replaces it when
`IsSingle`, then empties the field; the `null` of fact 6 is ignored. Removing a value focuses the field, because the pressed
button is gone.

**Layout.** One wrapping flex row (`mt-4`, gap 8 by 16 pixels) between summary and table: `Folder`, `Stations`, `Goods`, each
at most 360 pixels wide, then the text button `Reset filters` while a filter is set, then the hidden status message. Labels
reuse `ColumnFolder`, `ColumnStations` and `GoodsEntry`. An option shows the icon (goods, 24 pixels), the name, and the count at
the right end; long names wrap. Below its field each chosen value is a list item with its name and a small clear button named
`Remove <name>` / `<name> entfernen`. The no-match text is a `<p class="mt-4" aria-hidden="true">` in place of the table. The
reset empties the filter and the typed texts, and focuses the `Folder` field.

**Bounds.** Rendered options: 100 per field, observed through the rendered `role="option"` elements. Builds of the options:
one per view and language, observed through the overridable `BuildOptions`.

Early draft PR: no

## Options considered

Records 0139 and 0140 hold the alternatives with why they lost: sub-folder matching (the issue's proposal), any-of matching,
filters in the address, a filter through the page reader, `MudSelect`, an own list box, `MudChip`. Beyond them:

- **Goods on each `TradeRouteStop`** — keeps the direction and the station; no criterion needs them, and the island page's
  view would grow too.
- **Options built with the view in `ProfileViewBuilder`** — no cache in the page; but the builder knows no language, so both
  orders would be kept.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `TradeRouteView`, `TradeRoutesView`, `ProfileViewBuilder`, `GoodsViewBuilder` | the goods in the page's view |
| `Censio.Server` | `RouteFilterOption`, `RouteFilterMatch`, `RouteFilterMatcher`, `TradeRouteFilterOptions`, `TradeRouteOptionsBuilder`, `TradeRouteFilter` | new, one file each |
| `Censio.Server` | `PageNames`, `UiTexts` | filtered summary, count text, new texts |
| `Censio.Server` | `Components/RouteFilterField.razor`, `.razor.cs` | new |
| `Censio.Server` | `Components/Pages/TradeRoutes.razor`, `.razor.cs`, `wwwroot/css/censio.css` | filter row, caches, styles |

`TradeRoutesTable` and `AddressScroll` stay as they are.

## Signatures (for the Dev's skeleton)

All in Censio.Server, every type and member public unless stated; properties are written `Name: Type`. The properties of the
two views and of the filter default to an empty list, so existing initializers compile; the others are required and init-only,
except where a default or a setter is named. TKey is constrained to notnull everywhere.

- On the existing view types: `TradeRouteView.Goods: IReadOnlyList<int>`, `TradeRoutesView.Goods: IReadOnlyList<GoodsItem>` (init-only).
- In the goods view builder, private today: `static GoodsItem CreateItem(int productGuid, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)`
- `RouteFilterOption<TKey>`, a sealed class: `Key: TKey`, `Name: ShownName`, `IconReference: string?` (optional), `RouteCount: int`
- `RouteFilterMatch<TKey>`, a sealed class: `Shown: IReadOnlyList<RouteFilterOption<TKey>>`, `Count: int`
- `RouteFilterMatcher`, a static class: `MaxShown: int` (constant 100), `static RouteFilterMatch<TKey> Find<TKey>(IReadOnlyList<RouteFilterOption<TKey>> options, string? text, UiLanguage language, bool matchesBothLanguages)`
- `TradeRouteFilterOptions`, a sealed class: `Folders: IReadOnlyList<RouteFilterOption<string>>`, `Stations: IReadOnlyList<RouteFilterOption<IslandKey>>`, `Goods: IReadOnlyList<RouteFilterOption<int>>`
- `TradeRouteOptionsBuilder`, a static class: `static TradeRouteFilterOptions Build(TradeRoutesView routes, UiLanguage language)`
- `TradeRouteFilter`, a sealed class: the same three properties with setters, `IsSet: bool` (getter only), `void Clear()`, `void Refresh(TradeRouteFilterOptions options)`, `IReadOnlyList<TradeRouteView> Apply(IReadOnlyList<TradeRouteView> routes)`
- In the page names: `static TradeRoutesSummaryView FilteredTradeRoutesSummary(IReadOnlyList<TradeRouteView> listed, int total, UiLanguage language)`, `static string FilteredTradeRoutesCount(int listed, int total, UiLanguage language)`; both summaries share a private helper.
- In the texts, required strings, English / German:
  - `ResetFilters`: "Reset filters" / "Filter zurücksetzen"
  - `RemoveFilterFormat`: "Remove {0}" / "{0} entfernen"
  - `NoRouteMatches`: "No trade route matches the filters." / "Keine Handelsroute passt zu den Filtern."
  - `ShowingOptionsFormat`: "Showing {0} of {1}." / "{0} von {1} angezeigt."
  - `NoOptionMatches`: "No matches." / "Keine Treffer."
  - `FilteredFigureFormat`: "{0} of {1}" / "{0} von {1}"
  - `FilteredRoutesFormat`: "{0} of {1} trade routes" / "{0} von {1} Handelsrouten"
  - `FilteredRoutesOneFormat`: "{0} of {1} trade route" / "{0} von {1} Handelsroute"
  - `FilteredSummaryFormat`, `FilteredSummaryOneFormat`: the two before, followed by ", {2} with problems or lost ships." / ", {2} mit Problemen oder verlorenen Schiffen."
- `RouteFilterField<TKey>`, a sealed partial Razor component: parameters `Label: string`, `Options: IReadOnlyList<RouteFilterOption<TKey>>`, `Chosen: IReadOnlyList<RouteFilterOption<TKey>>`, `ChosenChanged: EventCallback<IReadOnlyList<RouteFilterOption<TKey>>>`, `IsSingle: bool`, `MatchesBothLanguages: bool`; cascading `Language: UiLanguage`, `Texts: UiTexts`; methods `Task FocusAsync()`, `Task EmptyAsync()`
- On the page, protected: `virtual TradeRouteFilterOptions BuildOptions(TradeRoutesView routes)`

The skeleton holds the texts, the CSS and the empty defaults for real; the page's markup changes with the implementation only, so
the existing page tests stay green on the skeleton.

## Test files

All in `tests/Censio.Server.Tests/`: new `TradeRouteOptionsBuilderTests.cs`, `RouteFilterMatcherTests.cs`,
`TradeRouteFilterTests.cs`, `RouteFilterFieldTests.cs`, `TradeRoutesFilterTests.cs` (the page's concern *Filter*) and the double
`TradeRoutesProbe.cs`, the page counting its option builds as `GoodsSearchProbe` counts matches; extended
`ProfileViewBuilderTests.cs`, `PageNamesTests.cs`, `UiTextsTests.cs`. A test that opens a list renders a `MudPopoverProvider`
from the same context first and finds the options there (fact 9).

Existing test code that calls a changed signature: none.

Files no unit test can cover: none (the CSS is not counted).

## Areas

- `docs/areas/web-trade-routes.md (+650 words)`: a section *Filters*; the statements named below; the measurements.
- `docs/areas/web-pages.md (+15 words)`: what the trade-routes page keeps.
- `docs/areas/web-ui.md (+15 words)`: the focus ring exception.

## Documentation updates

The Dev writes these against the code as built, except where an owner is named:

- `docs/areas/web-trade-routes.md`: *Scope*; the layout bullet (the table is no longer 16 pixels below the figures but below
  the filter row); the summary bullet (figures and sentence while a filter is set); the table bullet (which routes are
  listed); *Links and highlight* (a hidden route, no second scroll); *Limits and errors*, first bullet (the view also holds the
  goods of each route); *Memory* (the re-measured rows for this page, the three times, the accepted risk); *Related decisions*
  (0139, 0140); the new section, with the open list that keeps its options (0140).
- `docs/areas/web-pages.md`: in the bullet "The balance page keeps at most 500 rows", the trade-routes page's part.
- `docs/areas/web-ui.md`: *Focus ring*, "is the exception" becomes the search field and the filter fields. Its text table
  leaves data pages' texts to their area documents: no edit.
- `docs/areas/README.md`: the row of web-trade-routes names the filters.
- `docs/USER_GUIDE.md`: the entries *Trade routes* and *Handelsrouten*: the three filters, that several stations or goods must
  all match, that a folder lists exactly its own routes, the reset, and that a reload shows all routes.
- `README.md`: "trade routes" / "Handelsrouten" in *Live and history* / *Live und Verlauf*: filtered by folder, station and good.
- `docs/UNIT_TESTS.md (Test doubles +25 words)`: `TradeRoutesProbe` (owner: the Tester).
- `.squad/project.md (+0 words)`: `RouteFilterField` beside `TradeRoutesTable` in *Logging and showing external data*, and
  `RouteFilterMatcher` beside `GoodsMatcher` in *Parsing of external input*; the Dev reports the text, the orchestrator writes it.

`docs/ARCHITECTURE.md` says nothing about the controls of a page: no edit. The repository keeps no changelog.

## Architecture check

No guarantee of `.squad/project.md` is touched: no route, listener, stored data, contract message or outbound call changes.
The page still keeps only a derived view and holds no reference to the profile's state.

## Security considerations

- [x] Limits on parsed input: the typed text is cut on the server to 100 UTF-16 code units after trimming
  (`GoodsMatcher.Normalize`), whatever the browser sends; it is decoded text, no bytes.
- [x] Exceptions that reach the user: none; a vanished or repeated choice is no error.
- Names are rendered by Razor as text, in options, chosen values and `aria-label` attributes, never as `MarkupString`.
- Filters and typed texts reach no address, cookie, log or database.
- Accepted risk, as for the goods search: anyone who reaches the port can make the server search the options of a set at the
  contract's bounds with each typed text. The area document states the measured time.

## Decision records

- `docs/decisions/0139-trade-routes-filtered-in-the-open-page-by-exact-folder-and-all-chosen-stations-and-goods.md` (Proposed)
- `docs/decisions/0140-filter-fields-on-mudblazors-autocomplete-with-100-options-and-own-chosen-values.md` (Proposed)

## Out of scope / follow-ups

As *Out of scope* of the spec; no follow-up issue.
