# Plan: Economics view

Source: Issue #50 | [spec.md](spec.md)
Tier: security — a new data page route reachable without login changes the network exposure, as the efficiency route did (#49).
Security areas touched: Network exposure (the route `/profiles/{profile}/sessions/{session}/economics`); Logging and showing external data (the new page and builder show island and good names and log nothing); Parsing of external input (PageAddress gains the formatter EconomicsLink only; address parsing unchanged)

## Problem / root cause

No page shows the game's maintenance, income and profit per island and good or their sums: [spec.md](spec.md), *Problem*.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | Maintenance, profit, building count are `int`, income `float?` on every entry the server holds | `src/Censio.Contracts/ContractTickEntry.cs:43-58`; read back by `src/Censio.Server.Data/TickReader.cs:207-208` | confirmed |
| 2 | Income is no value only when the game sent a non-finite float | `ContractMessageConverter.cs:202` (`ToValue`); `ContractRules.IsAllowed` accepts `null` or finite (`ContractRules.cs:95-97`) | confirmed |
| 3 | Profit is within 1 of income minus maintenance; maintenance never negative in the recording; units assumed per minute | `docs/protocol.md:77-79` | confirmed |
| 4 | The contract does not bound maintenance's sign | `docs/areas/contract.md:62` example has `"maintenance":-20`; `ContractRules.cs:538` checks only floats | confirmed |
| 5 | A region page is selected by `RegionPageRequest(SessionGuid, RegionPage)`; `ProfileViewBuilder.Build` builds only the requested page's view; `ProfileView.RegionOf` serves `IsKnown` and the stale check | `RegionPageRequest.cs`, `RegionPage.cs`, `ProfileViewBuilder.cs:85-91`, `ProfileView.cs` (`RegionOf`), `RegionPageBase.cs`, `DataPageBase.cs` (`IsShownViewStale`) | confirmed |
| 6 | `PageReader.ReadAsync` passes the request through unchanged, so no reader change is needed | `PageReader.cs:98-146` | confirmed |
| 7 | `RegionEntries.FirstEntries` yields each island's first entry per good, island by island | `RegionEntries.cs` | confirmed |
| 8 | `PageFormat.Number(long, UiLanguage)` gives grouped whole numbers with `-` for negatives; `Rate(float?)`/`Rate(double?)` two decimals, rounded once, `–` for no value; `Count(long?)` ungrouped | `PageFormat.cs:37-55,129-143` | confirmed |
| 9 | The negative delta uses the class `mud-error-text`; the palette's `Error` meets 4.5:1 on surface in both themes and a test pins it | `IslandDetail.razor.cs:135-148`; `docs/areas/web-ui.md:97,109`; `CensioThemeTests.CensioThemeDeltaColoursMeetTextContrast` | confirmed |
| 10 | The island list's link line is `All regions · Goods balance · Efficiency` | `Components/Pages/RegionIslands.razor:13`; `RegionIslandsTests` (DataRow line 163) | confirmed |
| 11 | The efficiency's and the new page's row tie order (island name, good name, island key, product GUID) is the same chain | `RegionEfficiency.razor.cs` (`OrderedRows`) | confirmed |
| 12 | The pipe fixtures' latest tick of session 3245 carries rows with a non-zero maintenance and a non-zero profit, at most 500 | to verify: the Tester, step 5, by guard assertions in `PageReaderFixtureEconomicsGivesReplayedValues` (as the efficiency's fixture test asserts its own cases) | unverified |
| 13 | Record 0124 is not released | `git tag --contains 3964ef4` prints nothing; 0125 is a new record anyway, 0124 stays unedited | confirmed |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `PageReaderFixtureEconomicsGivesReplayedValues`; `RegionEconomicsRenderFormatsRowFigures` (both languages: maintenance 1234 → `1,234`/`1.234`, income 1234.5 → `1,234.50`/`1.234,50`, profit -30 → `-30`, buildings 1234 → `1234`) | `tests/Censio.Server.Tests/PageReaderTests.cs`, `tests/Censio.Server.Tests/RegionEconomicsTests.cs` |
| AC2 | `RegionEconomicsBuilderBuildSumsIslandsAndRegion`; `RegionEconomicsBuilderBuildProfitIsGameValueNotRecomputed` (profit 7, income 30.4, maintenance 20; income `null` with profit -12: row, island sum and total carry 7 and -12); `RegionEconomicsBuilderBuildSumsCountRowsBeyondCap`; `RegionEconomicsBuilderBuildSumsDoNotOverflow` (three entries of `int.MaxValue` maintenance and `int.MinValue` profit); `RegionEconomicsBuilderBuildCountsFirstEntryOnly`; `RegionEconomicsRenderIncomeSumRoundedOnce` (three incomes 0.004: cells `0.00`, island and total `0.01`) | `tests/Censio.Server.Tests/RegionEconomicsBuilderTests.cs`, `tests/Censio.Server.Tests/RegionEconomicsTests.cs` |
| AC3 | `RegionEconomicsBuilderBuildIncomeWithoutValueAddsNothing`; `RegionEconomicsBuilderBuildIncomeSumWithoutValuesIsNull` (island and region); `RegionEconomicsRenderZeroBuildingsAndMissingIncome` (`0` buildings with reported values; `–` income cell, island sum and `income –` in the total line) | `tests/Censio.Server.Tests/RegionEconomicsBuilderTests.cs`, `tests/Censio.Server.Tests/RegionEconomicsTests.cs` |
| AC4 | `RegionEconomicsProfitClassMarksOnlyNegative` (-1 and `long.MinValue` → `mud-error-text`; 0, 1 → none); `RegionEconomicsRenderNegativeProfitShowsSignAndErrorColour` (row, island sum, total: `-30` inside `mud-error-text`; a negative maintenance and a positive profit without the class); both themes: `CensioThemeDeltaColoursMeetTextContrast` unchanged (the same palette `Error`) | `tests/Censio.Server.Tests/RegionEconomicsTests.cs`, `tests/Censio.Server.Tests/CensioThemeTests.cs` |
| AC5 | `RegionEconomicsBuilderBuildKeepsFiveHundredRowsByProfitKeyAndGuid`; `RegionEconomicsRenderOrdersRowsByProfitIslandAndGood`; `RegionEconomicsRenderOrdersIslandsByProfitAndName`; `RegionEconomicsRenderShowsCapLine` (both languages); `RegionRowOrderThenByIslandAndGoodOrdersByNamesKeyAndGuid` | `tests/Censio.Server.Tests/RegionEconomicsBuilderTests.cs`, `tests/Censio.Server.Tests/RegionEconomicsTests.cs`, `tests/Censio.Server.Tests/RegionRowOrderTests.cs` |
| AC6 | `RegionEconomicsRenderShowsHeadingRegionLineTotalTablesAndAsOf` (both languages: heading, tab title, region line, total line, headers); `RegionEconomicsRegionWithoutValuesShowsNoValuesText`; `RegionEconomicsStatusTextShowsRegionsHeading`; `RegionEconomicsAddressNamingNothingShowsNotFound`; `RegionEconomicsOtherSessionOfRegionShowsSameRegion`; `RegionEconomicsAddressChangeToOtherRegionShowsOtherRegion`; `RegionEconomicsRenderShowsFallbackNamesWithoutIcon`; `RegionEconomicsRenderShowsMarkupNamesAsText`; `RegionIslandsRenderShowsGoodsBalanceLink` (adapted: `All regions · Goods balance · Efficiency · Economics`, fourth link to `/sessions/3245/economics`); `PageAddressEconomicsLinkReturnsEconomicsAddress`; `UiTextsEconomicsTextsMatchSpec` | `tests/Censio.Server.Tests/RegionEconomicsTests.cs`, `tests/Censio.Server.Tests/RegionIslandsTests.cs`, `tests/Censio.Server.Tests/PageAddressTests.cs`, `tests/Censio.Server.Tests/UiTextsTests.cs` |
| AC7 | `RegionEconomicsTickOfProfileUpdatesRows`; `RegionEconomicsCatalogNoticeShowsNewNamesAndOrder`; `RegionEconomicsStoredIconAppearsLive`; `RegionEconomicsTradeRoutesNoticeOrOtherProfileLeavesPage` | `tests/Censio.Server.Tests/RegionEconomicsTests.cs` |
| AC8 | check: the Reviewer reads both `docs/USER_GUIDE.md` bullets against AC8 in step 8 | — |
| AC9 | `ProfileViewBuilderBuildWithEconomicsRequestHoldsEconomicsOnly`; `ProfileViewBuilderBuildWithOtherRegionPageHoldsNoEconomics` (balance session, balance and efficiency requests); `PageReaderReadAsyncWithEconomicsRequestBuildsEconomics` (held and stored); row count by `RegionEconomicsBuilderBuildKeepsFiveHundredRowsByProfitKeyAndGuid`; build cost: `manual: Dev, after green, a throwaway Release test on the largest tick (256 islands, 524,288 distinct goods; and all islands with the same 2,048 goods), median time and allocated bytes of 10 runs after a warm-up, written into web-economics.md`; no logging: the Reviewer checks that page and builder take no logger | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs`, `tests/Censio.Server.Tests/PageReaderTests.cs`, `tests/Censio.Server.Tests/RegionEconomicsBuilderTests.cs` |

## Approach

The page follows the efficiency page in every part the spec links to it (`docs/areas/web-efficiency.md`); only the
figures, sums, order and marking differ.

- **Builder.** `RegionEconomicsBuilder.Build` walks `RegionEntries.FirstEntriesByIsland` once: per island one
  `EconomicsAccumulator`, one for the region, and every `RegionEntry` into a candidate list (the entries are dropped when
  the build returns). Candidates are ordered by `Entry.Profit`, then island key (session GUID, island ID, area index),
  then product GUID, the first 500 taken (`MaxRows`), and only those get names and icons (`PageNames.Good`,
  `PageNames.GoodIcon`) in a private `CreateRow`. The view holds rows, `RowCount` (all candidates), one
  `EconomicsIsland` per island with entries (in region order) and `Total`.
- **Sums.** `EconomicsAccumulator.Add` adds maintenance and profit into `long`, and income, when it is a value, into a
  `double` with a flag that one was seen; `ToSums()` gives `Income` `null` when none was. Profit is never derived.
- **Shared first entries.** `RegionEntries.FirstEntriesByIsland` holds the first-entry rule (a `HashSet<int>` of product
  GUIDs per island, islands without a tick island or entries skipped); `FirstEntries` becomes a `SelectMany` over it, so
  balance and efficiency keep their behavior under their existing tests.
- **View selection.** `ProfileViewBuilder.Build` gets a private generic helper
  `BuildRegionPage<T>(RegionPage page, RegionPageRequest? request, RegionView? requested, Func<RegionView, T> build) where T : class`
  that returns `build(requested)` when the request names `page` and a region was found, else `null`; `Balance`,
  `Efficiency` and `Economics` are each set by one call in the initializer, replacing the two locals, so `Build` gets
  shorter, not longer (RH2008). `ProfileView.RegionOf` becomes a `switch` over the three pages.
- **Shared tie order.** The new interface `IRegionRow` (`Island`, `IslandName`, `Name`, `ProductGuid`) is implemented by
  `EfficiencyRow` (its four properties move into `#region IRegionRow`) and `EconomicsRow`; the extension
  `RegionRowOrder.ThenByIslandAndGood` adds island name, good name (as shown in the language, ordinal, case ignored),
  island key and product GUID. `RegionEfficiency.OrderedRows` and `RegionEconomics.OrderedRows` call it after their own
  first keys.
- **Page.** `RegionEconomics.razor` at `/profiles/{Profile}/sessions/{Session}/economics`, `@inherits RegionPageBase`,
  `Page => RegionPage.Economics`; heading `Texts.Economics` when ready, else `Texts.RegionsEntry`, as the efficiency. Live
  updates, not found, status texts and the stale check come from `DataPageBase`/`RegionPageBase` unchanged.
  `RegionIslands.razor` adds `<text> · <MudLink Href="@PageAddress.EconomicsLink(...)">@Texts.Economics</MudLink></text>`
  after the efficiency link.
- **Layout** (as `RegionEfficiency.razor`): `h4` heading; region line; `DataStatus`; the total line
  `<p>@Texts.RegionTotal @Texts.TotalMaintenance <m> · @Texts.TotalIncome <i> · @Texts.TotalProfit <p></p>`; the table of
  islands (`Island`, `Maintenance`, `Income`, `Profit`), then the table of goods (icon, `Good`, `Island`, `Maintenance`,
  `Income`, `Profit`, `Buildings`), both `MudSimpleTable Dense Hover`, figures in `censio-number` cells; the cap line
  `Texts.ShowingRowsFormat` after the table of goods when rows were cut. Maintenance and profit through
  `PageFormat.Number`, income through `PageFormat.Rate`, buildings through `PageFormat.Count`. Every profit (row, island,
  total) is `<span class="@ProfitClass(p)">`; `ProfitClass` returns `mud-error-text` below 0, else `null`. Islands are
  ordered by `Sums.Profit`, then shown name (ordinal, case ignored), then key; rows by `Profit`, then
  `ThenByIslandAndGood`.
- **Texts** (`UiTexts`, both tables): `Economics` `Economics`/`Wirtschaft`, `ColumnMaintenance`
  `Maintenance`/`Unterhalt`, `ColumnIncome` `Income`/`Einkommen`, `ColumnProfit` `Profit`/`Gewinn`, `RegionTotal`
  `Region total:`/`Summe der Region:`, `TotalMaintenance` `maintenance`/`Unterhalt`, `TotalIncome` `income`/`Einkommen`,
  `TotalProfit` `profit`/`Gewinn`. Reused: `ColumnGood`, `ColumnIsland`, `ColumnBuildings`, `NoRegionValues`,
  `ShowingRowsFormat`, `RegionsEntry`.
- **Memory bound.** At most 500 rows plus one `EconomicsSums` per island and the total; the seam is the view itself
  (`Rows.Count`, `Islands`), tested by the builder tests; the build cost is measured as AC9 says.

Early draft PR: no

## Options considered

The page's options (columns on the efficiency page, a section per island, recomputed profit, sums over listed rows only,
a deficit word or icon) are in record 0125. In the plan:

1. **Sorting all rows with names in the builder** — one ordering; but it resolves names for every entry, which the
   efficiency avoids (names only for kept rows); lost.
2. **A copy of the efficiency's tie chain in the new page** — no interface; but the same chain in two types is the
   duplication the quality gate reports; lost to `IRegionRow` with `RegionRowOrder`.
3. **One format text for the total line** (`Region total: maintenance {0} · income {1} · profit {2}`) — one text; but
   the profit inside it needs its own span for the colour; lost to four texts.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `RegionPage.cs` | member `Economics` |
| Censio.Server | `ProfileView.cs` | property `Economics`; `RegionOf` switch |
| Censio.Server | `ProfileViewBuilder.cs` | builds the economics on request; private `BuildRegionPage<T>` |
| Censio.Server | `RegionEntries.cs`, new `RegionIslandEntries.cs` | `FirstEntriesByIsland`; `FirstEntries` over it |
| Censio.Server | new `RegionEconomicsBuilder.cs`, `RegionEconomicsView.cs`, `EconomicsRow.cs`, `EconomicsIsland.cs`, `EconomicsSums.cs`, `EconomicsAccumulator.cs` | the view and its build |
| Censio.Server | new `IRegionRow.cs`, `RegionRowOrder.cs`; `EfficiencyRow.cs`, `Components/Pages/RegionEfficiency.razor.cs` | shared tie order |
| Censio.Server | `PageAddress.cs` | `EconomicsLink` |
| Censio.Server | `UiTexts.cs` | eight texts |
| Censio.Server | new `Components/Pages/RegionEconomics.razor`, `.razor.cs`; `Components/Pages/RegionIslands.razor` | page and link |

## Signatures (for the Dev's skeleton)

Properties are written `Type.Name: type`, each get/init and required unless said otherwise; classes are
public and sealed unless said otherwise.

- `enum RegionPage`: new member `RegionPage.Economics` after Efficiency.
- `ProfileView.Economics: RegionEconomicsView?` (get/init, not required); `public RegionView? RegionOf(RegionPage page)` keeps its signature, its body becomes a switch.
- `public static string EconomicsLink(Guid profileId, int sessionGuid)` in `PageAddress`.
- `static class RegionEconomicsBuilder` with `RegionEconomicsBuilder.MaxRows: const int = 500` and `public static RegionEconomicsView Build(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons)`.
- `class RegionEconomicsView` with `RegionEconomicsView.Region: RegionView`, `RegionEconomicsView.HasValues: bool`, `RegionEconomicsView.Rows: IReadOnlyList<EconomicsRow>`, `RegionEconomicsView.RowCount: int`, `RegionEconomicsView.Islands: IReadOnlyList<EconomicsIsland>`, `RegionEconomicsView.Total: EconomicsSums`.
- `class EconomicsRow : IRegionRow` with `EconomicsRow.Island: IslandKey`, `EconomicsRow.IslandName: string`, `EconomicsRow.ProductGuid: int`, `EconomicsRow.Name: ShownName`, `EconomicsRow.IconReference: string?`, `EconomicsRow.Maintenance: int`, `EconomicsRow.Income: float?`, `EconomicsRow.Profit: int`, `EconomicsRow.Buildings: int`.
- `class EconomicsIsland` with `EconomicsIsland.Key: IslandKey`, `EconomicsIsland.Name: string`, `EconomicsIsland.Sums: EconomicsSums`.
- `class EconomicsSums` with `EconomicsSums.Maintenance: long`, `EconomicsSums.Income: double?`, `EconomicsSums.Profit: long`.
- `class EconomicsAccumulator` (internal sealed) with `public void Add(ContractTickEntry entry)` and `public EconomicsSums ToSums()`.
- `public static IEnumerable<RegionIslandEntries> FirstEntriesByIsland(RegionView region, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands)` in `RegionEntries`.
- `record struct RegionIslandEntries(IslandView Island, IReadOnlyList<ContractTickEntry> Entries)` (internal readonly).
- `interface IRegionRow` with `IRegionRow.Island: IslandKey`, `IRegionRow.IslandName: string`, `IRegionRow.Name: ShownName`, `IRegionRow.ProductGuid: int` (get only); `class EfficiencyRow : IRegionRow` (existing class, interface added).
- `static class RegionRowOrder` with `public static IOrderedEnumerable<T> ThenByIslandAndGood<T>(this IOrderedEnumerable<T> rows, UiLanguage language) where T : IRegionRow`.
- `UiTexts.Economics: string`, `UiTexts.ColumnMaintenance: string`, `UiTexts.ColumnIncome: string`, `UiTexts.ColumnProfit: string`, `UiTexts.RegionTotal: string`, `UiTexts.TotalMaintenance: string`, `UiTexts.TotalIncome: string`, `UiTexts.TotalProfit: string`.
- `internal static string? ProfitClass(long profit)` in the partial page class RegionEconomics (Components/Pages); its private heading, island and row ordering and the page-kind override are described in *Approach*.

Names checked against *Writing code*: no nested type, no enum suffix the analyzers refuse, at most four parameters, no
keyword names. The skeleton holds for real the route (the page directive), the enum member, the island-list link and
the texts; tests of figures, sums and order fail on it.

## Test files

`tests/Censio.Server.Tests/RegionEconomicsBuilderTests.cs`, `RegionEconomicsTests.cs`, `RegionRowOrderTests.cs` (new);
`PageReaderTests.cs`, `ProfileViewBuilderTests.cs`, `PageAddressTests.cs`, `UiTextsTests.cs`, `RegionIslandsTests.cs`
(extended or adapted), all under `tests/Censio.Server.Tests/`.

Existing test code that calls a changed signature: none (no signature changes; `EfficiencyRow` gains an interface
only). `RegionIslandsRenderShowsGoodsBalanceLink`'s expected line changes — the Tester adapts it.

Files of the change no unit test can cover: none.

## Areas

- New area `web-economics` — scope for the index: "The economics of a region: route and link, heading, the total line,
  the table of islands with the sums of maintenance, income and profit, the table of goods with its columns, number
  formats and the deficit marking, the `–` of a missing income, order, the 500 rows, texts, live updates, the measured
  build cost, memory, logging"; not here: the frame, the other data pages and number formats (web-pages), the
  efficiency (web-efficiency), the good's charts (web-charts). `docs/areas/web-economics.md (+1,600 words)`.
- `docs/areas/web-pages.md (+90 words)` (now 4,392): *Scope* sentence of the routes, the route row in *Pages and
  routes*, the headings list, the link in *Island list*, a pointer section *Economics*, the kept views in *Reads and
  memory*, *Not here* (economics moves from "later features" to its area).
- `docs/areas/web-ui.md (+10 words)`: the two lists of data-page text documents gain `web-economics.md`.
- `docs/areas/README.md (+70 words)`: the new row; `web-economics` in web-pages' *Not here*.

## Documentation updates

All by the Dev once the code is green, against that code:

- `docs/areas/web-economics.md` (new, from `_template.md`): the behavior of the spec as built, the measured build cost
  (AC9), related decisions 0125, 0124, 0074.
- `docs/areas/web-pages.md`, `docs/areas/web-ui.md`, `docs/areas/README.md`: as *Areas*.
- `docs/USER_GUIDE.md`: an `Economics` bullet after the efficiency bullet (line 648) and a `Wirtschaft` bullet after
  line 1417, as AC8 says.
- `README.md`: the *Web pages* bullet (line 22) and *Webseiten* (line 255) gain the economics of a region (the link
  `Economics` / `Wirtschaft`: per good and island maintenance, income and profit, largest loss first, sums per island and
  region).
- `docs/ARCHITECTURE.md`: the sentence listing the data pages (line 63) gains the economics of a region with record
  0125 and `areas/web-economics.md`.
- `.squad/project.md (+12 words)`: *Network exposure* gains `and /profiles/{profile}/sessions/{session}/economics` and
  `web-economics`; *Logging and showing external data* gains `RegionEconomics`, `RegionEconomicsBuilder` and
  `web-economics` — the Dev reports the exact text, the orchestrator writes it.

## Architecture check

No guarantee of `.squad/project.md` is touched: the page is read-only, reaches no login-protected data (none exists),
stores nothing and changes no contract. Pages keep only a derived view (record 0074) and read through the page reader.

## Security considerations

- [x] No limits on parsed input: the page parses its address with the existing `PageAddress.TryParseProfile` and
  `TryParseSession`; the new link builder formats integers.
- [x] No exception reaches a user-visible text: a failed read shows the existing reload text, an address naming nothing
  `Not found.`; names render as text (Blazor encodes), never as markup.
- The cost of a build per load is an accepted risk as on the efficiency (`web-efficiency.md`, *Limits and errors*),
  measured and stated for the new page.

## Decision records

- `docs/decisions/0125-region-economics-on-a-page-of-its-own-with-the-games-profit-summed.md` (Proposed), indexed;
  links `areas/web-economics.md`, which the Dev creates. `docs/ARCHITECTURE.md` links it (above).

## Out of scope / follow-ups

Profit over time, currency conversion, recipes, sorting by column and a building sum per island: spec, *Out of scope*.

## Challenge notes

The plan holds up apart from one minor objection. I checked its claims against the code and found no major problem.

Claims I confirmed:
- `ProfileViewBuilder.cs` already picks a region page by `RegionPageRequest.Page`.
- `RegionPageBase.cs:37-54` and `DataPageBase.cs:242` both go through `RegionOf(Page)`. So a new enum member, a `RegionOf` switch and a page override are enough. Outside `ProfileView`, nothing in `src/` branches on `RegionPage.Balance` or `RegionPage.Efficiency` except the reader's legacy overload at `PageReader.cs:85` and the two page overrides.
- `PageFormat.Number(long)`, `Rate(double?)` and `Count(long?)` exist as the plan says (`PageFormat.cs:37-143`).
- `ShowingRowsFormat` already exists in both languages (`UiTexts.cs:67,173`).
- The island-list link line and its test match (`RegionIslandsTests.cs:163-165`).
- The efficiency's tie chain is the one the plan wants to share (`RegionEfficiency.razor.cs`, `OrderedRows`).

Fact 12 (the fixture rows of session 3245) is still unverified. The plan rightly hands it to the Tester as guard assertions.

**Objection 1 (minor): `RegionEntries.FirstEntriesByIsland` changes the measured build cost of two existing pages without saying so.**
- What the plan does: it turns `FirstEntries` into a `SelectMany` over a new `FirstEntriesByIsland`, which yields `RegionIslandEntries(IslandView, IReadOnlyList<ContractTickEntry> Entries)`. An `IReadOnlyList` means each island's first entries are copied into a list.
- Today: `FirstEntries` (`src/Censio.Server/RegionEntries.cs:29-45`) is a lazy single pass with no per-island list. `RegionBalanceBuilder.cs:38` and `RegionEfficiencyBuilder.cs:37` both use it.
- The effect: up to 524,288 entries get copied into extra lists on every balance and efficiency build. The figures in `docs/areas/web-efficiency.md:109-113` (133.2 ms, 125.9 MiB) and `docs/areas/web-balance.md:114-115` (209 ms, 215.6 MiB) would then describe code that no longer exists. Neither the plan's *Areas* nor its *Documentation updates* mention this.
- Also, the plan does not need the refactor. `RegionEfficiencyBuilder.cs:37-47` already groups `FirstEntries` by island with a `currentKey` check, and the economics builder can do the same with one `EconomicsAccumulator` per island.
- Instruction for the Dev: leave `RegionEntries.FirstEntries` unchanged and build the per-island sums from it the way `RegionEfficiencyBuilder` does. If you keep `FirstEntriesByIsland`, it must hand over each island's entries lazily (an `IEnumerable`, not a list it fills), so balance and efficiency allocate nothing extra.
- Why minor: the plan still builds the right page; the Dev can follow this without a plan change.

## Security notes

### Security plan review: feature 50, Economics view (mode `plan`)

I reviewed `/home/user/Censio/specs/feature-50-economics-view/spec.md` and `/home/user/Censio/specs/feature-50-economics-view/plan.md`. I checked them against `.squad/project.md` (*Security areas*, *Guarantees*), `SECURITY.md`, `docs/areas/web-efficiency.md` (*Limits and errors*) and the code the plan builds on: `RegionEntries.cs`, `RegionEfficiencyBuilder.cs`, `ProfileViewBuilder.cs`, `ProfileView.RegionOf`, `PageAddress.EfficiencyLink`, `PageFormat.cs`, `Components/Pages/RegionPageBase.cs` and `RegionEfficiency.razor`.

**Tier:** `security` is correct. The plan adds a new data route that needs no login, which is a change to *Network exposure*. It also adds a new page and builder that show external names, which falls under *Logging and showing external data*. No control change is filed below its tier.

#### Checked, no finding

- **Network exposure.**
  - The route `/profiles/{profile}/sessions/{session}/economics` uses `RegionPageBase` unchanged. The address is parsed only by the existing `PageAddress.TryParseProfile`/`TryParseSession` (`RegionPageBase.cs:37,46,54`).
  - An unknown or malformed address shows the existing E8 texts and does not echo the address.
  - The stale check works through `RegionOf`, which the plan turns into a switch over all three pages. The plan has tests for this: `RegionEconomicsAddressChangeToOtherRegionShowsOtherRegion` and `RegionEconomicsOtherSessionOfRegionShowsSameRegion`.
  - The page has no delete button, so `DeletionHostRule` is untouched.
  - Maintenance, income and profit are newly shown on a page that needs no login. `SECURITY.md:35` already says that anyone who reaches the port reads every profile's stored figures and names, and `SECURITY.md:51` already covers `/profiles/`. No change to `SECURITY.md` is needed.
  - `.squad/project.md` gets the route under *Network exposure* (plan, *Documentation updates*). Task 6 makes sure the orchestrator writes it.
- **Logging and showing external data.**
  - N3/AC9: the page and builder take no logger. The efficiency files the plan copies have none either (I grepped for `ILogger`: no match in `RegionEfficiency*`, `RegionEfficiencyBuilder.cs` or `RegionEntries.cs`).
  - E9: names are shown as text, never as markup, and a test pins it: `RegionEconomicsRenderShowsMarkupNamesAsText`.
  - The `Error` colour contrast is pinned by the existing `CensioThemeDeltaColoursMeetTextContrast`.
- **Arithmetic on external values.**
  - Maintenance and profit are `int` and summed into `long`. The contract's largest tick has 524,288 entries (about 2^19), so the sum stays below 2^50 and cannot overflow. `RegionEconomicsBuilderBuildSumsDoNotOverflow` tests this.
  - Income is `float?`, finite or no value (`ContractRules.cs:95-97`), summed into `double`. Even 524,288 × `float.MaxValue` stays finite in a double, and `PageFormat.Rate(double?)`/`Group` (`N2`, invariant culture) format it without throwing.
  - Ordering uses integer profit plus ordinal, case-ignoring names, so no NaN and no culture comes into it (N5).
- **Resource bound (N2/AC9).**
  - The view itself is the seam that holds data. `EconomicsRow` and `EconomicsSums` carry only scalars, the key and the name. Nothing in them references `ContractTickEntry`, the tick or the profile state.
  - Rows are capped at 500 (`MaxRows`) by `RegionEconomicsBuilderBuildKeepsFiveHundredRowsByProfitKeyAndGuid`. The rest is one `EconomicsSums` per island plus the region total.
  - During the build, the candidate list and the per-island `RegionIslandEntries` lists are temporary. They are dropped when the build returns, as on the efficiency page.
  - The cost of a build on each page load is accepted risk, stated the same way as for the efficiency page. The Dev measures it on the largest contract tick and writes it into `web-economics.md`. I will check that measurement (command, cases, median and allocated bytes) in the diff review.
- **Measurements.** No security property in the plan depends on library or runtime behavior that the plan does not already pin with a test, so I ran no probes. Blazor's text encoding is pinned by the markup-name test above, and the overflow safety is plain integer width.

#### Findings

1. [NON-BLOCKING] plan.md:5 (*Security areas touched*): `PageAddress` is a listed type of the security area *Parsing of external input* (`.squad/project.md:23`), and the plan adds `PageAddress.EconomicsLink` to it (plan, *Affected projects and types* and *Signatures*). The method only formats two integers and parsing does not change, so the risk is nil. Still, the area is touched and not listed. Smallest fix: append to the line `; Parsing of external input (PageAddress gains the formatter EconomicsLink only; address parsing unchanged)`. The `.squad/project.md` *Parsing* entry needs no change. Recommendation: fix now
