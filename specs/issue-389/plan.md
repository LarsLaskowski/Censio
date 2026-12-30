# Plan: Keep the circuit free while a page reads its charts

Source: Issue #389
Tier: standard — the thread a chart read runs on changes, which changes when pages render and answer; no security control changes.
Security areas touched: Logging and showing external data (it lists `TrendReader`; what is logged and shown stays the same)

## Problem / root cause

`TrendReader.ReadAsync` awaits `_gate.WaitAsync(cancellationToken).ConfigureAwait(false)`. When the gate is free that task is
already complete, so the method goes on synchronously on its caller's thread, and every await below it
(`HistoryStore`, `Microsoft.Data.Sqlite`) completes synchronously too. `IslandDetail.ReadDetailsAsync` (`ReadFiguresAsync`) and
`GoodTrend.ReadDetailsAsync` (`ReadGoodAsync`, twice) call it on the circuit's dispatcher, which is held until the read ends:
no render, input, navigation, disposal or choice is handled, so nothing can cancel the read either.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | Both pages await `TrendReader` on the dispatcher | `ReadDetailsAsync` in `IslandDetail.razor.cs` and `GoodTrend.razor.cs`; `DataPageBase.ReadOnceAsync` calls it after `ConfigureAwait(true)` | confirmed |
| 2 | The gate wait does not yield when the gate is free | `TrendReader.ReadAsync`: `SemaphoreSlim.WaitAsync` with `ConfigureAwait(false)` | confirmed |
| 3 | SQLite's async calls block their caller | Probe with `Microsoft.Data.Sqlite.Core` 11.0.1: `OpenAsync`, `ExecuteReaderAsync` (1,570 ms) and `ReadAsync` had completed when they returned | confirmed |
| 4 | A cancellation ends a running read between rows and parts, not inside a SQLite step | Same probe: `ReadAsync` with a cancelled token throws `OperationCanceledException`; `HistoryStore.ReadTrendTransactionAsync` passes the token to the trend gate and every command | confirmed |
| 5 | The trend columns are not affected | `SparklineLoader.Request` starts `RunAsync` with `Task.Run`; `RegionIslands` reads only through it | confirmed |
| 6 | The pages already cancel the read on a new address, a choice and disposal | `DataPageBase.OnParametersSetAsync` calls `ReplaceDetailsCancellation`; `Dispose(bool)` cancels both sources; the range is part of `AddressKey` on both pages | confirmed |
| 7 | A late answer of a left address is dropped | `_generation` in both pages, raised by `ClearDetails` | confirmed |
| 8 | `Loading…` renders before the read | `ReadOnceAsync` calls `Show` (`StateHasChanged`) before `ReadDetailsAsync`; it renders once the dispatcher is free | confirmed |
| 9 | The same defect of the profile read was fixed in the reader | `PageReader.ReadAsync` awaits its gate with `ConfigureAwaitOptions.ForceYielding` (#376, pull request #390) | confirmed |
| 10 | The fix breaks one existing test, by its timing | `Censio.Server.Tests` with the fix in a scratch worktree: 2,395 passed, only `GoodTrendTickOfOtherProfileChangesNothing` failed, and in 2 of 3 repeats of its class. Its markup snapshot is taken before the page's last render; the two markups differ only in handler numbers and one `blazor:elementReference` | confirmed |

The issue's figures (4.4 s, more than a minute) are those of `docs/areas/web-charts.md`, *Limits and errors*; nothing here rests
on them.

## Acceptance criteria

- AC1: While a chart read blocks its thread, a page just opened is rendered and its dispatcher handles other work. The good's
  page shows `Loading…` in both charts; the island's page shows its goods table and `Loading…` in the overview. The charts are
  drawn once the reads end.
- AC2: A range chosen while a chart read blocks its thread is taken at once, on both pages: the choice is shown as selected,
  the running read ends by cancellation, and the charts show the read of the new range.
- AC3: Leaving during a blocking chart read ends that read by cancellation. A disposed page (both pages) completes its
  disposal, logs nothing, and the next chart read starts; an open page moved to another good shows that good's charts.
- AC4: A tick stored while the charts are shown, whose chart read blocks its thread, leaves the drawn charts in place without
  `Loading…`, and the dispatcher handles other work meanwhile.
- AC5: `TrendReader.ReadGoodAsync` and `ReadFiguresAsync` return to their caller while the source blocks, and chart reads still
  run one at a time in the order asked.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `GoodTrendBlockingReadShowsLoading`, `IslandDetailBlockingOverviewReadShowsLoading` | `GoodTrendTests.cs`, `IslandDetailTests.cs` |
| AC2 | `GoodTrendRangeChoiceDuringBlockingReadCancelsIt`, `IslandDetailRangeChoiceDuringBlockingReadCancelsIt` | `GoodTrendTests.cs`, `IslandDetailTests.cs` |
| AC3 | `GoodTrendDisposedDuringBlockingReadCancelsIt`, `IslandDetailDisposedDuringBlockingReadCancelsIt`, `GoodTrendMoveDuringBlockingReadShowsOtherGood` | `GoodTrendTests.cs`, `IslandDetailTests.cs` |
| AC4 | `GoodTrendTickDuringBlockingReadKeepsCharts`, `IslandDetailTickDuringBlockingReadKeepsChart` | `GoodTrendTests.cs`, `IslandDetailTests.cs` |
| AC5 | `TrendReaderBlockingReadReturnsToCaller` (one data row per method); existing `TrendReaderReadsOneAtATime` | `TrendReaderTests.cs` |

Every new test fails on the current code, because the gate is free and the source blocks its caller: only the forced yield lets
the call return. Rules for them:

- Models: `RegionsBlockingReadShowsLoading`, `RegionsDisposedDuringBlockingReadCancelsIt` and
  `RegionsTickDuringBlockingReadKeepsPageAnswering` in `RegionsTests.cs`.
- Each act that would hang on the current code (render, choice, move, disposal, the reader's call) runs on a pool thread and is
  awaited with `PageTestHost.WaitBound`; `Release()` stands in a `finally`. For AC5 the pool task must not return the read's
  own task, because `Task.Run` would unwrap it and wait for the read.
- AC2 and AC3 assert `CancelledCount` before `Release()`, so an end by release cannot pass for a cancellation.

## Approach

In `TrendReader.ReadAsync` the gate is awaited with `ConfigureAwait(ConfigureAwaitOptions.ForceYielding)`, as in `PageReader`,
with a comment saying why. Everything after the wait then runs on a pool thread, whether or not the gate was free. The pages
keep `ConfigureAwait(true)`, so they take the result on their dispatcher. Nothing else in production code changes: the
cancellation, the dropping of late answers and the texts exist (facts 6 to 8).

The XML summaries of the class and of `ReadAsync` say that a read runs off the caller's thread. The method gains one comment
line.

No new user-visible output. The gate still lets one read run at a time, so at most one pool thread is blocked by it, where a
circuit's thread was before; `TrendReaderReadsOneAtATime` observes that through `FakeHistoryTrends.MaxConcurrentCalls`.

A move to another address on the same page waits for the cancelled read's current SQLite step (fact 4), as
`docs/areas/web-charts.md` states ("cancelled at its next part"); the page answers input meanwhile.

Early draft PR: no

## Options considered

1. **Force the yield at the reader's gate** (chosen): one line, covers every present and later caller, the pattern of
   `PageReader`.
2. **`Task.Run` around the three calls in the pages**, as `SparklineLoader` does: the same effect, but repeated per call, and the
   next caller can forget it.
3. **Read the charts through a loader of their own, outside the page's load loop**: a tick or address would no longer wait for
   the cancelled read's current step; much more state for a wait the page now survives without blocking.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Server` | `TrendReader.cs` | `ReadAsync` yields at the gate; summaries |
| `Censio.Server.Tests` | `FakeHistoryTrends.cs` | a mode that blocks the caller |
| `Censio.Server.Tests` | `TrendReaderTests.cs`, `GoodTrendTests.cs`, `IslandDetailTests.cs` | new tests, one adapted |

## Signatures (for the Dev's skeleton)

None: no production API is added or changed, so there is no skeleton.

## Test files

`tests/Censio.Server.Tests/TrendReaderTests.cs`, `GoodTrendTests.cs` and `IslandDetailTests.cs`, all existing.

Tester, in step 5:

- `FakeHistoryTrends` gets an init-only `bool` property `BlocksCaller`: a held read then waits on its calling thread, as the real
  store does (fact 3). The wait observes the read's token unless `IsIgnoringCancellation` is set (fact 4), and a cancelled one
  counts in `CancelledCount`.
- `GoodTrendTickOfOtherProfileChangesNothing` is adapted: it takes its snapshot only once the page's renders have settled. Its
  assertions stay as strict as they are.

Tester, in step 6: 30 runs of `GoodTrendTests`, `IslandDetailTests` and `TrendReaderTests` in one loop, reporting completed and
failed counts, since the fix moves the chart reads of all their tests to another thread. A test that fails there is settled the
same way, no assertion weakened.

Existing test code that calls a changed signature: none. Files of the change no unit test can cover: none.

## Areas

- `docs/areas/web-charts.md` (-2 words): *The reads*. The document has 5,000 words, its limit, so the edit must not make it grow.

## Documentation updates

- `docs/areas/web-charts.md` (-2 words), Dev: in *The reads*, the bullet "A page reads its charts only when it is interactive. …" becomes:
  "A page reads its charts only when it is interactive: the prerender shows them as `Loading…` and reads none, so the first
  response never waits for a chart. The reads run off the circuit's thread, so the page answers input meanwhile, and are
  cancelled with the page."
- `docs/UNIT_TESTS.md` (Test doubles +1 words), Tester: the `FakeHistoryTrends` line reads "with held, blocking, failing and recorded reads".

Swept for circuit, thread, dispatcher, `Loading…` and `TrendReader`, and left as they are because they stay true: `web-pages.md`
(*Reads and memory*, on the profile reader), `web-trends.md`, `web-filters.md`, `history.md`, `docs/ARCHITECTURE.md`, `README.md`,
the user guide. `web-charts.md`, *States of a chart* and *Live updates*, already describe what the fix makes true.

## Architecture check

No guarantee of `docs/ARCHITECTURE.md` or `.squad/project.md` is touched. The trend gate of the database, the parts and the
ingest's longest wait stay as they are.

## Security considerations

- [x] Every byte or length limit on parsed input: no limits, nothing is parsed.
- [x] Every exception that can reach a user-visible message: none. A failed read still shows the reload text and logs the one
  warning without values; a cancelled one shows and logs nothing.

## Decision records

- none: no decision beyond the obvious fix, which repeats the pattern of `PageReader`. Records 0074 and 0087 stay valid.

## Out of scope / follow-ups

None.
