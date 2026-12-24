# Plan: Show on the island page where trade routes deliver its goods to

Source: Issue #350 | [spec.md](spec.md)
Tier: standard — new user-visible behavior of an existing page that creates, changes or removes no security control
Security areas touched: Logging and showing external data (`ProfileViewBuilder`, `DeliveryCell`, the island page)

## Problem / root cause

The island page shows only the routes that bring a good, not those that take it away: [spec.md](spec.md), *Problem*.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | `Delivered by` covers only goods in deficit that a route unloads here | `ProfileViewBuilder.CreateDeliveries` gets the GUIDs of the rows with `IsInDeficit`; `FindSources` starts from `Unloads` at the shown island | confirmed |
| 2 | Each station carries its loads and unloads; no contract change or extra read is needed | `ContractTradeRouteStation.Loads`, `.Unloads`; `CreateTradeRoutes` reads them from the profile state | confirmed |
| 3 | `Delivered by` is absent without trade routes and for a set with routes but no good, present for a set without a route | `HasGoodsToTell`, `Deliveries` is `null` otherwise; `IslandDetail.razor` tests it | confirmed |
| 4 | Limit, order, names and links are in `DeliveryCell` and hold for any `RouteDelivery` | `DeliveryCell.razor`: `OrderDeliveries`, `MaxRoutes`, `PageNames.Station`, `IslandAddresses.Find` | confirmed |
| 5 | A set holds at most 116,508 goods, loads and unloads together, 256 a station | `docs/areas/contract.md`, *Bounds* | confirmed |
| 6 | Both columns together name at most as many routes and islands as the set has goods | A route in `Delivered by` uses an unload here, its island a load elsewhere; in `Delivered to` a load here and an unload elsewhere; duplicates are dropped | confirmed |
| 7 | At most 500 rows are shown, GUID 0 never | `ProfileView.MaxRows`, `ShownEntries` | confirmed |
| 8 | The C# and Razor files to edit carry no analyzer diagnostic today | *Analyzer gate* on a scratch worktree with each of them touched: 0 diagnostics, PASS | confirmed |
| 9 | Record 0137 is released (tag v1.2.0), 0142 and 0143 are not | `git ls-tree v1.2.0 docs/decisions/` | confirmed |
| 10 | Memory of an island page whose `Delivered to` is filled at the bounds | to verify: *Measurement* in *Approach*, Dev, step 6 before the documentation | unverified |

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `IslandDetailDeliveredToIsLastColumn` (English and German, a set with goods and a set without a route); absence: the existing `IslandDetailRoutesWithoutGoodsHideOnlyColumn` and `IslandDetailWithoutTradeRoutesShowsNoColumnOrSection` | `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC1 | `UiTextsTradeRouteLinksInBothLanguages` with rows for both new texts | `tests/Censio.Server.Tests/UiTextsTests.cs` |
| AC2 | `ProfileViewBuilderOutgoingDeliveryIgnoresBalance` (deficit, zero, surplus, no delta) | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs` |
| AC2 | `IslandDetailDeliveredToFilledForEveryBalance` (`Delivered by` keeps `No route` for the deficit and is empty for the others) | `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC3 | `ProfileViewBuilderOutgoingDeliveryNamesIslandsOnce` (repeated goods, two stations here, an island twice, the shown island also unloading) | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs` |
| AC3 | `DeliveryCellOutgoingNamesRouteThenIslands` (`to` / `nach`, separators outside links) | `tests/Censio.Server.Tests/DeliveryCellTests.cs` |
| AC4 | `DeliveryCellOutgoingWithoutRouteIsEmpty` (both languages) | `tests/Censio.Server.Tests/DeliveryCellTests.cs` |
| AC4 | `ProfileViewBuilderOutgoingDeliveryNeedsLoadHere` (a route that only unloads the good here gives none, one that loads it gives one) | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs` |
| AC5 | `DeliveryCellOutgoingShowsThreeRoutesThenCount` | `tests/Censio.Server.Tests/DeliveryCellTests.cs` |
| AC6 | `DeliveryCellOutgoingWithoutIslandShowsNameAlone` | `tests/Censio.Server.Tests/DeliveryCellTests.cs` |
| AC7 | `DeliveryCellOutgoingKnownIslandLinksUnknownIsPlainText` (with an unnamed route and names that look like markup) | `tests/Censio.Server.Tests/DeliveryCellTests.cs` |
| AC8 | `IslandDetailDeliveredToFollowsMessageAndLanguage`, `IslandDetailDeliveredToIslandBecomesLinkWithTick` | `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC9 | `ProfileViewBuilderOutgoingDeliveryOnlyForShownRows` (a loaded good the tick lacks, one in row 501, one shown: only the last has a delivery and the rows stay) | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs` |
| AC10 | `ProfileViewBuilderOutgoingDeliverySharesStopsAndNames`, `ProfileViewBuilderDeliveriesStayWithinGoodsOfSet` | `tests/Censio.Server.Tests/ProfileViewBuilderTests.cs` |
| AC11 | manual: the Reviewer checks that `docs/areas/web-trade-routes.md` states the bound and the measured case as AC11 asks, against the Dev's reported measurement | — |

Deferred to step 6, because they pass on the skeleton: the new rows of `UiTextsTradeRouteLinksInBothLanguages` and
`DeliveryCellOutgoingWithoutIslandShowsNameAlone`.

`ProfileViewBuilderDeliveriesStayWithinGoodsOfSet` counts the routes and islands of `Deliveries` and `OutgoingDeliveries`
of a set in which routes load and unload the same good here and elsewhere, with every good repeated at its station, and
compares the sum with the set's distinct goods per station: equal (every good is in deficit here and used by both
columns), so a missing `Distinct` or a doubled entry fails it.

## Approach

- **One cell, one search, two directions.** `DeliveryCell` gets the parameter `IsOutgoing`: it selects
  `DeliveryDestinationsPrefix` instead of `DeliverySourcesPrefix`, and renders nothing instead of `NoDeliveringRoute` when there
  is no route. Everything else stays common. In `ProfileViewBuilder`, `CreateDeliveries` and `FindSources` (renamed
  `FindIslands`) take the products asked for and two selectors of a station's goods, those handled here and those handled at
  the other islands: unloads and loads for `Deliveries`, loads and unloads for `OutgoingDeliveries`.
- **Which goods.** `Deliveries` keeps the rows in deficit; `OutgoingDeliveries` takes the product GUIDs of all shown rows.
  Both are `null` under the one condition that exists (`HasGoodsToTell`), evaluated once.
- **`RouteDelivery.Sources` becomes `Islands`**, since it holds the other end of either direction.
- **Layout.** `Delivered to` is a plain text header after `Delivered by`, the last column. Its cell holds one
  `div.censio-island-links` per route, `<route link> to <island link>, <island link>`, then the `div` of the count, exactly as
  in `Delivered by`. The page renders the cell for every row; it is empty without a route.
- **Measurement** (AC11, Dev, before the area document is written): a throwaway test outside the repository, as *Memory* of the
  area document describes its method, three runs. New case *both directions*: two routes, each with one station at the shown
  island that loads 128 and unloads 128 distinct goods, all 512 among the island's entries and in deficit, and 454 or 455 other stations over the other 255
  islands that unload the loaded goods and load the unloaded ones until the set holds 116,508 goods; names of 765 ASCII characters.
  Report the derived view, the tab after its first render and after each of two live updates. Run *two routes* too, before
  and after the change, so the table says what the column costs when it is empty. The rows of the other cases keep their
  figures, with a sentence that they were measured before the column.

Early draft PR: no

## Options considered

- **One column for both directions** (the issue leaves it open): lost, see the record 0144.
- **Fill the column for goods in surplus only**: lost, a route can load a good the island lacks (3 of 69 pairs in the fixture).
- **A second component for the outgoing cell**: lost, it would copy the limit, order, names and links.
- **Two text parameters on `DeliveryCell` instead of `IsOutgoing`**: lost, every caller would have to pass a matching pair.
- **Keep the name `Sources`**: lost, it would be wrong for half of its uses; three test files follow mechanically.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `ProfileViewBuilder.cs` | both directions from one search |
| `Censio.Server` | `TradeRoutesView.cs`, `RouteDelivery.cs` | new property, renamed property, summaries |
| `Censio.Server` | `Components/DeliveryCell.razor`, `.razor.cs` | `IsOutgoing`, summaries |
| `Censio.Server` | `Components/Pages/IslandDetail.razor` | the column |
| `Censio.Server` | `UiTexts.cs` | two texts, each in English and German |

## Signatures (for the Dev's skeleton)

- `TradeRoutesView.OutgoingDeliveries`, `RouteDelivery.Islands`, `DeliveryCell.IsOutgoing`, `UiTexts.ColumnDeliveredTo`
  ("Delivered to" / "Geliefert an"), `UiTexts.DeliveryDestinationsPrefix` ("to" / "nach")
- Deleted: `RouteDelivery.Sources`, replaced by `RouteDelivery.Islands`.

```csharp
public IReadOnlyDictionary<int, IReadOnlyList<RouteDelivery>>? OutgoingDeliveries { get; init; } // TradeRoutesView

public required IReadOnlyList<TradeRouteStop> Islands { get; init; }                             // RouteDelivery

[Parameter]
public bool IsOutgoing { get; set; }                                                             // DeliveryCell

public required string ColumnDeliveredTo { get; init; }                                          // UiTexts

public required string DeliveryDestinationsPrefix { get; init; }                                 // UiTexts
```

The skeleton holds the rename (in the view builder, the cell's markup and the call sites below) and both texts for real.
`OutgoingDeliveries` stays unset and `IsOutgoing` unread, so the tests of the cell, the view and the page fail at their assertions;
the page gets no new column yet.

## Test files

`DeliveryCellTests.cs`, `IslandDetailTests.cs`, `ProfileViewBuilderTests.cs` and `UiTextsTests.cs` in `tests/Censio.Server.Tests/`.

- **Rename, Dev in step 4, mechanically:** `Sources` in the helper `Delivery` of `DeliveryCellTests`; in
  `ProfileViewBuilderFixtureDeliveriesMatchFacts`, `ProfileViewBuilderDeliverySourcesShareStopsAndNames` and the helper
  `DescribeDeliveries` of `ProfileViewBuilderTests`; in `CensioStyleSheetStationLinksLookLikeRouteLinks` of `TradeRoutesTableTests`.
- **`Delivered by` is no longer the last column, Tester in step 5:** the tests of `IslandDetailTests` that read it as the last
  header or cell (`[^1]`, `td:last-child`) address it as the column before the last:
  `IslandDetailWithoutStoppingRouteShowsText`, `IslandDetailGoodNotInDeficitHasEmptyCell`, `IslandDetailDeliverySourceLinksToIsland`,
  `IslandDetailUnknownStationIsPlainText` (its goods table only) and the helper `DeliveryIslandLinks`. Until step 6 they fail with
  the new ones.

Files no unit test can cover: none.

## Areas

- `docs/areas/web-trade-routes.md` (+300 words)
- `docs/areas/web-pages.md` (+5 words)

## Documentation updates

All by the Dev, against the code as built:

- `docs/areas/web-trade-routes.md` (+300 words): *Scope* (delivers or takes away a good); *Stops and deliveries* (a route
  **takes** a good from an island when it loads it at a station there); *Island list and island page* (`Delivered by` is no longer
  the last column; the new column, its lines, limit, fallbacks and empty cell; both absent under one condition; the sentence
  on goods without a row); *Links and highlight* (names after `to` / `nach`, no prefix inside a link); *Live updates* ("station or
  loading island" also names an unloading one); *Limits and errors* (references for both columns, the bound over loads and unloads);
  *Memory* (the new case); *Related decisions* (0144).
- `docs/areas/web-pages.md` (+5 words): the sentence "With trade routes the table gets a column `Delivered by`" names both columns.
- `docs/USER_GUIDE.md`, *Regions and islands* / *Regionen und Inseln*: `Delivered to` / `Geliefert an` names, whatever the
  balance, the routes that load the good at the island and the islands where they unload it; an empty cell means that no route
  loads it there.
- `README.md`, *Live and history* and its German counterpart: the island pages also name the routes that take a good away.

Checked without a hit: `docs/ARCHITECTURE.md`, `docs/areas/web-ui.md`, `docs/areas/README.md` ("deliveries" covers both), `docs/UNIT_TESTS.md`,
`.squad/project.md` (it names the types already).

## Architecture check

No guarantee of `docs/ARCHITECTURE.md` or `.squad/project.md` is touched: the pages stay read-only views of the server's state,
and no contract, storage, configuration or network path changes.

## Security considerations

- [x] Limits: no new input is parsed. The set is bounded by `ContractReader` before it is stored; fact 6 bounds the view, three
  routes a cell and 500 rows the page. The islands of a named route have no limit of their own, as in `Delivered by`; their
  number stays within the same 116,508 goods (record 0137, the risk of record 0097).
- [x] Exceptions with a user-visible message: none.
- Route and island names are external text: rendered as text by Razor, never as `MarkupString`, each a text of its own; an address
  holds only the profile, the route ID and the island's numbers. Nothing is logged.

## Decision records

- `docs/decisions/0144-goods-table-names-taking-routes-in-a-second-column-whatever-the-balance.md` (Proposed), amends the released record 0137

## Out of scope / follow-ups

As in [spec.md](spec.md), *Out of scope*. No follow-up issue.
