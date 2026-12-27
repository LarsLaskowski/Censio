# Plan: Delivered by names the routes of a repeated good once

Source: Issue #366
Tier: standard — the change alters what the goods table shows for a repeated good; it bounds output and touches no security control.
Security areas touched: Logging and showing external data (the island page, `DeliveryCell`)

## Problem / root cause

`src/Censio.Server/Components/Pages/IslandDetail.razor` renders a filled `DeliveryCell` in the column `Delivered by` for
every row with `row.IsInDeficit` (line 78). The deliveries are looked up by product GUID, so each deficit row of the same
good gets the same routes with all their islands. The column `Delivered to` avoids this with `firstRows.Contains(row)` (line 87).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The contract accepts an island whose entries repeat a product GUID | `docs/areas/contract.md`, *Value rules*: only the island keys of a tick must be distinct; the entry loop of `ContractRules.cs` (line 540) has no product check | confirmed |
| 2 | Each entry is a row, at most 500 | `ProfileViewBuilder.Build`: `entries.Take(ProfileView.MaxRows)`, no grouping | confirmed |
| 3 | Every deficit row of a good shows the same up to three routes with all their islands | `IslandDetail.razor` lines 75 to 83; `DeliveryCell.MaxRoutes` is 3 and its island loop has no limit | confirmed |
| 4 | Three routes of 255 stations add about 760 island links a row | 3 routes with 254 other stations each, on distinct islands: 762, by arithmetic | confirmed |
| 5 | `Delivered to` shows a good's routes in its first row only | `IslandDetail.razor` line 87; test `IslandDetailDeliveredToOnlyInFirstRowOfGood` | confirmed |
| 6 | The first row of a good need not be in deficit while a later one is | `IsInDeficit` comes from the row's own delta; `IslandDetailSecondRowOfRepeatedGoodShowsDash` stores deltas 3 and -1 for one good | confirmed |
| 7 | Rows of one good keep the order of the view on the page | `OrderedRows` sorts by name, then product GUID, with LINQ's stable `OrderBy` | confirmed |
| 8 | The view itself is bounded; only the rendered cells repeat | `CreateDeliveries` takes the products as a `HashSet`; test `ProfileViewBuilderDeliveriesStayWithinGoodsOfSet` | confirmed |
| 9 | Record 0144 is unreleased, record 0137 is released with v1.2.0 | `git tag --contains` on the commits that added them, after `git ls-remote --tags origin` (latest v1.2.0) | confirmed |
| 10 | The two C# files to edit carry no analyzer diagnostic today | *Analyzer gate* in a scratch worktree with a comment edit in each: 0 diagnostics | confirmed |

## Acceptance criteria

- AC1: When the latest tick lists a good in several rows in deficit, the cell `Delivered by` names its routes and their
  islands in the first of these rows only; it is empty in the good's further rows.
- AC2: When the first row of a good is not in deficit and later rows are, its first row in deficit names the routes, and the
  cell of every other row of the good is empty.
- AC3: A repeated good in deficit that no route delivers shows `No route` / `Keine Route` in its first row in deficit only.
- AC4: With several repeated goods, each good names its routes once in each of the two columns, so the route and island links
  of both columns together are at most the goods the set loads and unloads.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `IslandDetailDeliveredByOnlyInFirstDeficitRowOfGood`: 1001 three times with delta -1 | `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC2 | `IslandDetailDeliveredBySkipsRowsWithoutDeficit`: 1001 with deltas 3, -1, 2, -1; expects empty, routes, empty, empty | `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC3 | `IslandDetailRepeatedGoodWithoutRouteShowsTextOnce`: 1001 twice with delta -1 and an empty set, a `DataRow` per language | `tests/Censio.Server.Tests/IslandDetailTests.cs` |
| AC4 | `IslandDetailRepeatedGoodsStayWithinGoodsOfSet`: 1001 and 1002 alternating, three rows each in deficit; one route brings both, one takes both, each with one other island. The set holds 8 loaded and unloaded goods, and both columns together hold exactly 8 links | `tests/Censio.Server.Tests/IslandDetailTests.cs` |

AC2 is the input that only the "first row in deficit" rule passes: reusing `firstRows` would leave all four cells empty.

## Approach

- `IslandDetail.razor.cs`: the private static `FirstRows` takes the rows (`IEnumerable<GoodRow>`) instead of the view, so one
  helper serves both sets; its XML documentation follows.
- `IslandDetail.razor`: beside `firstRows` (now `FirstRows(detail.Rows)`), a local `firstDeficitRows` is
  `FirstRows(detail.Rows.Where(row => row.IsInDeficit))`. The condition around the `DeliveryCell` of `Delivered by` becomes
  `firstDeficitRows.Contains(row)`. Trend and `Delivered to` keep `firstRows`.
- Layout: unchanged; a further row has an empty cell, as in `Delivered to`.
- `DeliveryCell`, `ProfileViewBuilder` and the texts stay as they are.
- A `.razor` file changes, so the Dev runs the *Image build check* (`.squad/stack.md`) before the review.

Early draft PR: no

## Options considered

1. **The first row in deficit of each good** (chosen): bounded by the set, and the routes always show where the good is short.
2. **The first row of each good, exactly as `Delivered to`**: simplest, but a good whose first row has no deficit would show its
   routes nowhere, although a row shows a deficit (AC2).
3. **Later rows name the routes without islands**: repeats up to three names in 500 rows, stays outside the set's bound and
   makes the two columns differ.
4. **A limit on the islands of a cell**: also changes the cell of a good listed once, and hides islands users see today.
5. **One row per good**: drops values of the other entries that the page shows today.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `Components/Pages/IslandDetail.razor`, `IslandDetail.razor.cs` | as *Approach* |
| `Censio.Server.Tests` | `IslandDetailTests` | four new tests, one adapted |

## Signatures (for the Dev's skeleton)

none: only a private helper changes, so the tests compile against today's code.

## Test files

`tests/Censio.Server.Tests/IslandDetailTests.cs` only. The Tester adapts `IslandDetailDeliveredToOnlyInFirstRowOfGood`, which
asserts today's behavior: `Delivered by` is expected as `Brings from Far north` and an empty cell, and its summary and
assert message follow. No call site of a changed signature. Every changed file can be covered by unit tests.

## Areas

- `docs/areas/web-trade-routes.md (+5 words)`: *Island list and island page* and *Limits and errors*, as below.

## Documentation updates

Dev:

- `docs/areas/web-trade-routes.md`, *Island list and island page*: the bullet on the cell of a good in deficit adds that a good
  with several rows in deficit fills the cell, `No route` included, in the first of them only.
- The same file, *Limits and errors*: the sentence on the shown `Delivered to` and `Delivered by` cells, with its link to issue
  366, is replaced by one saying that the shown cells of both columns stay within that number, as each column shows a good's
  routes once, however often the tick lists it.

No change: `docs/areas/web-pages.md` only names the columns and links there; `README.md` and `docs/USER_GUIDE.md` describe the
column per good, which stays true; `docs/ARCHITECTURE.md` does not mention it.

## Architecture check

No guarantee of `.squad/project.md` is touched. The view, the contract and the stored data stay unchanged.

## Security considerations

- [x] Byte or length limits on parsed input: no limits added; the change bounds rendered output only.
- [x] Exceptions that reach a user-visible message: none.

Names are still rendered by `DeliveryCell` as encoded text of their own, and links hold no name.

## Decision records

- `docs/decisions/0144-goods-table-names-taking-routes-in-a-second-column-whatever-the-balance.md`: unreleased, so its
  *Consequences* are edited in place in this step. No new record: the decision extends the first-row rule stated there.

## Out of scope / follow-ups

None.
