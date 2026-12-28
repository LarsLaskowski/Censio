# Plan: Keep the circuit free while a page reads a profile that is not held

Source: Issue #376
Tier: standard — the page reader leaves its caller's thread before a database read, a behavior change that touches no security control.
Security areas touched: none

## Problem / root cause

`PageReader.ReadAsync` (`src/Censio.Server/PageReader.cs`) awaits its gate and then the source. With a free gate
`SemaphoreSlim.WaitAsync` is already completed, so the method goes on synchronously on the circuit's dispatcher, and the
SQLite read below it never yields. `DataPageBase.ReadProfileAsync` calls it directly for loads and live updates; only
filter changes and the read for the navigation's groups go through `Task.Run`. Until the read ends the dispatcher
renders nothing and handles no navigation or disposal, so nothing can cancel the read either.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | Loads and live updates call the reader on the dispatcher | `DataPageBase.ReadProfileAsync`: direct call unless `_isReadAside`, which only `ReadAgainAsideAsync` sets (called by `FilteredRegionPageBase.ApplyFilterAsync`) | confirmed |
| 2 | Nothing between the page and SQLite yields | `PageReader.ReadAsync`, `ServerState.ReadProfileStateAsync`, `ServerStore.ReadProfileStateAsync`, `StoreAccess.ReadAsync`: no `Task.Run` or yield; `SqliteDataReader.ReadAsync` returns `Task.FromResult` (efcore source, `main`) | confirmed |
| 3 | The page already passes its token down, and SQLite's reader checks it per row | `_cancellationToken` in `ReadProfileAsync`; `reader.ReadAsync(cancellationToken)` in the store; efcore source as in 2 | confirmed |
| 4 | With a gate that is taken, the continuation already runs on the pool | `ConfigureAwait(false)` on `_gate.WaitAsync` | confirmed |
| 5 | `ConfigureAwaitOptions.ForceYielding` without `ContinueOnCapturedContext` queues the continuation to the thread pool even for a completed task | dotnet/runtime source (`main`): `ConfiguredTaskAwaiter.IsCompleted` is false with the option; `Task.UnsafeSetContinuationForAwait` ignores the context unless asked; the tests of AC1 to AC3 exercise it | confirmed |
| 6 | 488 ms blocked, 5 ms and cancelled at 31 ms with `Task.Run` | to verify: by nobody, the issue's own measurement; no part of this plan rests on the figures | unverified |
| 7 | A held profile is built without a yield, so its page never shows `Loading…` in between | `PageReader.ReadAsync` returns before the gate when `TryGetHeld` succeeds | confirmed |
| 8 | A move to another address of the *same* page component does not cancel the running read; the new address is read after it | `OnParametersSetAsync` → `LoadAsync` sets `_isPending`; `RegionsAddressChangedDuringReadShowsOnlyNewProfile` asserts it; unchanged | confirmed |

## Acceptance criteria

- AC1: A page opened for a profile that is not held, over a source that blocks its calling thread, renders at once and
  shows `Loading…` while the read is blocked, and the profile's figures once it ends.
- AC2: While such a read is blocked, a navigation to another page and a disposal of the page complete, and the
  disposal's cancellation reaches the running read: it ends, and the next read of a profile not held starts.
- AC3: A page that shows figures and reads again after a notice, its profile no longer held and the read blocked, keeps
  its figures, and its dispatcher handles other work meanwhile.
- AC4: A read of a held profile is completed when `PageReader.ReadAsync` returns, without a source read.
- AC5: Reads of profiles not held still reach the source one at a time, in the order they were asked for.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `RegionsBlockingReadShowsLoading` | `tests/Censio.Server.Tests/RegionsTests.cs` |
| AC2 | `RegionsDisposedDuringBlockingReadCancelsIt` | `tests/Censio.Server.Tests/RegionsTests.cs` |
| AC2 | `RegionNavigationMoveDuringBlockingReadShowsNextPage` | `tests/Censio.Server.Tests/RegionNavigationTests.cs` |
| AC3 | `RegionsTickDuringBlockingReadKeepsPageAnswering` | `tests/Censio.Server.Tests/RegionsTests.cs` |
| AC4 | `PageReaderHeldProfileCompletesBeforeReturning` | `tests/Censio.Server.Tests/PageReaderTests.cs` |
| AC5 | `PageReaderNotHeldReadsOneAtATime`, `PageReaderEvictedBetweenCheckAndReadReadsInsideGate` (both exist, add the id) | `tests/Censio.Server.Tests/PageReaderTests.cs` |

All page tests use `FakeProfileStateSource` with `BlocksCaller`. On the unfixed code the render itself blocks, so each
renders or acts inside `Task.Run`, waits with `WaitAsync(PageTestHost.WaitBound, …)` and calls `ReleaseReads` in a
`finally`, as `RegionNavigationReadForMalformedAddressLeavesDispatcherFree` does: red is a timeout, never a hang.

- AC2, disposal: the blocked read has to end on its token, without `ReleaseReads`; a second read, asked of the
  `PageReader` directly, then starts (`WaitForReadAsync`).
- AC2, navigation: from `/regions` of a stored profile to the balance page of a held one (another page component).
- AC3: held state shown, then `EvictOnCheck` and a tick; an empty `InvokeAsync` on the page completes while blocked.
- AC1 to AC3 fail without the yield. AC4 and AC5 pass before the change: AC4 fails when the whole read, the held state
  included, is moved off the caller; AC5 when the read leaves the gate.

## Approach

In `PageReader.ReadAsync`, the five-argument-plus-token overload every other one calls, await the gate with
`ConfigureAwait(ConfigureAwaitOptions.ForceYielding)` instead of `ConfigureAwait(false)`. The source read and the build
of its view then always run on a pool thread; the held path before the gate stays synchronous. A one-line comment says
why: the source can block its thread, which must not be the caller's. The method's XML summary says that a profile not
held is read off the caller's thread. Gate, order, release in `finally` and cancellation stay as they are.

`DataPageBase` changes in comments only; both remaining `Task.Run` calls stay, now for the build from a held state:

- `ReadAgainAsideAsync`, summary: the read runs off the circuit so that the build of a held profile's view does not keep
  the page from rendering either.
- `ReadGroupsAsync`, the comment above `Task.Run`: the same reason in place of "The read of a profile not held blocks
  its thread".

No new user-visible output: `Loading…` exists and only becomes visible.

Early draft PR: no

## Options considered

1. **Yield at the gate inside `PageReader`** (chosen) — one place, every caller is covered, no thread is taken while a
   page waits for the gate, and held profiles keep their synchronous path.
2. **`Task.Run` around every read in `DataPageBase`** (the issue's measurement) — also moves held profiles off the
   dispatcher, so every load of the profile being played would flash `Loading…`; telling the two apart in the page
   repeats the reader's own check, with a gap between check and read. Other callers stay unprotected.
3. **`Task.Run` around the source read inside the gate** — equivalent in effect, but a read that completes before its
   await leaves the build of the view on the dispatcher, and it needs a closure.
4. **Yield in `ServerStore` / `StoreAccess`** — would also cover the chart reads, but adds a thread hop to every read of
   the ingest and the clean-up, which run on no circuit.
5. **Remove the two other `Task.Run` calls as well** — less code, but a filter change on a held region of up to 524,288
   rows would build on the circuit again, against record 0149.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Server | `PageReader.cs` | the yield, its comment, the summary |
| Censio.Server | `Components/Pages/DataPageBase.cs` | two comments |
| Censio.Server.Tests | `FakeProfileStateSource.cs`, `RegionsTests.cs`, `RegionNavigationTests.cs`, `PageReaderTests.cs` | tests |

Both production files are clean on `main` as far as reading shows; the *Analyzer gate* could not run in planning.

## Signatures (for the Dev's skeleton)

None. The change adds no member to production code, so there is no skeleton and the tests compile against today's code.

## Test files

As in *Tests per criterion*, plus, all by the Tester:

- `FakeProfileStateSource`: a new init-only boolean, false by default, that lets a read blocked by `BlocksCaller` end
  with the cancellation of its token (as SQLite's reader does between rows). The default keeps waiting without the
  token: `RegionNavigationDropsLateReadOfMalformedAddress` needs the late read.
- `RegionsPageHoldsNoState` (adapt): the page now renders from a pool thread whose frames can still hold the state when
  the test collects. Collect repeatedly, in a helper, until the weak reference is dead or `WaitBound` has passed.
- No changed signature. Every other test over a stored, not held profile already waits for its outcome (read through);
  after the change the Tester runs the whole `Censio.Server.Tests` project and then `RegionsTests`, `PageReaderTests` and
  `RegionNavigationTests` 30 times, and reports the completed and the failed count.

Files no unit test can cover: none.

## Areas

- `docs/areas/web-pages.md (+6 words)`: *Reads and memory*. The document stands at 4,991 of 5,000 words, so
  the edit below is balanced, not extended; no split now.
- `docs/areas/web-filters.md (+8 words)`: the read of a filter change.

## Documentation updates

Owner: Dev, after the code.

- `docs/areas/web-pages.md`, *Reads and memory*:
  - first bullet: "one read at a time; the pages that wait behind it show `Loading…` when they show nothing yet" becomes
    "one read at a time, off the circuit's thread; a page that waits or reads answers input meanwhile and shows
    `Loading…` when it shows nothing yet";
  - second bullet: "(a navigation, the end of the circuit)" becomes "(a navigation to another page, the end of the
    circuit)", as fact 8 has it;
  - third bullet: "through the same reader but off the circuit's thread; another" becomes "through the same reader;
    another".
- `docs/areas/web-filters.md`: "loads and live updates read as before" becomes "loads and live updates do so only for a
  profile the server does not hold".
- Sweep for "circuit", "thread", "one read at a time" and "not held" over `docs/areas/` and `docs/ARCHITECTURE.md`: the
  other hits (`server-state.md`, `web-charts.md`, the four region pages) stay true.
- README, user guide, changelog: none (the repository keeps no changelog; the release-notes label goes on the PR).

## Architecture check

No guarantee of `docs/ARCHITECTURE.md` or `.squad/project.md` is touched. The bound of record 0074 (one read of a
profile not held at a time across the server) holds: the yield comes after the gate is taken, so at most one pool thread
is blocked by such a read, where before it was the thread serving the circuit.

## Security considerations

- [x] Every byte or length limit on parsed input: no limits.
- [x] Every exception that can reach a user-visible message: none; a failed read keeps its typed result and reload text.

## Decision records

- `docs/decisions/0149-region-pages-filtered-by-a-read-before-the-row-limit.md` (unreleased, edited in place): its
  consequence "Loads and live updates read as before" is no longer true. No new record: the yield follows from 0074 and
  0149 and changes neither decision.

## Out of scope / follow-ups

- Linked issue: the chart reads have the same defect. `IslandDetail.ReadDetailsAsync` and `GoodTrend.ReadDetailsAsync`
  await `TrendReader` on the dispatcher, whose `ReadAsync` awaits its own free gate the same way; the trend columns are
  not affected (`SparklineLoader` uses `Task.Run`).
- Fact 8 stays as it is: documented and tested behavior.
