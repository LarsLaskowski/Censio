# Plan: Hide the entry with product GUID 0 (Ware 0) from the goods views

Source: Issue #318
Tier: standard — a behavior change of what the pages list and count, with no security control created, changed or removed.
Security areas touched: Logging and showing external data (`ProfileViewBuilder`, `GoodsViewBuilder`, `RegionBalanceBuilder`, `RegionEfficiencyBuilder`, `RegionEconomicsBuilder`, `RegionWorkforceBuilder` through `RegionEntries`); Server database (`HistoryStore`'s figure and island-buildings reads, read statements only)

## Problem / root cause

The pipe sends per island an entry with product GUID 0 (facts 2–4). The server shows every entry as a good:
`ProfileViewBuilder.Build` (lines 87–99) makes a row of each entry, and `PageNames.Good` (lines 34–41) names GUID 0
`Good 0` / `Ware 0` from `GoodFallbackFormat`. `ProfileViewBuilder.Figure` (lines 261–274) counts it as a produced good
(building count above 0) and adds its buildings; `RegionEntries.FirstEntries` / `HasValues` hand it to the four region
builders; `GoodsViewBuilder.CollectRegion` (lines 76–97) lists it as a good. The history's overview chart and island
sparklines count it too (`HistoryStore`, fact 6).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | `Good 0` / `Ware 0` is the fallback name of a GUID the catalog lacks; no icon | `PageNames.cs` 34–41, `UiTexts.cs` `GoodFallbackFormat` | confirmed |
| 2 | Fixtures carry the entry in every tick with data, exactly one per island, on the same islands: `long-session.jsonl` 31 of 31 ticks, 10 of 24 islands, 310 entries; `protocol-3-session.jsonl` 4 ticks, 10 of 25, 40; `protocol-3-trade-routes.jsonl` 11 ticks, 11 of 25, 121; never an island's first entry | probe in a scratch worktree: each fixture replayed through `PipeReplayStream` + `PipeTickAssembler` (as `GameCatalogReaderTests.ReadPipeGuidsAsync` does), entries with GUID 0 counted per tick and island | confirmed |
| 3 | Its values: generation, consumption, delta, perfect generation and consumption, maintenance, income, profit all 0; building count 1–6; summed and average productivity non-zero (17–120 % after the anonymiser's perturbation); workforce map one pair, GUID 0 amount 0; building map one pair of building GUID 77954, 77955 or (third fixture) 152268, summing to the building count | same probe | confirmed |
| 4 | No source the session can read states what the game means by GUID 0, so the plan decides on the evidence (record 0131) and `protocol.md` states the meaning as *assumed*: buildings that produce no good | `protocol.md`, `docs/areas/pipe.md` and `docs/areas/contract.md` name no GUID 0 (the reference reader they cite was not opened in this session); the building GUIDs of fact 3 are not named in the session (the catalog tests that resolve them are opt-in and write no names) | confirmed |
| 5 | The server's only readers of tick entries for pages: `ProfileViewBuilder` (rows, `RowCount`, `Figure`, region sums 245–252), `RegionEntries` (used by `RegionBalanceBuilder` 38/60, `RegionEfficiencyBuilder` 37/64, `RegionEconomicsBuilder` 37/65, `RegionWorkforceBuilder` 43/84), `GoodsViewBuilder.CollectRegion` | `grep` of `ContractTickEntry`, `.Entries`, `ProductGuid`, `BuildingCount` in `src/Censio.Server` | confirmed |
| 6 | The history's overview figures and island-buildings sparkline count every stored entry: `ReadTickFiguresAsync`, `ReadHourlyFiguresAsync`, `AddFiguresRow`/`CreateFiguresHour` over `TickFiguresFromSql` / `HourlyFiguresFromSql` (lines 290–301), and `TickIslandsTrendSql` / `HourlyIslandsTrendSql` (204–218); `history.md` (*A figures point*) and `web-charts.md` say a figures point equals the page's key figures | `HistoryStore.cs`; the docs named | confirmed |
| 7 | The goods trend reads take their products from the shown rows (`IslandDetail.razor.cs` 280), so they need no change | code | confirmed |
| 8 | `/profiles/{p}/goods/0` gives a result whose `Regions` is empty when no island carries GUID 0, and the page then shows `No island carries this good in the latest tick.` | `GoodsViewBuilder` 44–46, `GoodsSearch.razor` 67–70 | confirmed |
| 9 | Tests with a GUID 0 input: `RegionEfficiencyBuilderTests` line 159; fixture-derived expectations in `PageReaderTests` (`ExpectedGoods`, `ExpectedEfficiencyRows`, `FirstEntries`) and `TrendReaderTests.DescribeKeyFigures`; `ServerStoreTests.CreateBoundEntry` (stores and reads back only, unaffected) | `grep` | confirmed |
| 10 | The changed files carry no analyzer diagnostic today | *Analyzer gate* in a scratch worktree with each file below touched: 0 diagnostics, PASS | confirmed |
| 11 | The issue's claim that the game-data tests skip GUID 0 | `GameCatalogReaderTests.cs` 2372–2375 | confirmed |
| 12 | The Companion's diagnostics view shows GUID 0 as `0` on purpose (raw data) | `DiagnosticsViewTests.DiagnosticsViewCreateShowsZeroAsNumber` | confirmed |

## Acceptance criteria

- AC1: The island's goods table (`ProfileView.Rows`) holds no row for product GUID 0, and `RowCount` (the `<n>` of
  `Showing 500 of <n> goods.`) does not count it; the rendered island page shows neither `Good 0` nor `Ware 0`, in English
  and German.
- AC2: The goods search list (`GoodsView.Goods`) holds no item of GUID 0, so `GoodsMatcher.Find` for `0`, `Good` and
  `Ware` returns none; a request for GUID 0 gives a result with no region (the page's `No island carries this good in the
  latest tick.`).
- AC3: An island's key figures leave the entry out of all three figures, buildings included: an island with two goods
  (buildings 2 and 3, deltas `-1` and `1`) and a GUID 0 entry (buildings 1, delta `-1`) gives buildings 5, produced goods
  2, goods in deficit 1, and its region the same sums; an island whose only entries have GUID 0 has no figures (`–`), as
  does a region of only such islands.
- AC4: The balance, efficiency, economics and workforce views list no row of GUID 0 and add nothing of it to a sum, an
  island productivity or a workforce cell; a region whose islands carry only GUID 0 entries has no values (`HasValues`
  false).
- AC5: The history's figures points (ticks, hourly points, hourly resolution) and the island-buildings points leave out
  entries of GUID 0 as AC3 does; an island whose only entries have GUID 0 gives no figures value and no buildings point.
- AC6: Storing, the fold and the series read keep the entry: a stored tick read back, and the good trend of product 0
  before and after the fold, carry it.
- AC7: A tick without a GUID 0 entry gives the same views and history reads as before.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `ProfileViewBuilderBuildZeroProductGuidGivesNoRow`; `IslandDetailZeroProductGuidShowsNoFallbackName` (`DataRow` English, German) | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs`; `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC2 | `GoodsViewBuilderBuildZeroProductGuidIsNotListed`; `GoodsViewBuilderBuildZeroProductGuidRequestGivesNoRegion` | `tests/Censio.Server.Tests/GoodsViewBuilderTests.cs` |
| AC3 | `ProfileViewBuilderBuildZeroProductGuidCountsInNoFigure`; `ProfileViewBuilderBuildOnlyZeroProductGuidGivesNoFigures` | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs` |
| AC4 | `RegionBalanceBuilderBuildZeroProductGuidIsNotListed`; `RegionBalanceBuilderBuildOnlyZeroProductGuidHasNoValues`; `RegionEfficiencyBuilderBuildZeroProductGuidIsNotListedOrWeighted`; `RegionEconomicsBuilderBuildZeroProductGuidIsNotListedOrSummed`; `RegionWorkforceBuilderBuildZeroProductGuidIsNotSummed` | `tests/Censio.Server.Tests/RegionBalanceBuilderTests.cs`; `RegionEfficiencyBuilderTests.cs`; `RegionEconomicsBuilderTests.cs`; `RegionWorkforceBuilderTests.cs` (all in `tests/Censio.Server.Tests/`) |
| AC5 | `HistoryStoreReadFiguresTrendSkipsZeroProductGuid` (a tick, the same tick folded, and the hourly resolution); `HistoryStoreReadIslandsTrendSkipsZeroProductGuid` (tick and hourly point; an island with only GUID 0 absent); `TrendReaderFixtureFiguresMatchKeyFiguresPerTick` adapted (real sample) | `tests/Censio.Server.Data.Tests/HistoryStoreTests.cs`; `tests/Censio.Server.Tests/TrendReaderTests.cs` |
| AC6 | `HistoryStoreZeroProductGuidIsStoredAndFolded` | `tests/Censio.Server.Data.Tests/HistoryStoreTests.cs` |
| AC7 | the existing suites of the test files above, unchanged except the adaptations under *Test files*; the adapted `PageReaderTests` fixture tests (real sample) | as above, `tests/Censio.Server.Tests/PageReaderTests.cs` |

The AC4 and AC5 synthetic GUID 0 entries carry non-zero values the real entry lacks (a negative delta, maintenance,
workforce amount, summed productivity), so a missing filter changes a figure; the fixture tests show the real shape.

## Approach

Early draft PR: no

No new user-visible output: rows, items and figures disappear; every text stays as it is.

1. **One predicate, one home.** New `src/Censio.Server/ShownEntries.cs`, `internal static class ShownEntries`
   (region `Methods`): `IsShown(ContractTickEntry entry)` is `entry.ProductGuid != 0`, with the XML doc naming record
   0131; `Of(ContractTickIsland island)` returns the island's entries that pass, in tick order. Every page reader uses it:
   - `ProfileViewBuilder.Build`: `entries` is `ShownEntries.Of(shownIsland)` (rows and `RowCount`).
   - `ProfileViewBuilder.Figure`: works on `ShownEntries.Of(island)`; `null` when that list is empty.
   - `RegionEntries.HasValues`: an island counts when one of its entries is shown; `FirstEntries`: the `Where` keeps
     `ShownEntries.IsShown(candidate) && seen.Add(candidate.ProductGuid)` — the four region builders follow unchanged.
   - `GoodsViewBuilder.CollectRegion`: the same `Where` condition.
2. **History reads.** In `HistoryStore`, one private constant `ShownEntrySql` (`e."ProductGuid" <> 0`, its XML doc
   naming record 0131) is added to the entries `JOIN` of `TickFiguresFromSql`, `HourlyFiguresFromSql`,
   `TickIslandsTrendSql` and `HourlyIslandsTrendSql` (`ON … AND ` + the constant). That covers all six figure and
   island-buildings statements; the C# accumulation stays as it is. Not changed: the series, good and goods reads (per
   product), `TickHasEntrySql` / `HourlyHasEntrySql` (`HasNoEntries` marks a load's empty tick), the writer, the fold,
   retention, deletion, merge.
3. Nothing changes in `Censio.Pipe`, `Censio.Contracts`, the ingest or the Companion.

## Options considered

1. **Filter in the page readers and the history's figure and island-buildings reads, buildings included** (chosen).
2. **As 1, but keep the GUID 0 buildings in the buildings figure and sparkline** — lost: the figure exceeds the shown
   rows with nothing on the page to explain it, the meaning is unconfirmed (fact 4), and the three figure reads would need
   the product per row.
3. **View builders only, history untouched (the issue's literal AC6)** — lost: the overview chart and the island
   sparklines would disagree with the table figures they are documented to equal (fact 6).
4. **Drop it at ingest or in the Companion** — lost: changes what is stored and sent, leaves it in stored history, and
   the issue rules it out.
5. **Hide only the table row** — lost: figures, region pages and search keep counting it (issue, *To find out first* 3).

The issue's AC6 ("no change in `Censio.Server.Data`") is refined to AC5/AC6: stored data stays unchanged, the reads change.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `ShownEntries.cs` (new) | the predicate and the filtered list |
| Censio.Server | `ProfileViewBuilder.cs`, `RegionEntries.cs`, `GoodsViewBuilder.cs` | use it (Approach 1) |
| Censio.Server.Data | `HistoryStore.cs` | `ShownEntrySql` in four statements (Approach 2) |

## Signatures (for the Dev's skeleton)

None: no test calls a new or changed member. `ShownEntries` is internal and reached only through the public builders and
`HistoryStore`; the skeleton step does not apply, and every plan test fails on today's code.

## Test files

The files of *Tests per criterion*. Existing tests the Tester adapts:

- `RegionEfficiencyBuilderTests.RegionEfficiencyBuilderBuildTinyPerfectGenerationGivesFiniteRatioSortedLastOfValues`: its
  row without efficiency `Entry(0, …)` takes GUID 1000; its assertions stay.
- `PageReaderTests`: `ExpectedGoods`, `ExpectedEfficiencyRows` and `FirstEntries` skip GUID 0 entries (an island left
  with none gives `NoValues`), and the fixture tests using them assert that the replayed tick holds GUID 0 entries, or
  they would prove less.
- `TrendReaderTests.DescribeKeyFigures` skips GUID 0 entries; the test gains `[TestCategory("AC5")]` and the same
  "holds GUID 0" assertion.

Files no unit test can cover: none.

## Areas

- `docs/areas/web-pages.md (+90 words)` — *Key figures*: the GUID 0 rule (no good: in no row, list, result or figure,
  buildings included; an island with only such entries has no figures), linking record 0131 and `protocol.md`; *Island
  detail*: one row per entry of a good, `<n>` likewise.
- `docs/areas/web-goods.md (+30 words)` — *List and matching*: GUID 0 not listed; *Result*: `/goods/0` shows `No island
  carries…`.
- `docs/areas/web-balance.md (+15 words)`, `web-efficiency.md (+15 words)`, `web-economics.md (+15 words)`,
  `web-workforce.md (+15 words)` — *What is listed*: GUID 0 entries left out, linking web-pages *Key figures*
  (efficiency and economics: "every first entry is a row" becomes every first entry of a good).
- `docs/areas/history.md (+40 words)` — *A figures point*: GUID 0 left out of the figures reads; storing and the fold
  keep it.
- `docs/areas/web-trends.md (+20 words)` — *Buildings of a set of islands*: GUID 0 left out.
- `docs/areas/web-charts.md (+10 words)` — the hourly overview figures: "the hour's goods" excludes GUID 0.

## Documentation updates

All by the Dev, after the code is green:

- the area documents above;
- `docs/protocol.md (+90 words)` — *AreaProductionStatistics*: a bullet with facts 2–3 as *confirmed* (counts of the
  90-minute recording, the version 3 recordings' counts as theirs, no frame or name) and the meaning as *assumed*
  (buildings that produce no good; no source names GUID 0);
- `README.md`, `docs/USER_GUIDE.md`, `docs/ARCHITECTURE.md`, `.squad/project.md`: none (no text there names the entry, a
  type or a guarantee that changes).

## Architecture check

The history guarantee (record 0021) holds: no stored row, fold or retention rule changes; only read statements filter.
The contract, ingest and Companion are unchanged. Reads stay in their transactions and gate; the extra join condition
adds no statement.

## Security considerations

- [x] No limits: no parsed input changes.
- [x] No new exception or user-visible failure text.

The pages show less external data; the SQL condition is a constant, no value is formatted into a statement.

## Decision records

- `docs/decisions/0131-entry-with-product-guid-0-is-no-good-on-the-pages-the-history-keeps-it.md` (Proposed), amending
  the released 0122–0126 (unedited).

## Out of scope / follow-ups

- A good page typed by hand for GUID 0 (`/profiles/{p}/islands/…/goods/0`) still reads stored values; no page links
  there (record 0131, *Consequences*).
- The Companion's diagnostics view (fact 12), the catalog extraction, non-zero GUIDs the catalog lacks.

## Challenge notes

Devil's Advocate, plan mode: issue #318 (`/home/user/Censio/specs/issue-318/plan.md`)

The plan holds up. I found no major objection and two minor ones.

**What I checked and found to be right:**
- **Root cause:** it is where the plan says. `ProfileViewBuilder.Build` (lines 87–99) takes `shownIsland.Entries` unfiltered, and `Figure` (lines 261–274) sums and counts every entry. `RegionEntries.HasValues` and `FirstEntries` (lines 20 and 33–40) do not filter, and neither does `GoodsViewBuilder.CollectRegion` (line 78).
- **No missed reader:** a grep for `.Entries`, `ProductGuid` and `BuildingCount` in `src/Censio.Server` turns up no other reader of tick entries. The four region builders all go through `RegionEntries`.
- **History reads:** all six figure and island-buildings statements are built from `TickFiguresFromSql`, `HourlyFiguresFromSql`, `TickIslandsTrendSql` and `HourlyIslandsTrendSql` (`HistoryStore.cs` lines 165–180, 204–218 and 290–301). One extra join condition therefore covers the tick read, the hourly read and the hourly-resolution path (`AccumulateFiguresAsync`, line 1325). The per-product good and series reads rightly stay unchanged.
- **AC3 fails on today's code:** with today's code the AC3 figures come out as buildings 6, produced 3, in deficit 2. After the fix they are 5, 2, 1, as the criterion says.
- **Options:** the choice of options is well argued. Filtering only in the view builders would break the documented rule that the charts' figures equal the page's key figures (`history.md`, *A figures point*).

**Minor objections**

1. **minor: the decision record leaves out 0126.** Record 0131 (`docs/decisions/0131-…md`, *Supersedes*) and the plan's *Decision records* section name only 0122–0125. But AC4 also changes the workforce page, whose record 0126 is in the v1.1.0 tag (`git ls-tree v1.1.0 docs/decisions/`). Instruction to the Lead/Dev: add 0126 to the amended records in 0131's *Supersedes* line and in the plan. It is a record-keeping gap, not a change to the build.

2. **minor: AC2's "returns none" is only true with a particular test catalog.** `GoodsMatcher.Find` (`src/Censio.Server/GoodsMatcher.cs`) matches by a substring of the English or German name. Any other good in the test that has no catalog entry gets a fallback name like `Good 1000` / `Ware 1000`, which still matches `0`, `Good` and `Ware`. The test may also fail to fail on today's code if it misses the GUID 0 item. Instruction to the Tester: assert that the result holds no item with product GUID 0, or give every other good a catalog name without `0`, `Good` or `Ware`. Also note that `/goods/0` still shows the heading `Good 0` / `Ware 0` above the `No island carries this good in the latest tick.` text: `GoodsViewBuilder` lines 44–46 call `CreateItem(requested, …)` and `GoodsSearch.razor` renders the heading before that text, as it does for any unknown GUID. So the AC2 test asserts only the "no region" text, not that the name is absent.
