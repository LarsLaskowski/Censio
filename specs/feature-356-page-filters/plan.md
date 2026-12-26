# Plan: Filters on the goods balance, efficiency and economics pages

Source: Issue #356 | [spec.md](spec.md)
Tier: standard — new page behavior through the existing page read; no security control is created, changed or removed.
Security areas touched: Network exposure (what a request to the three data pages costs), Parsing of external input (`RouteFilterMatcher`, reached from three more pages, unchanged), Logging and showing external data (`ProfileViewBuilder`, `PageNames`, `RouteFilterField`, the three pages and their builders)
Plan size: three pages with 18 criteria, 9 new types with full signatures and tests named per page.

## Problem / root cause

See [spec.md](spec.md), *Problem*.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | All three builders cut to 500 rows before the page sees them; `RowCount` counts the rows before the cut | `RegionBalanceBuilder`, `RegionEfficiencyBuilder`, `RegionEconomicsBuilder` (`MaxRows`, `Take`) | confirmed |
| 2 | A changed `RegionRequest` during a running read discards that read's result and reads again, so only the last choice is shown; the old view stays, because `IsShownViewStale` compares only profile, island, session and goods | `DataPageBase.ReadOnceAsync`, `LoadAsync`, `IsShownViewStale` | confirmed |
| 3 | `RegionPageRequest` is a record, so a filter member that is a class compares by reference: the page must hand out one instance per choice | `RegionPageRequest.cs`, `DataPageBase.ReadOnceAsync` (`RegionRequest != region`) | confirmed |
| 4 | `ClearDetails` runs once per new address, before the read of that address, and no region page of this change overrides it | `DataPageBase.OnParametersSetAsync`; search for `ClearDetails` | confirmed |
| 5 | For a held profile the read ends without a render of `Loading…` in between, so a field survives a change of region unless its key changes | `DataPageBase.ReadOnceAsync`, `PageReader.ReadAsync` (returns without waiting) | confirmed |
| 6 | `RouteFilterField` empties itself, and moves the focus after a removal, only once `ChosenChanged` has completed; with a read behind it a text typed meanwhile would be lost | `RouteFilterField.ChooseAsync`, `RemoveAsync` | confirmed |
| 7 | A failed read ends in `PageMode.Failed` with the text of E8 | `DataPageBase.ShowRead`, `StatusText`; `UiTexts.ReadFailed` | confirmed |
| 8 | The profile the fake source does not hold is read through `ReadProfileStateAsync`, which counts and can be held back | `FakeProfileStateSource.Reads`, `HoldNextRead` | confirmed |
| 9 | The records 0074, 0122 to 0126, 0139 and 0140 are released and stay unedited | `git ls-tree v1.2.0 docs/decisions/` lists 0140 last; `git ls-remote --tags origin` | confirmed |
| 10 | The existing files the change edits carry no analyzer diagnostic | to verify: *Analyzer gate* after the skeleton, by the orchestrator (step 4). A finding outside the changed lines goes to the Code Officer | unverified |
| 11 | A database read blocks the thread that starts it: `Microsoft.Data.Sqlite` 11.0.1 has no async override of open or row read, so the base classes run them synchronously; on the circuit the page would neither show the choice nor empty the field until the read ends | the assembly holds no `OpenAsync` or `ReadAsync`; `StoreAccess.ReadAsync`; the comment in `DataPageBase.ReadGroupsAsync`, which uses `Task.Run`; `FakeProfileStateSource.BlocksCaller` | confirmed |
| 12 | Build time, search time, and the memory of the view and of an open tab with the offered values at the contract's bound | to verify: the measurement of AC16, by the Tester (step 6, group G3) | unverified |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `RegionBalanceBuilderFilterStatusesListOnlyThoseGoods`, `RegionBalanceBuilderFilterOffersThreeStatusesWithCounts` (a status with 0 goods); `RegionBalanceFilterStatusListsGoods` (both languages) | `RegionBalanceBuilderFilterTests.cs`, `RegionBalanceFilterTests.cs` |
| AC2 | `RegionBalanceBuilderFilterGoodsAndStatusNarrowTogether`, `RegionBalanceBuilderFilterOffersGoodsPastLimit`; `RegionBalanceFilterGoodOptionsShowNoCount` | `RegionBalanceBuilderFilterTests.cs`, `RegionBalanceFilterTests.cs` |
| AC3 | `RegionEfficiencyBuilderFilterGoodsKeepIslandsAndRegion`, `RegionEconomicsBuilderFilterGoodsKeepIslandsAndTotal` | `RegionEfficiencyBuilderFilterTests.cs`, `RegionEconomicsBuilderFilterTests.cs` |
| AC4 | `RegionEfficiencyBuilderFilterIslandsNarrowBothTables`, `RegionEconomicsBuilderFilterIslandsNarrowBothTables`; `RegionEfficiencyFilterIslandShowsItsRows`, `RegionEconomicsFilterIslandShowsItsRows` | builder files, `RegionEfficiencyFilterTests.cs`, `RegionEconomicsFilterTests.cs` |
| AC5 | `RegionEfficiencyBuilderFilterOffersAllValuesWithCounts`, `RegionEconomicsBuilderFilterOffersAllValuesWithCounts` (over 500 rows, one filter set: the counts stay) | the two builder files |
| AC6 | `Region…BuilderFilterFindsRowPastLimit`, `Region…BuilderFilterCutsMatchesToLimit` per builder; `RegionBalanceFilterCutLineCountsMatches`, `RegionEfficiencyFilterCutLineCountsMatches`, `RegionEconomicsFilterCutLineCountsMatches` | all six files above |
| AC7 | `RegionFilterBarRemoveAndResetWiden`, `RegionFilterBarResetFocusesFirstField` (status, good), `RegionFilterBarWithoutChoiceShowsNoReset`, `RegionFilterBarResetEmptiesTypedText` | `RegionFilterBarTests.cs` |
| AC8 | `RegionBalanceFilterStaysAcrossTickCatalogAndLanguage`, `RegionEfficiencyFilterStaysAcrossTickCatalogAndLanguage`, `RegionEconomicsFilterStaysAcrossTickCatalogAndLanguage` | the three page files |
| AC9 | `RegionBalanceFilterUnlistedGoodStaysChosen`, `RegionEfficiencyFilterMissingIslandStaysChosen`, `RegionEconomicsFilterStaysAcrossTickWithoutValues` | the three page files |
| AC10 | `RegionBalanceFilterWithoutMatchShowsText`, `RegionEfficiencyFilterWithoutMatchKeepsIslands`, `RegionEconomicsFilterWithoutMatchKeepsIslands`, `RegionBalanceFilterAbsentWithoutListedGoods`, `RegionEfficiencyFilterAbsentWithoutValues` | the three page files |
| AC11 | `RegionFilterOptionsArrangeAppendsKeyToEqualNames`, `RegionFilterOptionsArrangeOrdersByShownName`; `RegionFilterBarGoodFoundByBothNames` | `RegionFilterOptionsTests.cs`, `RegionFilterBarTests.cs` |
| AC12 | `RegionEfficiencyFilterBlockingReadShowsChoiceAndEarlierResult` (while blocked: choice shown, field empty, earlier rows, cut line and status message), `RegionEfficiencyFilterChangedDuringBlockingReadShowsLastChoice`; both with `BlocksCaller` set, the real source's behavior | `RegionEfficiencyFilterTests.cs` |
| AC13 | `RegionEconomicsFilterOtherRegionClears`, `RegionEconomicsFilterOtherProfileClears` (held profiles, a typed text too), `RegionEconomicsFilterLeavesAddress` | `RegionEconomicsFilterTests.cs` |
| AC14 | `PageNamesFilteredGoodsTexts`, `PageNamesFilteredRowsTexts` (0, 1 and more, both languages); `UiTextsRegionFilterTextsMatchSpec`; `RegionBalanceFilterStatusMessageOnlyWhileSet` | `PageNamesTests.cs`, `UiTextsTests.cs`, `RegionBalanceFilterTests.cs` |
| AC15 | the `…CutsMatchesToLimit` tests; `RegionFilterOptionsBuilderOneOptionPerValue`; `RegionFilterBarMarkupNameShownAsText`; retained memory, written by the Tester in step 6: `ProfileViewBuilderFilteredBalanceHoldsNoState`, `ProfileViewBuilderFilteredEfficiencyHoldsNoState`, `ProfileViewBuilderFilteredEconomicsHoldsNoState` (filter set, values offered, view held: state and tick are collected), `RegionEfficiencyFilterAfterUpdateKeepsNoEarlierOptions` | builder files, `RegionFilterOptionsBuilderTests.cs`, `RegionFilterBarTests.cs`, `ProfileViewBuilderTests.cs`, `RegionEfficiencyFilterTests.cs` |
| AC16 | manual: the Tester, measurement on a Release build in a scratch worktree (step 6, group G3); the Reviewer compares the area documents with the reported figures (step 8) | — |
| AC17 | `RegionEfficiencyFilterFailedReadShowsReloadText` | `RegionEfficiencyFilterTests.cs` |
| AC18 | `RegionEfficiencyFilterChangeReadsOnce` (unheld: one more read; held: none), `RegionEfficiencyFilterTypingReadsNothing`; `RouteFilterFieldEmptiesWhileChoiceIsHandled` | `RegionEfficiencyFilterTests.cs`, `RouteFilterFieldTests.cs` |

## Approach

**Read.** A choice builds a new `RegionFilter` (keys only) that travels in `RegionPageRequest`, as the workforce cell does; `PageReader` is unchanged. `DataPageBase.ReadAgainAsideAsync` marks the next read of the page to run through `Task.Run`, as `ReadGroupsAsync` does (fact 11), held profile or not; a new address clears the mark. The one call of the reader in `ReadOnceAsync` moves into a private helper that takes the mark, so that method does not grow. Every other read stays on the circuit, which keeps fact 5. The builders collect all rows as today, compute every sum and every option from all of them, then keep the matching rows, count them and cut to 500. An empty set of a field lets everything pass; values of a field are alternatives, fields combine. The table of islands keeps the islands `ListsIsland` accepts.

**View.** `RowCount` becomes the matching rows before the cut. The new `Filter` of each view says whether the read was filtered, the rows without a filter, and the options. Everything shown about the result (tables, cut line, text without a match, status message) comes from the view, never from the choices, which gives E6. `NoBalance` now depends on `Filter.TotalCount` being 0, not on `Rows.Count`.

**Options.** The view holds them as finished lists, never as a query over the tick or the accumulators, unordered and with both names; `Arrange(language)` orders them and appends keys. The arranging and refreshing code moves out of `TradeRouteOptionsBuilder` (`Arrange`, `EqualNames`, `WithKey`, with the key texts of islands and goods) and `TradeRouteFilter` (`Replace`) into the internal `RouteFilterOptionLists`, used by both pages; the trade routes behavior and its tests stay. Statuses keep the order of `BalanceStatus` and are offered with 0 too. The options of the balance are its listed goods; of the other two, all goods and all islands with entries.

**Page.** `FilteredRegionPageBase` is the shared home of the page state: the choices, the current `RegionFilter` (one instance until the next choice), `RegionRequest` with it, `ApplyFilterAsync` (new filter, then `ReadAgainAsideAsync`) and `ClearDetails`, which clears both for every new address. `RegionFilterBar` is the shared home of the markup: the fields with options (`Status`, `Goods`, `Islands`, in this order; a field without options is absent), `Reset filters` while a choice is set, and the visually hidden `role="status"` element. It arranges the options when their instance or the language changes and then refreshes the names of the choices. Input ids: `status-filter`, `good-filter`, `island-filter`. Each page renders it with `@key` on its `AddressKey`, so typed text goes with the address (fact 5).

**Field.** `ChooseAsync` and `RemoveAsync` start `ChosenChanged`, then empty or focus the field, then await the started call, so a waiting read delays neither and its exception is still seen. The trade routes callback completes at once, so nothing changes there. `HidesCount` leaves the number out of the options (goods on the balance). `RouteCount` keeps its name; its documentation says "routes or rows".

**Layout.** The bar takes the classes `censio-route-filters mt-4 mb-4`, no new style. Balance: after the as-of line, before the table. Efficiency and economics: after the line of the region, before the table of islands. The text without a match is a paragraph with `aria-hidden="true"` in place of the table of goods, as on the trade routes page. The table of islands is left out when it has no row. The cut line stays last.

Early draft PR: no

## Options considered

1. **A filter in the page's read, applied before the cut** (chosen) — finds every row and keeps the 500-row bound; costs one read per change.
2. **Filtering the 500 rows the page holds**, as the trade routes page does (record 0139) — no read; misses rows past the cut, against S6.
3. **All rows in the view, cut on rendering** — no read per change; up to 524,288 rows per tab, against record 0074.
4. **Offered values read only when a field is first used** — a smaller view for idle tabs; needs a read before the list opens (spec, *Open questions*).
5. **The read of a filter change on the circuit**, as the workforce page — less code; the page freezes during a database read, against E6.

More: record 0149.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `RegionFilter`, `RegionFilterOptions`, `RegionFilterView`, `RegionFilterOptionsBuilder`, `RegionFilterChoices`, `RouteFilterOptionLists` | new |
| `Censio.Server` | `RegionBalanceBuilder`, `RegionEfficiencyBuilder`, `RegionEconomicsBuilder` and their views, `RegionPageRequest`, `ProfileViewBuilder` | filter in, result and options out |
| `Censio.Server` | `Components/RegionFilterBar.razor(.cs)`, `Components/Pages/FilteredRegionPageBase.cs` | new |
| `Censio.Server` | `RegionBalance.razor`, `RegionEfficiency.razor`, `RegionEconomics.razor` with code-behind | base class, bar, texts |
| `Censio.Server` | `RouteFilterField`, `TradeRouteFilter`, `TradeRouteOptionsBuilder`, `RouteFilterOption` | as in *Approach* |
| `Censio.Server` | `UiTexts`, `PageNames` | new texts |

## Signatures (for the Dev's skeleton)

Group G1, in `Censio.Server`:

- `public sealed class RegionFilter`
  - `public static RegionFilter None { get; }`
  - `public required IReadOnlySet<BalanceStatus> Statuses { get; init; }`
  - `public required IReadOnlySet<int> Goods { get; init; }`
  - `public required IReadOnlySet<IslandKey> Islands { get; init; }`
  - `public bool IsSet { get; }`
  - `public bool ListsStatus(BalanceStatus status)`
  - `public bool ListsGood(int productGuid)`
  - `public bool ListsIsland(IslandKey island)`
- `public sealed class RegionFilterOptions`
  - `public required IReadOnlyList<RouteFilterOption<BalanceStatus>> Statuses { get; init; }`
  - `public required IReadOnlyList<RouteFilterOption<int>> Goods { get; init; }`
  - `public required IReadOnlyList<RouteFilterOption<IslandKey>> Islands { get; init; }`
  - `public RegionFilterOptions Arrange(UiLanguage language)`
- `public sealed class RegionFilterView`
  - `public required bool IsSet { get; init; }`
  - `public required int TotalCount { get; init; }`
  - `public required RegionFilterOptions Options { get; init; }`
- `public static class RegionFilterOptionsBuilder`
  - `public static RegionFilterOptions ForBalance(IEnumerable<KeyValuePair<BalanceStatus, int>> statuses, IEnumerable<int> products, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)`
  - `public static RegionFilterOptions ForRows(IEnumerable<KeyValuePair<int, int>> goods, IEnumerable<KeyValuePair<IslandView, int>> islands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)`
- `RegionPageRequest`: `public RegionFilter Filter { get; init; }`, by default `RegionFilter.None`
- `RegionBalanceView`, `RegionEfficiencyView`, `RegionEconomicsView`: `public required RegionFilterView Filter { get; init; }`
- Each of the three builders gets an overload with the filter last; the present one calls it with `RegionFilter.None`:
  - `public static RegionBalanceView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, RegionFilter filter)`
  - `public static RegionEfficiencyView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, RegionFilter filter)`
  - `public static RegionEconomicsView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, RegionFilter filter)`

The skeleton's builders keep today's body, ignore the filter and set `Filter` to an unset view with a total of 0 and empty lists: a throwing body would break existing tests. `RegionFilter.None` is real.

Group G2, in `Censio.Server`:

- `public sealed class RegionFilterChoices`
  - `public IReadOnlyList<RouteFilterOption<BalanceStatus>> Statuses { get; set; }`
  - `public IReadOnlyList<RouteFilterOption<int>> Goods { get; set; }`
  - `public IReadOnlyList<RouteFilterOption<IslandKey>> Islands { get; set; }`
  - `public bool IsSet { get; }`
  - `public void Clear()`
  - `public void Refresh(RegionFilterOptions options)`
  - `public RegionFilter ToFilter()`
- `public sealed partial class RegionFilterBar`
  - `public RegionFilterOptions Options { get; set; }`
  - `public RegionFilterChoices Choices { get; set; }`
  - `public string Message { get; set; }`
  - `public EventCallback Changed { get; set; }`
- `public abstract class FilteredRegionPageBase : RegionPageBase`
  - `protected RegionFilterChoices Choices { get; }`
  - `protected Task ApplyFilterAsync()`
- `DataPageBase`: `protected Task ReadAgainAsideAsync()`
- `RouteFilterField<TKey>`: `public bool HidesCount { get; set; }`
- `PageNames`: `public static string FilteredGoods(int listed, int total, UiLanguage language)` and `public static string FilteredRows(int listed, int total, UiLanguage language)`, the text of E1 when nothing is listed
- `UiTexts`: `public required string NoFilteredGood { get; init; }`, `public required string NoFilteredRow { get; init; }`, `public required string FilteredGoodsFormat { get; init; }`, `public required string FilteredGoodsOneFormat { get; init; }`, `public required string FilteredRowsFormat { get; init; }`, `public required string FilteredRowsOneFormat { get; init; }`, with their real texts in the skeleton

The skeleton's bar renders nothing, and the three pages keep their base class until step 6, so existing page tests stay green. The internal type of the shared arranging code is part of the implementation.

## Test files

All in `tests/Censio.Server.Tests/`. New: `RegionBalanceBuilderFilterTests.cs`, `RegionEfficiencyBuilderFilterTests.cs`, `RegionEconomicsBuilderFilterTests.cs`, `RegionFilterOptionsTests.cs`, `RegionFilterOptionsBuilderTests.cs`, `RegionFilterBarTests.cs`, `RegionBalanceFilterTests.cs`, `RegionEfficiencyFilterTests.cs`, `RegionEconomicsFilterTests.cs`. Extended: those of `RouteFilterField`, `PageNames`, `UiTexts`, `ProfileViewBuilder`. `RegionEfficiencyProbe.cs`: the real page that also gives its shown view, as `GoodsSearchProbe`; the test of the earlier options follows `GoodsSearchResultAfterListKeepsNoEarlierView`, its extra render included. Opening a field and choosing an option by name is one shared helper in `PageTestHost.cs` for the three page files, modeled on `OpenAsync` and `ChooseAsync` of `TradeRoutesFilterTests`.

Existing test code that calls a changed signature: none (the present `Build` overloads stay). A page test that counts elements the bar adds is adapted by the Tester.

Files no unit test can cover: none.

## Areas

- `docs/areas/web-filters.md` (new, about 900 words): area `web-filters`, "The filters of the goods balance, efficiency and economics pages: fields, offered values and their numbers, combination, the cut, texts, lifetime, the read per change, memory and measured cost"; its row in `docs/areas/README.md`.
- `docs/areas/web-balance.md` (+130 words)
- `docs/areas/web-efficiency.md` (+130 words)
- `docs/areas/web-economics.md` (+130 words)
- `docs/areas/web-pages.md` (+15 words)
- `docs/areas/web-ui.md` (+30 words)
- `docs/areas/web-goods.md` (+15 words)

## Documentation updates

All by the Dev, in group G3, after the Tester's measurement.

- `docs/areas/web-filters.md`: field behavior by link to *Filters* of `web-trade-routes.md`, stating only what differs (any instead of all, statuses, no number on the balance's goods, focus). Then N2 to N8, the measured figures per page (build, search, view, open tab after the first render and after two live updates), that a filter change reads off the circuit, and that every new address clears the filters, another session of the same region included.
- `web-balance.md`, `web-efficiency.md`, `web-economics.md`: the bar in "Top to bottom"; *Order and rows* (`<n>` counts the matching rows, the 500 are chosen among them); *Texts*; *Limits and errors* (what the view keeps, "keeps at most 500 rows plus …", "Names and icons are resolved for the kept rows only", when the build runs: also once per filter change; the measured cost replaced); a link to record 0149; "filters … not offered" removed from the efficiency's and economics' *Not here*.
- `web-pages.md`, *Reads and memory*: the sentence on what each page keeps names the offered values with a link. The document is at its limit (4,969 words by the check's count): not more than 15 words added.
- `web-ui.md`: the focus-ring exception, and the list of documents that hold page texts.
- `web-goods.md`, *Memory*: no longer "Only this page keeps the goods".
- `docs/areas/README.md`: the new row; the rows of the three pages point to web-filters.
- `docs/USER_GUIDE.md`, English and German: the entries *Goods balance*, *Efficiency*, *Economics*: the fields, any of several values, all rows searched, reload clears; the difference to *Trade routes*.
- `README.md`, *Region analysis*, English and German: "filtered by status, good and island".
- `.squad/project.md` (+6 words), written by the orchestrator from the Dev's text: *Logging and showing external data* names `RegionFilterBar`, `RegionFilterOptionsBuilder`, `FilteredRegionPageBase` and links web-filters; *Network exposure* links web-filters.
- `docs/UNIT_TESTS.md` (Test doubles +20 words), by the Tester: `RegionEfficiencyProbe`.
- `docs/ARCHITECTURE.md`: none; it says nothing about filters.

## Architecture check

Kept: a view of at most 500 rows without profile state and gated reads (record 0074), the routes and the access without login. Changed and recorded in 0149: the view also holds the offered values, a new accepted cost.

## Security considerations

- [x] Limits on parsed input: the typed text is cut to 100 UTF-16 code units after decoding, by the unchanged `GoodsMatcher.Normalize`; a choice is one of the server's own options, never a value the browser names.
- [x] Exceptions that reach a user: none; a failed read shows the fixed text of E8.

Blazor renders names and typed text as text. The pages and builders log nothing. The risks of N8 are accepted in record 0149; `SECURITY.md` already names the remedy.

## Decision records

- `docs/decisions/0149-region-pages-filtered-by-a-read-before-the-row-limit.md` (Proposed)

## Challenge

- M1 (a blocking read of a profile that is not held): accepted. A filter change reads off the circuit (*Approach*, *Read*; fact 11), so E6 and AC12 stay as they are, and the two tests of AC12 use a source that blocks its caller. `RouteFilterFieldEmptiesWhileChoiceIsHandled` stays: it tests the field alone with a pending callback, which the page now really gives it. The workforce page is unchanged.
- m1 (even goods in the fixture): accepted. Task 8 gives every good a delta that lists it and reports the number of offered goods.

## Security review

- B1 (no test of what a page retains): accepted. Four tests in the AC15 row; *Options* now demands finished lists.
- B2 (memory of an open tab not measured): accepted. Task 8 measures a rendered tab per page after the first render and after two live updates, by the method of `web-trade-routes.md`, *Memory*; the figure of the view alone stays, labelled.
- N1 (wording of the accepted risks): applied verbatim to record 0149.

## Out of scope / follow-ups

As in the spec; none.
