# Plan: Show a deficit as covered when trade routes supply enough of the good

Source: Issue #346 | [spec.md](spec.md)
Tier: standard — the pages' figures and markup change, no security control does.
Security areas touched: Logging and showing external data (`ProfileViewBuilder`, `GoodsViewBuilder`, `GoodsSearch`)

## Problem / root cause

The pages judge a deficit by the island's delta alone; see [spec.md](spec.md).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The count is `entries.Count(entry => PageFormat.IsDeficit(entry.Delta))` per island, summed per region; start page, overview and island list show these sums | `ProfileViewBuilder.Figure`, `CreateRegion`; `Home.razor`, `Regions.razor`, `RegionIslands.razor` | confirmed |
| 2 | Every page's read builds these figures; the region pages, trade routes page and good's page show none of them | `ProfileViewBuilder.Build`; search for `GoodsInDeficit` in `src` | confirmed |
| 3 | `ServerState` publishes a new `StoredProfileState` for each change; the type has only `init` properties | `ServerState.cs` (five creations), `StoredProfileState.cs` | confirmed |
| 4 | A held profile's view is built on the caller's circuit | `PageReader.ReadAsync` | confirmed |
| 5 | Start page, overview and goods search ignore the `TradeRoutes` notice; island list and island page follow it | `DataPageBase.FollowsTradeRoutes`, `OnStateChanged` | confirmed |
| 6 | The delta is generation minus consumption, without trade | `docs/protocol.md`, *AreaProductionStatistics* | confirmed |
| 7 | The sample has 165 deficits, 70 unloaded by a route, 40 covered by the spec's rule | two independent throwaway scripts (Lead, Devil's Advocate) | confirmed |
| 8 | The sample has no lost ship, no problem and no unknown station, so it proves nothing about E1 and E4 | the same scripts | confirmed |
| 9 | `ships` includes the lost ships | to verify: a route with a lost ship in the game, Product Manager, after the merge; `docs/protocol.md` confirms only lost ≤ ships, and the area document states the assumption | unverified |
| 10 | The chart line shares `ColumnGoodsInDeficit` with the tables | `TrendChart.razor.cs`, `LineNames` | confirmed |
| 11 | The tests of `Censio.Server` see public members only | no `InternalsVisibleTo` in `Censio.Server.csproj` | confirmed |
| 12 | The derivation stays within the ceiling of *Approach* at the bounds | to verify: the measurement of AC15, Tester, step 6 | unverified |
| 13 | Record 0137 is released | its commit is in two release tags | confirmed |
| 14 | `web-island-goods.png` shows the old line name | the image read | confirmed |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `DeltaCellCoveredShowsMarkerInTextColour` (both languages), `DeltaCellUncoveredShowsColourOnly`; `IslandDetailCoveredDeficitShowsMarkerAndKeepsDeliveredBy`, `IslandDetailInsufficientSupplyStaysDeficit` | `tests/Censio.Server.Tests/DeltaCellTests.cs`, `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC2 | `DeficitCoverageBuilderComparesRoundedSums` (equal, 0.01 short, own production, supplier's consumption, two suppliers, deltas ±0.004), `DeficitCoverageBuilderAmountBeyondLimitIsNotJudged` (need and surplus both beyond it) | `tests/Censio.Server.Tests/DeficitCoverageBuilderTests.cs` |
| AC3 | `DeficitCoverageBuilderSharedSurplusCountsOnce` (the three cases of S5), `DeficitCoverageBuilderOrderChangesNothing` | as AC2 |
| AC4 | `DeficitCoverageBuilderFollowsStopovers` (one, several, one with its own deficit), `DeficitCoverageBuilderLoopsEndAndCountOnce` (loop, same island, station twice) | as AC2 |
| AC5 | `DeficitCoverageBuilderSupplierInOtherSessionCounts` | as AC2 |
| AC6 | `DeficitCoverageBuilderRouteCountsByShips` (0/0, 2/2, 1/2, 2/1 ships/lost, problems) | as AC2 |
| AC7 | `DeficitCoverageBuilderWithoutRoutesOrGoodsCoversNothing`; `HomeWithoutTradeRoutesCountsEveryDeficit`; the existing route-less tests of the pages | as AC2, `tests/Censio.Server.Tests/HomeTests.cs` |
| AC8 | `DeficitCoverageBuilderUnknownIslandEndsChain`, `DeficitCoverageBuilderKnownIslandWithoutValuesIsStopover` (also with an empty name), `DeficitCoverageBuilderIgnoresMissingDeltaAndGoodZero` | as AC2 |
| AC9 | `DeficitCoverageBuilderRepeatedGoodNeedsSumOfItsDeficits`; `IslandDetailRepeatedGoodMarksEachDeficitRow` | as AC2, `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC10 | `ProfileViewBuilderCoveredDeficitsLeaveFigures`; `HomeCountsOnlyUncoveredDeficits`, `RegionsCountsOnlyUncoveredDeficits`, `RegionIslandsCountsOnlyUncoveredDeficits` | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs`, `tests/Censio.Server.Tests/HomeTests.cs`, `tests/Censio.Server.Tests/RegionsTests.cs`, `tests/Censio.Server.Tests/RegionIslandsTests.cs` |
| AC11 | `GoodsSearchCoveredDeficitShowsMarker`, `GoodsSearchSumRowsKeepColour` | `tests/Censio.Server.Tests/GoodsSearchTests.cs` |
| AC12 | `HomeFollowsTradeRoutesAndTick`, `RegionsFollowsTradeRoutesAndTick`, `RegionIslandsCoverageFollowsTradeRoutesAndTick`, `IslandDetailCoverageFollowsTradeRoutesAndTick`, `GoodsSearchFollowsTradeRoutesAndTick` | the page test files above |
| AC13 | `TrendChartTests` rows of `TrendKind.Figures`; `UiTextsTests` rows of the two new texts | `tests/Censio.Server.Tests/TrendChartTests.cs`, `tests/Censio.Server.Tests/UiTextsTests.cs` |
| AC14 | `ProfileViewBuilderFixtureCoversFortyDeficits` | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs` |
| AC15 | `DeficitCoverageCacheDerivesOncePerState`; `PageReaderWithoutCoverageCountsEveryDeficit`; and manual: Tester, step 6, the measurement of *Approach* | `tests/Censio.Server.Tests/DeficitCoverageCacheTests.cs`, `tests/Censio.Server.Tests/PageReaderTests.cs` |
| AC16 | the existing `ServerDatabaseOpenCurrentSchemaKeepsDataAndReportsOpened` and the version rows of `ContractReaderTests`, unchanged; the Reviewer confirms that the diff touches no contract, migration, setting or log method | `tests/Censio.Server.Data.Tests/ServerDatabaseTests.cs`, `tests/Censio.Contracts.Tests/ContractReaderTests.cs` |

Inputs only one guard rejects: AC6 row 2/2 (lost ships), AC8 a chain whose only link is an unknown island, AC2 need and
surplus both beyond the limit, AC3 a surplus of 3.00 for two needs of 2.00.

## Approach

**The rule** (`DeficitCoverageBuilder`, pure, from one `StoredProfileState`):

1. Known islands are the keys of `state.Islands` and of the latest tick. A route counts when `Ships > LostShips` and
   `Ships > 0`. Product GUID 0 is skipped.
2. Per good and island, the rounded deltas (`PageFormat.Round`) of the entries become whole hundredths (`long`). Need is the
   sum of the negative ones; surplus is the sum of all when none is negative. A good with a need or surplus above
   10^12 hundredths is skipped.
3. Only goods with a need, a surplus and an unload at a counting route are judged. For each supplier a breadth-first search
   over *island loads → route → island unloads* gives the needy islands it reaches; visited islands and routes end loops.
   Nothing limits what a link carries, so the stopovers drop out here and only the pairs supplier–consumer remain (at most
   256 islands in all).
4. A maximum flow over those pairs (greedy first, then augmenting paths) spends each surplus once.
5. An island is *not* covered when its need is unmet, or when it draws flow from a supplier that also reaches an island not
   covered; repeat until nothing changes. What is left is covered in every distribution that delivers the most, whatever
   the order of the input. Every step is a loop, no recursion.

**Where it runs.** `DeficitCoverageCache` keeps one result per `StoredProfileState` in a `ConditionalWeakTable`, so all tabs
share it and it goes with the state. `PageReader` owns the cache and asks it only when the request has `HasCoverage`;
otherwise it passes `DeficitCoverage.None`, and the figures count every deficit (no such page shows them).
`DataPageBase.ReadsDeficitCoverage` is overridden to `true` by the start page, overview, island list, island page and goods
search. `FollowsTradeRoutes` becomes `ReadsTradeRoutes || ReadsDeficitCoverage`, and the override in `RegionIslands` goes.

**Views.** `IsInDeficit` and with it `Delivered by` stay. `IsCovered` of a row is true when the row's own delta is a deficit
and the coverage holds its island and good. `Figure` leaves covered entries out of `GoodsInDeficit`.

**Layout.** `DeltaCell` renders what both tables render today, `<span class="…">` with the delta. When covered the span has no
class, and a `<div class="censio-covered">` with the marker text follows it in the same cell. In `censio.css`,
`.censio-frame .censio-covered` gets `white-space: normal`, as the cells of the goods search do not wrap. Text size and
colour are those of the cell. The sum rows of the goods search and the goods balance keep their markup.

**Texts** (`UiTexts`): `CoveredByTradeRoute` `Covered by trade route` / `Durch Handelsroute gedeckt`; `LineNegativeDelta`
`Goods with negative delta` / `Waren mit negativem Delta`, used by `TrendChart.LineNames` in place of
`ColumnGoodsInDeficit`.

**Ceiling (AC15).** One derivation takes at most 1 second (median of 10, Release) and its result keeps at most 16 MiB, for each
set: (a) the bound set of `web-trade-routes.md` with a tick of 256 islands of 2,048 entries; (b) one good over 52,428
distinct known islands in a chain, 128 suppliers and 128 consumers; (c) as many goods as the bounds allow, each with 128
suppliers and 128 consumers on shared routes and a surplus one hundredth short. The Tester measures with a throwaway test
outside the repository, also one read of each page of AC12 on set (a), and reports the figures for the Dev's document. Past
the ceiling the plan comes back to the Lead.

No path becomes asynchronous. The image build is sensitive to the `.razor` and `wwwroot` changes: the orchestrator runs the
*Image build check*.

Early draft PR: no

## Options considered

1. **Maximum flow per good, covered only when every best split meets the need** (chosen): right for shared suppliers and
   independent of the order.
2. **Compare the sums of all islands connected by routes**: simpler, but one short island makes every other one short, also
   one with a supplier of its own.
3. **Divide a surplus by need among the consumers**: gives a partial amount per island, which the data does not support, and
   misses relief by a second supplier.
4. **Covered when some best split meets the need**: 51 instead of 40 in the sample, but it calls two islands covered of which
   only one can be.
5. **Derive in `ServerState` when a message is stored**: no cost at the first read, but every stored tick pays, also with no
   page open.
6. **Store the coverage in the history**, so the chart could follow: a schema change, and nothing for past ticks.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `DeficitCoverage`, `DeficitCoverageBuilder`, `DeficitCoverageCache`, `ProfileViewRequest`, `Components/DeltaCell` | new |
| `Censio.Server` | `ProfileViewBuilder`, `GoodsViewBuilder`, `GoodRow`, `GoodIslandRow`, `PageReader` | carry the coverage |
| `Censio.Server` | `DataPageBase`, `Home`, `Regions`, `RegionIslands`, `IslandDetail`, `GoodsSearch`, `TrendChart`, `UiTexts`, `wwwroot/css/censio.css` | read, follow, show |

The flow of steps 4 and 5 is a type of its own, file `DeficitFlow.cs`, internal and covered through the builder's tests. Keep
methods short (S3776, RH2008).

## Signatures (for the Dev's skeleton)

`DeficitCoverage` (sealed class):

- `public DeficitCoverage(IEnumerable<(IslandKey Island, int ProductGuid)> covered)`
- `None { get; }` (public static, type DeficitCoverage)
- `public bool IsCovered(IslandKey island, int productGuid)`

`DeficitCoverageBuilder` (static class):

- `public static DeficitCoverage Build(StoredProfileState state)`

`DeficitCoverageCache` (sealed class):

- `public DeficitCoverage Get(StoredProfileState state)`

`ProfileViewRequest` (sealed class, every property optional):

- `Island { get; init; }` (public, type IslandKey?)
- `HasTradeRoutes { get; init; }` (public, type bool)
- `HasCoverage { get; init; }` (public, type bool)
- `Region { get; init; }` (public, type RegionPageRequest?)
- `Goods { get; init; }` (public, type GoodsRequest?)

Existing types:

- `public static ProfileView Build(StoredProfileState state, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, ProfileViewRequest request, DeficitCoverage coverage)` in `ProfileViewBuilder`; the overload with seven parameters stays and passes `None`
- `public static GoodsView Build(IReadOnlyList<RegionView> regions, IReadOnlyDictionary<IslandKey, ContractTickIsland> tickIslands, PageCatalog? catalog, IReadOnlySet<string>? missingIcons, GoodsRequest request, DeficitCoverage coverage)` in `GoodsViewBuilder`, in place of the one with five
- `public Task<PageRead> ReadAsync(Guid profileId, ProfileViewRequest request, CancellationToken cancellationToken)` in `PageReader`; the other overloads stay and call it without coverage
- `IsCovered { get; init; }` (public, type bool) in `GoodRow` and in `GoodIslandRow`
- `ReadsDeficitCoverage { get; }` (protected virtual, type bool) in `DataPageBase`
- `CoveredByTradeRoute { get; init; }` (public required, type string) and `LineNegativeDelta { get; init; }` (public required, type string) in `UiTexts`, real in the skeleton

`DeltaCell` (component; its markup is empty in the skeleton):

- `Delta { get; set; }` (public, type float?)
- `IsCovered { get; set; }` (public, type bool)
- `Language { get; set; }` (public, type UiLanguage)
- `Texts { get; set; }` (public, type UiTexts)

## Test files

New: `DeficitCoverageBuilderTests.cs`, `DeficitCoverageCacheTests.cs`, `DeltaCellTests.cs`; extended: `IslandDetailTests.cs`,
`GoodsSearchTests.cs`, `HomeTests.cs`, `RegionsTests.cs`, `RegionIslandsTests.cs`, `ProfileViewBuilderTests.cs`,
`PageReaderTests.cs`, `TrendChartTests.cs`, `UiTextsTests.cs`, all in `tests/Censio.Server.Tests/`.

Existing tests the change affects:

- The Dev, with the skeleton: the eight calls of `GoodsViewBuilder.Build` in `GoodsViewBuilderTests.cs` get
  `DeficitCoverage.None`.
- The Tester: `RegionsIgnoresTradeRoutesNotice` is replaced by `RegionsFollowsTradeRoutesAndTick`;
  `GoodsSearchOtherProfileOrTradeRoutesNoticeLeavesPage` keeps only the other profile's tick (new name
  `GoodsSearchOtherProfileLeavesPage`); the four `TrendKind.Figures` rows of `TrendChartTests.cs` with the old line name.
- Unchanged: the route tests of `IslandDetailTests.cs` compare the two delivery columns, not the delta cell; the fixture
  test with 165 deficits counts `Deliveries`; the trade-routes tests of the region pages, which still ignore the notice.

No unit test covers `censio.css` (no coverage is taken of it): the orchestrator looks at both pages in a headless browser
before step 9, on a replay of the sample, at a narrow and a wide window.

## Areas

- `docs/areas/web-coverage.md` (+1000 words), new: the terms, the rule, the counting routes, the edge cases, the marker, what
  the figures count, live updates, limits, ceiling and measurements. Scope for the index: the coverage of a deficit by trade
  routes and where the pages show it.
- `docs/areas/web-pages.md` (+0 words): at its limit, so each edit replaces words.
- `docs/areas/web-trade-routes.md` (+50 words)
- `docs/areas/web-goods.md` (+50 words)
- `docs/areas/web-charts.md` (+0 words): at its limit, as `web-pages.md`.
- `docs/areas/web-balance.md` (+20 words)
- `docs/areas/server.md` (+10 words)
- `docs/areas/history.md` (+10 words)

## Documentation updates

Owner: the Dev, against the green code.

- `docs/areas/web-coverage.md` with its row in `docs/areas/README.md` and record 0151 under *Related decisions*. It states the assumption of E1, that the latest stored
  set counts whatever its age, and that the marker compares production and consumption only.
- `docs/areas/web-pages.md`: *Key figures* (goods in deficit without the covered ones, link); *Number formats* (the count
  follows the rounded value; the `Error` colour except a covered deficit); *Live updates* ("only the trade-routes page, the
  island list and the island page": now also start page, overview and goods search).
- `docs/areas/web-trade-routes.md`: *Stops and deliveries* (a deficit stays one for `Delivered by` when covered), *Live
  updates*, and the new record under *Related decisions*.
- `docs/areas/web-goods.md`: the result's delta with the marker; *Live updates* ("a stored trade-routes message leaves every
  address of the page unchanged" is no longer true).
- `docs/areas/web-charts.md`: the line's name in the overview, in the colours and its German name, no longer "the table
  columns"; the tick's values are the key figures with every negative delta counted.
- `docs/areas/web-balance.md`: *Columns and statuses* ("the trade-routes message names no goods" is wrong); *The count of
  `Goods in deficit`* (covered deficits are a second reason for the difference).
- `docs/areas/server.md`: `Latest data` also follows the trade routes.
- `docs/areas/history.md`: the figures point counts every negative delta, no longer "as *Key figures* count them".
- `docs/USER_GUIDE.md`, English and German: *Start page* (what the count leaves out), *Regions and islands* (red except when
  covered; the marker and its limit), *Goods balance* (the reason for the difference), *Goods search* (the marker),
  *Charts* (the line's name). The alt text stays, as it describes the image.
- `README.md`, English and German: the feature line "Live and history" names the marker.
- `.squad/project.md` (+6 words): in *Logging and showing external data* `DeficitCoverageBuilder`, `DeltaCell` and the link to
  the new area document; the orchestrator writes it.

`docs/images/web-island-goods.png` keeps the old line name until the next release preparation, as record 0121 provides.

## Architecture check

`docs/ARCHITECTURE.md` names neither deficits nor the builders; no guarantee of `.squad/project.md` changes. The data flow
stays: pages read the held state through `PageReader`.

## Security considerations

- [x] No new limit on parsed input; E8 bounds already parsed numbers, and the contract's bounds limit routes and entries. A
  sender needs the ingest token; the cost it can cause is the measured ceiling, once per stored message and not per tab.
- [x] No exception reaches a user: the builder throws none on any accepted message. The marker is a fixed text, and no name
  is rendered in a new place.

## Decision records

- `docs/decisions/0151-deficit-covered-when-every-best-split-of-the-suppliers-surplus-meets-it.md` (Proposed), amends 0137

## Out of scope / follow-ups

The spec's *Out of scope*: #349, #354, #358. At the next release preparation: a new `web-island-goods.png` with its alt text.
