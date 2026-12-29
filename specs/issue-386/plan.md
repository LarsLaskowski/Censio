# Plan: Trend chart survives a switch to an axis without points

Source: Issue #386
Tier: standard — the fix changes control flow in `TrendChart` and creates, changes or removes no security control.
Security areas touched: Logging and showing external data (`TrendChart`)

## Problem / root cause

`TrendChart.CreateDrawn` (`src/Censio.Server/Components/TrendChart.razor.cs`, lines 358-359) takes `Min()` and `Max()`
of the placed points and throws `InvalidOperationException` when there are none. `_hasNoValues` is meant to keep such a
read away from it, but describes only the current `Read` on the current `Axis` at the last `OnParametersSet`:

1. `OnParametersSet` (line 406) redraws `drawn.Read`, which is an older read than `Read` while the newer one waits for
   the offset. `_hasNoValues` was computed for the newer one.
2. `OnAfterRenderAsync` (line 438) checks only the read's identity after the wait. An axis switch during the wait sets
   `_hasNoValues`, but the read is still drawn, on the new axis.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | `CreateDrawn` throws for a read without a point on the axis | lines 342-359: `PlaceOnGameAxis` keeps only `IsOnGameAxis` points, `Keys.Min()` on an empty dictionary | confirmed |
| 2 | Path 1 of the issue | lines 397-407: `_hasNoValues` from `Read`, redraw from `drawn.Read` | confirmed |
| 3 | Path 2 of the issue | lines 433-443: `_hasNoValues` is read before the wait only | confirmed |
| 4 | `/ingest` accepts game times outside `DateTime` | `ContractTick.GameTime` is a `long`; `ContractReader`, `ContractRules` and `IngestSession` hold no check of it | confirmed |
| 5 | The exception reaches the renderer | thrown in lifecycle methods without a catch; `src/` has no `ErrorBoundary` | confirmed |
| 6 | After path 2 a switch back draws the read without a new question | `AskOffsetAsync` stores answer and instant before the new check; the render after `OnParametersSet` enters the loop again, as `_isAsking` is reset in `finally` | confirmed |
| 7 | `HoldsNoValue` is true whenever no point is on the axis | line 190: `All` over an empty sequence | confirmed |
| 8 | bUnit reports an exception thrown after the wait in `Renderer.UnhandledException` | `bunit.xml` 2.15.2; used in `AddressScrollTests` | confirmed |

## Acceptance criteria

- AC1: Switching to `Game time` while a newer read waits for the browser's offset does not throw when the drawn read has
  no point on that axis; the chart shows `Loading…`, and the newer read is drawn on `Game time` once the offset arrives.
- AC2: Switching to `Game time` while a read without any point on that axis waits for the browser's offset does not
  throw, also once the offset arrives; the chart shows `No values in this period.`
- AC3: Switching back to `Real time` after AC2 draws the read again.

The texts come from `TrendChart.razor`: `_hasNoValues` decides `Texts.ChartNoValues`, else `_drawn` being `null` decides
`Texts.Loading`.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `TrendChartAxisSwitchWithoutDrawnPointsWaitsForNewRead` | `tests/Censio.Server.Tests/TrendChartTests.cs` |
| AC2 | `TrendChartAxisSwitchWhileAskingShowsNoValues` | `tests/Censio.Server.Tests/TrendChartTests.cs` |
| AC3 | `TrendChartAxisSwitchBackDrawsReadAgain` | `tests/Censio.Server.Tests/TrendChartTests.cs` |

Inputs, all with the existing helpers `SetupOffsetFor`, `RenderChart`, `CreateRead`, `GamePoint` and
`TrendSeriesBuilderTests.GameView`; a game time without a place is `long.MaxValue`:

- AC1: read A (two points without a place) drawn on `Real time` with `_asOf` answered; read B (three points with valid
  game times) with `_laterAsOf` outstanding; switch the axis, check the loading text, answer, expect nine hover points
  and no time label. Only the guard in `OnParametersSet` prevents the throw.
- AC2: read A with `_asOf` outstanding; switch the axis, answer. The no-values text stands **before and after** the
  exception on the current code, so the text alone does not fail: after the answer the test waits
  `NegativeWaitMilliseconds` and asserts that `host.Context.Renderer.UnhandledException` is not completed, then the text.
  Only the guard in `OnAfterRenderAsync` prevents the throw.
- AC3: as AC2 with the same wait after the answer, then switch back and expect read A's six hover points.

## Approach

Both edits are in `TrendChart.razor.cs`:

- `OnParametersSet`, redraw branch: when `HoldsNoValue(drawn.Read.View!, Axis)` is true, set `_drawn = null` and leave
  `_isRebuildPending` alone; otherwise redraw as now. The markup then shows `Loading…` with the legend, and the waiting
  loop draws the newer read.
- `OnAfterRenderAsync`: add `_hasNoValues` to the condition after the wait that leads to `continue`. The loop condition
  then ends the loop, so it cannot spin; the markup already shows the no-values text.

`HoldsNoValue` is also true when points have a place but no value. Such a drawn read now gives `Loading…` instead of an
empty frame until the newer read is drawn, which matches how the current read is treated.

Early draft PR: no

## Options considered

One option: both paths miss the check the component already makes for the current read, so the fix applies that check
where it is missing.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `Components/TrendChart.razor.cs` | the two guards |
| `Censio.Server.Tests` | `TrendChartTests.cs` | three tests |

## Signatures (for the Dev's skeleton)

None: no API is added or changed, so there is no skeleton.

## Test files

`tests/Censio.Server.Tests/TrendChartTests.cs` (extended). Existing call sites to adapt: none. Files no unit test can
cover: none.

## Areas

`docs/areas/web-charts.md` (+5 words), *States of a chart*: the bullet on keeping the drawn series. The document
holds 4,994 of 5,000 words, so the Dev takes the wording below, which stays within the limit without a split.

## Documentation updates

- `docs/areas/web-charts.md` (Dev): replace the bullet that starts "A chart keeps the series it draws when a new read"
  with:

  > - On a new read for the same address a chart keeps its drawn series until the browser has answered the
  >   offset for the read's as-of time. It shows `Loading…` instead after a switch to an axis without a value of
  >   that series, and after a change of the address.

- No other document states this behavior (searched `docs/` for the loading and no-values texts and the kept series).

## Architecture check

No guarantee of `docs/ARCHITECTURE.md` or `.squad/project.md` is touched.

## Security considerations

- [x] Limits on parsed input: no limits added or changed; out-of-range game times stay accepted and are left off the axis.
- [x] Exceptions that can reach a user-visible message: none; the fix removes an unhandled one, and the texts shown are
  the fixed `UiTexts`.

## Decision records

- none: no decision beyond the obvious fix

## Out of scope / follow-ups

- Rejecting out-of-range game times at `/ingest`: the chart handles them by design (`web-charts.md`, *Game-time axis*).
