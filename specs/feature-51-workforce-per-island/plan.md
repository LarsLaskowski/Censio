# Plan: Workforce per island

Source: Issue #51 | [spec.md](spec.md)
Tier: security — the change adds a route reachable without login (`/profiles/{profile}/sessions/{session}/workforce`), which *Tiers* counts as network exposure.
Security areas touched: Network exposure (a new data page route without login); Logging and showing external data (workforce, island and good names from the tick and the catalog shown on the new page).

## Problem / root cause

Feature: see [spec.md](spec.md).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | Every tick entry carries a workforce map, GUID to int32 amount, ascending, at most 1,024 pairs, sign not checked | `ContractTickEntry.WorkforceAmounts` (`src/Censio.Contracts/ContractTickEntry.cs:73`); `ContractRules.CheckMap` (`ContractRules.cs:550-562`) checks count and order only; `docs/areas/contract.md:19,154` | confirmed |
| 2 | The game sends at most 3 pairs, never a negative amount, no GUID twice | `docs/protocol.md:82` | confirmed |
| 3 | The server stores the map and the held and read states carry it | `TickWriter.WorkforceKind` (`TickWriter.cs:17,270`), `TickReader.ReadPairsAsync` (`TickReader.cs:138-209`) | confirmed |
| 4 | The catalog names workforce GUIDs but builds no icon for them | `CatalogEntryKind.Workforce` (`src/Censio.Contracts/CatalogEntryKind.cs:23`); `docs/areas/game-catalog-icons.md`, *Entries* | confirmed |
| 5 | A good's name is resolved by GUID whatever the entry's kind, the other language's name filling a missing one, the fallback only without either | `PageNames.Good` and `Pick` (`src/Censio.Server/PageNames.cs:34-41, 252-271`) | confirmed |
| 6 | Region pages are built by `ProfileViewBuilder.Build` from a `RegionPageRequest(SessionGuid, Page)`, only for the page asked, from `RegionEntries.FirstEntries` | `ProfileViewBuilder.cs` (`BuildRegionPage`), `RegionEntries.cs:30-45`, `RegionPageRequest.cs` | confirmed |
| 7 | `DataPageBase` compares `RegionRequest` by value before it shows a read, and re-reads when it changed during the read; a shown view of the same region is kept (no `Loading…`) while a read runs | `DataPageBase.ReadOnceAsync` (`IsShownViewStale`, the check after `Reader.ReadAsync`) | confirmed |
| 8 | Reads of a held profile skip the gate, reads of a stored profile pass the one gate | `PageReader.ReadAsync` (`PageReader.cs`, `TryGetHeld` then `_gate.WaitAsync`) | confirmed |
| 9 | The island list's link line is `All regions · Goods balance · Efficiency · Economics` | `RegionIslands.razor:13`; `RegionIslandsTests.cs:164-165` | confirmed |
| 10 | A focus ring for every focusable control of the frame exists in CSS | `src/Censio.Server/wwwroot/css/censio.css:1` (`.censio-frame :focus-visible`) | confirmed |
| 11 | Islands are ordered by shown name (ordinal, case ignored), then key, by one helper | `PageNames.OrderIslands` (`PageNames.cs:147-155`) | confirmed |
| 12 | The fixture `long-session.jsonl` holds workforce pairs of GUID 0 with amount 0 (session 3245 islands 3, 5, 11, 13, 17, 33; session 6627 islands 2, 3, 6, 7, over all frames) and, in the latest tick (game time 1758108100), non-zero first-entry sums in session 3245's region for GUIDs 2181 (2,544), 2184 (2,076), 2185 (1,278), 2186 (997) | decoded by the Devil's Advocate (plan challenge); the AC1 fixture test computes its expectation from the tick and finds GUID 0 pairs generically | confirmed |
| 13 | `web-pages.md` has 4,474 words, `docs/areas/README.md` 2,846, `web-ui.md` 2,271 (merge base) | `plan-check.py`'s `base_words` | confirmed |
| 14 | No released record is edited: 0126 is new | `git ls-remote --tags origin` (latest `v1.0.0`); 0126 not on `main` | confirmed |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `PageReaderFixtureWorkforceGivesReplayedSums` | `tests/Censio.Server.Tests/PageReaderTests.cs` |
| AC1 | `RegionWorkforceBuilderBuildSumsFirstEntriesPerIslandAndRegion`, `RegionWorkforceBuilderBuildColumnsOnlyForNonZeroIslandSums`, `RegionWorkforceBuilderBuildOrdersColumnsByTotalThenGuid`, `RegionWorkforceBuilderBuildSumsBeyondInt32Range`, `RegionWorkforceBuilderBuildSumsNegativeAmountsAsTheyCome` | `tests/Censio.Server.Tests/RegionWorkforceBuilderTests.cs` |
| AC1 | `RegionWorkforceRenderOrdersIslandsByNameAndKey`, `RegionWorkforceRenderFormatsSumsWithGroupedThousands` | `tests/Censio.Server.Tests/RegionWorkforceTests.cs` |
| AC2 | `RegionWorkforceBuilderBuildIslandWithoutWorkforceGivesZeroRow` | `tests/Censio.Server.Tests/RegionWorkforceBuilderTests.cs` |
| AC2 | `RegionWorkforceRenderZeroCellShowsZeroAsPlainText` | `tests/Censio.Server.Tests/RegionWorkforceTests.cs` |
| AC3 | `RegionWorkforceBuilderBuildDrillDownListsNonZeroEntriesSummingToCell`, `RegionWorkforceBuilderBuildDrillDownCapsRowsAtMaxRows`, `RegionWorkforceBuilderBuildDrillDownNullForZeroOrUnshownCell` | `tests/Censio.Server.Tests/RegionWorkforceBuilderTests.cs` |
| AC3 | `RegionWorkforceSelectCellShowsDrillDown`, `RegionWorkforceSelectSameCellClosesWithoutRead`, `RegionWorkforceSelectOtherCellShowsOtherDrillDown`, `RegionWorkforceRenderNonZeroCellIsPressableButton`, `RegionWorkforceRenderZeroAndTotalCellsHaveNoButton`, `RegionWorkforceRenderShowsDrillDownCapLine` | `tests/Censio.Server.Tests/RegionWorkforceTests.cs` |
| AC4 | `RegionWorkforceRenderShowsHeadingRegionLineTableAndAsOf`, `RegionWorkforceRenderShowsWorkforceNamesAndFallbacks`, `RegionWorkforceRenderShowsMarkupNamesAsText`, `RegionWorkforceOtherSessionOfRegionShowsSameRegion` | `tests/Censio.Server.Tests/RegionWorkforceTests.cs` |
| AC4 | `PageNamesWorkforceTakesCatalogNameOtherLanguageOrFallback` | `tests/Censio.Server.Tests/PageNamesTests.cs` |
| AC4 | `PageAddressWorkforceLinkReturnsWorkforceAddress` | `tests/Censio.Server.Tests/PageAddressTests.cs` |
| AC4 | the existing link-line test of `RegionIslandsTests` (data rows lines 164-165), adapted to `… · Economics · Workforce` / `… · Wirtschaft · Arbeitskräfte` | `tests/Censio.Server.Tests/RegionIslandsTests.cs` |
| AC5 | `RegionWorkforceTickOfProfileUpdatesTableAndDrillDown`, `RegionWorkforceTickClosesDrillDownOfZeroOrUnshownCell`, `RegionWorkforceTickWithoutRegionThenRestoredKeepsDrillDownClosed`, `RegionWorkforceCatalogNoticeShowsNewNames`, `RegionWorkforceStoredIconAppearsInDrillDown`, `RegionWorkforceTradeRoutesNoticeOrOtherProfileLeavesPage` | `tests/Censio.Server.Tests/RegionWorkforceTests.cs` |
| AC6 | `RegionWorkforceRegionWithoutWorkforceShowsNoWorkforceText`, `RegionWorkforceRegionWithoutValuesShowsNoValuesText`, `RegionWorkforceStatusTextShowsRegionsHeading`, `RegionWorkforceAddressNamingNothingShowsNotFound`, `RegionWorkforceSelectionReadFailureShowsReloadText`, `RegionWorkforceSelectionAfterRegionGoneShowsNotFound`, `RegionWorkforceRenderShowsTypesCapLine` | `tests/Censio.Server.Tests/RegionWorkforceTests.cs` |
| AC6 | `UiTextsWorkforceTextsMatchSpec` | `tests/Censio.Server.Tests/UiTextsTests.cs` |
| AC7 | `PageReaderReadAsyncWithWorkforceRequestBuildsWorkforceOnly`, `PageReaderReadAsyncWithSelectedCellBuildsOneDrillDown` | `tests/Censio.Server.Tests/PageReaderTests.cs` |
| AC7 | `ProfileViewBuilderBuildWithWorkforceRequestHoldsWorkforceOnly`, `ProfileViewBuilderBuildWithOtherRegionPageHoldsNoWorkforce` | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs` |
| AC7 | `RegionWorkforceSelectionReadsThroughPageReader`, `RegionWorkforceAddressChangeToOtherRegionShowsOtherRegion` | `tests/Censio.Server.Tests/RegionWorkforceTests.cs` |
| AC7 | check: the Reviewer confirms that `RegionWorkforceBuilder` and `RegionWorkforce` take no logger and log nothing (N3), step 8 | — |
| AC8 | check: the Reviewer reads the English and the German workforce entry of `docs/USER_GUIDE.md` against AC8 (amounts as the game reports them per production entry, not a supply, not called a need), step 8 | — |

Test details the names leave open:

- The AC1 fixture test computes the expected sums from the replayed latest tick itself (first entry per good, per island of session 3245's region) and compares every island cell and `Region total`; it asserts at least one non-zero cell, 4 columns and no column of GUID 0, finding GUID 0 pairs generically rather than on named islands (fact 12).
- Builder fixtures follow the first-entry rule (`RegionEntries.FirstEntries` keeps one entry per product GUID and island): every entry of one island has its own product GUID, except in one row of `RegionWorkforceBuilderBuildSumsFirstEntriesPerIslandAndRegion` where a repeated product GUID's map is ignored.
- `RegionWorkforceBuilderBuildSumsBeyondInt32Range`: two entries of one island, distinct product GUIDs, with amount `int.MaxValue` of one type give `4294967294`.
- `RegionWorkforceBuilderBuildColumnsOnlyForNonZeroIslandSums`: a type only with amount 0 has no column; a type whose island sums are `+5` and `-5` on two islands has a column (`Region total` 0); a type with `+5` and `-5` on one island only (two product GUIDs) has none.
- The cap tests use `MaxTypes + 1` types and `MaxRows + 1` drill-down entries (distinct product GUIDs on the selected island), and check the count line and that the kept rows are the largest (ties by product GUID).
- `RegionWorkforceBuilderBuildDrillDownNullForZeroOrUnshownCell` has rows for a `0` cell, a type beyond `MaxTypes`, and a cell whose island belongs to another region of the same tick with a non-zero amount of a shown GUID: `Selected` is `null` in each (N4).
- `RegionWorkforceSelectOtherCellShowsOtherDrillDown` uses `FakeProfileStateSource(holdReads: true)`: while the read for cell B is held, cell A's section is still shown and only B's `aria-pressed` is `true`; after the release B's section shows.
- `RegionWorkforceTickWithoutRegionThenRestoredKeepsDrillDownClosed`: with a cell selected, a tick empties the region (and, a second row, a profile without data), then a tick restores the cell: no drill-down shows and every `aria-pressed` is `false`.
- `RegionWorkforceSelectSameCellClosesWithoutRead` and `RegionWorkforceSelectionReadsThroughPageReader` use a stored (not held) profile of `FakeProfileStateSource` and count `Reads`: a selection adds exactly one, a close adds none.
- `RegionWorkforceSelectionReadFailureShowsReloadText` stores a failed `ProfileStateRead` for the profile between the load and the selection.
- `RegionWorkforceRenderNonZeroCellIsPressableButton` checks that the cell holds a `button` element with `type="button"` and `aria-pressed` `false`, then `true` after a click; the Tab key is the browser's for a native button and is not tested.
- `PageNamesWorkforceTakesCatalogNameOtherLanguageOrFallback` has rows for both names, English only, German only, neither, an entry of kind `Good`, no entry and no catalog.

## Approach

Early draft PR: no

**Request.** `RegionPage` gains `Workforce`. `RegionPageRequest` gains the init property `Selected` (a `WorkforceCell`: island key and workforce GUID), `null` by default, so record equality includes it and every other page's request is unchanged. `ProfileViewBuilder.Build` adds `Workforce = BuildRegionPage(RegionPage.Workforce, …, shown => RegionWorkforceBuilder.Build(shown, tickIslands, catalog, missingIcons, region.Selected))`; `ProfileView.RegionOf` gains the `Workforce` case. `PageReader` is unchanged: the cell travels in the request, so a selection read is an ordinary read, held state or the one gate (fact 8).

**Builder** (`RegionWorkforceBuilder.Build`), one pass over `RegionEntries.FirstEntries(region, tickIslands)`:

1. Per island a `Dictionary<int, long>` of sums by workforce GUID, and one for the region; every pair's amount is added as it comes, in 64 bits. When the island is the selected cell's island, each first entry with a non-zero amount of the selected GUID is collected (entry and amount).
2. The types are those with a non-zero sum on at least one island; `TypeCount` is their number. They are ordered by region total descending, then GUID ascending, and the first `MaxTypes` (50) are kept as `WorkforceType` (name from `PageNames.Workforce`).
3. Each island with entries becomes a `WorkforceIsland` whose `Amounts` holds one sum per kept type in the kept order (0 when absent). The per-island dictionaries are dropped when the build returns.
4. `Selected` is a `WorkforceDrillDown` only when the selected type is kept and the selected island's sum of it is not 0; its rows are the collected entries ordered by amount descending, then product GUID, the first `MaxRows` (500) kept, `RowCount` all of them; name and icon of each good from `PageNames.Good` and `PageNames.GoodIcon`. Otherwise `Selected` is `null`.
5. `HasValues` is `RegionEntries.HasValues`.

The memory bound (spec N2) is observed through the view: `Types.Count <= 50`, each `Amounts.Count == Types.Count`, `Selected?.Rows.Count <= 500`, and no drill-down without a selected cell (tests of AC3 and AC7).

**Names.** `PageNames.Workforce` calls the existing private `Pick` with `UiTexts.WorkforceFallbackFormat` in both languages, like `PageNames.Good`; the entry's kind is not checked (fact 5).

**Page** `RegionWorkforce` (`Components/Pages/RegionWorkforce.razor` and `.razor.cs`), `@page "/profiles/{Profile}/sessions/{Session}/workforce"`, inherits `RegionPageBase` with `Page => RegionPage.Workforce`. It keeps one field `_selection` (`WorkforceCell?`) and overrides `RegionRequest` as `base.RegionRequest with { Selected = _selection }` (null stays null).

- Selecting a cell: when the cell equals `_selection`, `_selection` becomes `null` and nothing is read (the drill-down hides at once, as it shows only while `_selection` is set); otherwise `_selection` becomes the cell and the page calls `ReadAgainAsync`. While that read runs the shown view, with the earlier cell's drill-down, stays (S9; `IsShownViewStale` compares only profile, island and session); only `aria-pressed` follows `_selection` at once. A close during a selection read makes the base re-read once (fact 7); that read carries no cell.
- `DataPageBase` gains `protected Task ReadAgainAsync()` (calls the private `LoadAsync(false)`) and `protected virtual void OnShown(PageMode mode, ProfileView? view)` (empty), called in the private `Show` right before `StateHasChanged`, so every outcome reaches it (the resolve path, `ShowRead`'s four outcomes, `Loading`). `RegionWorkforce` overrides it: when `_selection` is set and `mode` is not `Loading`, `_selection` becomes `null` unless `mode` is `Ready` and `view.Workforce?.Selected?.Cell` equals it — this closes the drill-down on a tick that makes its cell `0` or drops its column (S7), on a read ending in no data, not found or failed (so a later tick restoring the cell does not reopen it), and on an address of another region. `Loading` is skipped because it is shown only without a view (first load, other region or profile), where the following outcome decides.
- A failed selection read, a profile without data and a region gone show the base's texts (fact 7, `ShowRead`), the heading `Regions` / `Regionen`.

Layout, top to bottom (as the economics page: `h1` `mud-typography-h4`, region line with link, `DataStatus`, status text):

- the status text, or `NoRegionValues` when `HasValues` is false, or `NoRegionWorkforce` when `Types` is empty;
- otherwise one `MudSimpleTable` `Dense` `Hover`: header `Island` then one `th class="censio-number"` per kept type with `Name.For(Language)`; one row per island in `PageNames.OrderIslands` order, the name a `MudLink` to the island detail, each cell `censio-number`: `0` as plain text `PageFormat.Number(0, …)`, any other sum a `<button type="button" class="censio-cell-button" aria-pressed="true|false">` holding `PageFormat.Number(sum, Language)`; the last row `RegionTotalRow` with the type totals as plain text;
- `ShowingWorkforceTypesFormat` (`{0}` = kept, `{1}` = `TypeCount`) after the table when `TypeCount > Types.Count`;
- the drill-down when `Selected` is set and `_selection` is not `null` (during a switch to another cell the earlier section stays until the new read shows): `h2` `mud-typography mud-typography-h6` `<workforce> · <island>` (island via `PageNames.Island`), a `MudSimpleTable` `Dense` `Hover` with the unlabelled `censio-icon` column (`IslandDetail.IconAddress`), `Good` (a `MudLink` to `PageAddress.GoodLink`), `Buildings` (`PageFormat.Count`), `Amount` (`PageFormat.Number`), rows in the view's order, then `ShowingRowsFormat` when `RowCount > Rows.Count`.

`censio.css` gains `.censio-cell-button`: no border, no background, inherit font and colour, underline, pointer cursor, `text-align: inherit`; the frame's `:focus-visible` rule (fact 10) gives it the ring.

**Link.** `RegionIslands.razor:13` appends ` · ` and a `MudLink` to `PageAddress.WorkforceLink(view.ProfileId, linked.SessionGuids[0])` with `Texts.Workforce`.

**Texts** (`UiTexts`, English / German): `Workforce` `Workforce` / `Arbeitskräfte`; `WorkforceFallbackFormat` `Workforce {0}` / `Arbeitskraft {0}`; `ColumnAmount` `Amount` / `Menge`; `RegionTotalRow` `Region total` / `Summe der Region`; `NoRegionWorkforce` `No workforce in this region in the latest tick.` / `Keine Arbeitskräfte in dieser Region im letzten Tick.`; `ShowingWorkforceTypesFormat` `Showing {0} of {1} workforce types.` / `{0} von {1} Arbeitskraftarten angezeigt.`. The tab title is the page's `Censio – {Heading}` with `Heading` = `Workforce` once ready, else `RegionsEntry`.

**Cost measurement** (spec N2), the Dev, once the code is green, in a throwaway test as `web-economics.md` (*Limits and errors*) states it: Release, upper median of 10 runs after a warm-up, time and allocated bytes of `RegionWorkforceBuilder.Build` on 256 islands in one region at the contract's cap of 524,288 entries and pairs together and no catalog, in two variants, both with a selected cell: the most types — 511 entries of 1,024 pairs (`ContractReader.MaxPairsPerMap`; 523,775 entries and pairs), one or two entries per island with distinct product GUIDs, all 523,264 workforce GUIDs distinct; and the game's shape — 262,144 entries of one pair each over 3 repeated GUIDs. The figures go into `web-workforce.md`.

## Options considered

1. **The drill-down rows of every cell kept in the view** — lost: up to 256 × 50 × 500 rows break record 0074's 500-row bound (spec challenge M1).
2. **The page keeps the latest tick and builds drill-downs from it** — lost: a page would hold profile data, against 0074.
3. **A read per selection through the page reader, the cell in the region request** — chosen (record 0126).
4. **A new `ReadAsync` overload or a `ProfileViewBuilder.Build` parameter for the cell** — lost: `Build` already has seven parameters (S107 at eight) and the request is already the page's description of what it wants.
5. **A column for every GUID that occurs in a map** — lost: the fixtures' GUID 0 with amount 0 would show a column of zeros (issue: "no empty column").
6. **`–` for an island without workforce** — lost: `–` marks a missing or uncomputable value on the data pages; the sum is 0 (spec Q1).
7. **Columns ordered by GUID or by name** — lost: GUIDs mean nothing to the player and names order differently per language; region total first shows the largest need first (spec Q3).
8. **Workforce icons** — lost here: the catalog builds none; extracting them is a Companion catalog change (spec *Out of scope*).
9. **A click on the cell opening a dialog** — lost: a section below the table needs no dialog service and stays visible while the table updates.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `RegionPage.cs` | member `Workforce` |
| Censio.Server | `RegionPageRequest.cs` | init property `Selected` |
| Censio.Server | `WorkforceCell.cs` | new |
| Censio.Server | `RegionWorkforceBuilder.cs`, `RegionWorkforceView.cs`, `WorkforceType.cs`, `WorkforceIsland.cs`, `WorkforceDrillDown.cs`, `WorkforceRow.cs` | new |
| Censio.Server | `ProfileView.cs` | property `Workforce`, `RegionOf` case |
| Censio.Server | `ProfileViewBuilder.cs` | builds the workforce for its request |
| Censio.Server | `PageNames.cs` | `Workforce` |
| Censio.Server | `PageAddress.cs` | `WorkforceLink` |
| Censio.Server | `UiTexts.cs` | six texts, both languages |
| Censio.Server | `Components/Pages/DataPageBase.cs` | `ReadAgainAsync`, `OnShown` |
| Censio.Server | `Components/Pages/RegionWorkforce.razor`, `.razor.cs` | new page |
| Censio.Server | `Components/Pages/RegionIslands.razor` | link |
| Censio.Server | `wwwroot/css/censio.css` | `.censio-cell-button` |

## Signatures (for the Dev's skeleton)

- `RegionPage` gains the enum member `Workforce` (after Economics).
- `RegionPageRequest` gains `public WorkforceCell? Selected { get; init; }`.
- `public readonly record struct WorkforceCell(IslandKey Island, int WorkforceGuid);`
- `public static class RegionWorkforceBuilder` with the public int constants MaxTypes (50) and MaxRows (500) and `public static RegionWorkforceView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, WorkforceCell? selected)`
Each view type below is a sealed class whose properties are all public, required and init-only unless noted:

- `public class RegionWorkforceView`: Region (RegionView), HasValues (bool), Types (IReadOnlyList of WorkforceType), TypeCount (int), Islands (IReadOnlyList of WorkforceIsland), and Selected (WorkforceDrillDown?, not required).
- `public class WorkforceType`: WorkforceGuid (int), Name (ShownName), Total (long).
- `public class WorkforceIsland`: Key (IslandKey), Name (string), Amounts (IReadOnlyList of long).
- `public class WorkforceDrillDown`: Cell (WorkforceCell), WorkforceName (ShownName), IslandName (string), Rows (IReadOnlyList of WorkforceRow), RowCount (int).
- `public class WorkforceRow`: ProductGuid (int), Name (ShownName), IconReference (string?), Buildings (int), Amount (int).
- `ProfileView` gains `public RegionWorkforceView? Workforce { get; init; }`.
- `public static ShownName Workforce(int workforceGuid, PageCatalog? catalog)` in `PageNames`.
- `public static string WorkforceLink(Guid profileId, int sessionGuid)` in `PageAddress`.
- `UiTexts` gains six public required init-only string properties: Workforce, WorkforceFallbackFormat, ColumnAmount, RegionTotalRow, NoRegionWorkforce, ShowingWorkforceTypesFormat, with their values in both tables (*Approach*, the skeleton writes the real values).
- `DataPageBase` gains `protected Task ReadAgainAsync()` and `protected virtual void OnShown(PageMode mode, ProfileView? view)`.
- The page `RegionWorkforce` (route above) overrides `protected override RegionPage Page`, `protected override RegionPageRequest? RegionRequest` and `protected override void OnShown(PageMode mode, ProfileView? view)`.

The skeleton holds for real: the route, the island list's link, the texts, the enum member, the request property and the workforce link; so the Tester defers no test of the address, the texts or the adapted island-list row. No nested types; no parameter list above five.

## Test files

- `tests/Censio.Server.Tests/RegionWorkforceBuilderTests.cs` (new)
- `tests/Censio.Server.Tests/RegionWorkforceTests.cs` (new, bUnit as `RegionEconomicsTests`)
- `tests/Censio.Server.Tests/PageReaderTests.cs`, `ProfileViewBuilderTests.cs`, `PageNamesTests.cs`, `PageAddressTests.cs`, `RegionIslandsTests.cs`, `UiTextsTests.cs`

Existing test code that calls a changed signature: none changes; `RegionIslandsTests` lines 164-165 (the link line) change their expected text — the Tester adapts them.

Files no unit test can cover: `wwwroot/css/censio.css` (a style rule; no coverage is measured for it, nothing to exclude).

## Areas

- `docs/areas/web-workforce.md` (new, about +1,500 words): name `web-workforce`, scope "The workforce of a region: route and link, heading, the table island x workforce type with its columns, `0` cells and region row, order and the 50-type cap, the drill-down of a cell with its rows, order and 500 cap, the read per selection, texts, live updates, memory, cost and logging".
- `docs/areas/web-pages.md (+90 words)`: 4,474 words on the merge base.
- `docs/areas/README.md (+60 words)`: the index row of `web-workforce`.
- `docs/areas/web-ui.md (+4 words)`: two lists of the data pages' documents.
- `docs/areas/web-economics.md (+8 words)`: *Not here*.

## Documentation updates

All by the Dev, after the code is green, against that code:

- `docs/areas/web-workforce.md`: new, written like `web-economics.md` (Scope, Behavior: *Route and link*, *What is listed*, *Table*, *Order and columns*, *Drill-down*, *Texts*, *Live updates*; *Limits and errors* with the bounds of N2, the read per selection through the page reader and its gate, the measured cost, the accepted risk as on the economics, logging; *Related decisions* 0126, 0125, 0074; *Not here*).
- `docs/areas/web-pages.md`: *Scope* (the routes list: `… economics, workforce and goods-search pages`, link); the address table (row `/profiles/{profile}/sessions/{session}/workforce`); the heading sentence (`Workforce` / `Arbeitskräfte` on the workforce page); *Island list* (` · ` and the link `Workforce` / `Arbeitskräfte`); a section `### Workforce` like `### Economics`; *Reads and memory* line 293 (the workforce page keeps one sum per island and shown type, one per type for the region, at most 500 rows of one drill-down, each selection a read of the page reader); *Not here* (the workforce of a region: `web-workforce.md`; line 330 drops "Workforce" from the later features).
- `docs/areas/README.md`: the `web-workforce` row after `web-economics`.
- `docs/areas/web-ui.md`: lines 160 and 198 add `web-workforce.md`.
- `docs/areas/web-economics.md`: *Not here* adds the workforce of a region (`web-workforce.md`).
- `docs/USER_GUIDE.md`: a `Workforce` entry after `Economics` (line 649) and an `Arbeitskräfte` entry after `Wirtschaft` (line 1419): link, address, table, `0`, region row, drill-down, the 50 and 500 caps, live updates, and that the amounts are those the game reports per production entry, not a supply (AC8).
- `README.md`: the *Web pages* bullet (line 22) and *Webseiten* (line 255) add the workforce of a region.
- `docs/ARCHITECTURE.md` line 63: the workforce of a region (record 0126, `areas/web-workforce.md`) after the economics.
- `.squad/project.md (+6 words)`: written by the orchestrator in G1 (task 6), who checks the written lines against these three edits; Security re-checks them in its step-8 diff review. *Network exposure*: `` and `/profiles/{profile}/sessions/{session}/economics`) `` becomes `` and `/profiles/{profile}/sessions/{session}/economics` and `/profiles/{profile}/sessions/{session}/workforce`) ``. *Logging and showing external data*: after `` `RegionEconomicsBuilder`, `` insert `` `RegionWorkforce`, `RegionWorkforceBuilder`, ``. Both entries: after `[web-economics](../docs/areas/web-economics.md),` insert ` [web-workforce](../docs/areas/web-workforce.md),`.
- `docs/decisions/0126-…`: the Lead sets `Accepted` at PR approval.

## Architecture check

No guarantee of `.squad/project.md` changes: the page is a data page without login under record 0006, reads only through the page reader (record 0074), stores nothing and changes no contract. The view stays within record 0074's bound (sums plus at most 500 rows). `docs/ARCHITECTURE.md` gains the page in its list (Documentation updates); no flow changes.

## Security considerations

- [x] No limits on parsed input: the page reads only states the contract reader already bounded (1,024 pairs per map, 524,288 entries and pairs per tick). The view's bounds (50 types, 500 rows, one drill-down) apply to the built view.
- [x] None: the builder throws nothing of its own; a failed read shows the existing reload text, never an exception message.
- Names (workforce, island, good) are rendered by Razor as text, never as markup (E8, test `RegionWorkforceRenderShowsMarkupNamesAsText`). The address is not echoed.
- A selection is a page event on the circuit; it reads only the profile and region of the page's address, and the cell it names is matched against that region's built view (a cell of another region gives no drill-down). Each selection costs one build, as a load; the accepted risk of the economics page applies (`SECURITY.md`, restricting who reaches the port).

## Decision records

- `docs/decisions/0126-region-workforce-on-a-page-of-its-own-drill-down-built-per-selection.md` (Proposed)

## Out of scope / follow-ups

- Workforce icons (Companion catalog), supply and population, a comparison of need and supply, a region-row drill-down: as the spec's *Out of scope*.

## Challenge

Devil's Advocate, mode plan. The confirmed points (request carries the cell, `PageReader` unchanged, `RegionOf` case, helpers exist) need no answer; fact 12 is now confirmed with the figures of the challenge.

1. **First-entry rule in builder fixtures (minor)** — accepted: *Test details* now require distinct product GUIDs per island in the int32, `+5`/`-5` and cap tests, plus one row where a repeated product GUID's map is ignored.
2. **Worst case of the cost measurement (minor)** — accepted: the "most types" variant is now 511 entries of 1,024 pairs, all GUIDs distinct (*Approach*, *Cost measurement*); the game's shape stays as the second variant.
3. **A later tick reopening a closed drill-down (minor)** — accepted: the hook is now `OnShown(PageMode, ProfileView?)`, called in `Show` for every outcome, and the page clears `_selection` on every non-`Loading` outcome that is not a ready view showing that cell; new test `RegionWorkforceTickWithoutRegionThenRestoredKeepsDrillDownClosed` (AC5).
4. **Switching cells blanks the drill-down (minor)** — accepted: the section shows while `Selected` is set and `_selection` is not `null`; `aria-pressed` follows `_selection` at once; `RegionWorkforceSelectOtherCellShowsOtherDrillDown` holds the read and checks the earlier section stays.

## Security review

Security, mode plan: tier and areas confirmed; no blocking finding.

1. **Another region's cell in the drill-down test (non-blocking, fix now)** — fixed: `RegionWorkforceBuilderBuildDrillDownNullForZeroOrUnshownCell` gains the row of a cell whose island belongs to another region of the same tick, non-zero amount of a shown GUID, `Selected` `null` (*Test details*).
2. **`.squad/project.md` text not in the work folder (non-blocking, fix now)** — fixed: *Documentation updates* states the three exact edits (route, the two types, the `web-workforce` link in both entries); the orchestrator writes and checks them in G1 (task 6), Security re-checks them in its step-8 diff review.
