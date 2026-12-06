# Plan: Reply-timeout tests advance the clock before the acknowledgement timer exists

Source: Issue #276
Tier: tests — only test code in `tests/Censio.Companion.Core.Tests` changes; the sender behaves as documented once the clock is advanced at the right moment.
Security areas touched: none

## Problem / root cause

A message send starts **two** timers of `ReplyTimeout` (30 s): the write's bound
(`src/Censio.Companion.Core/IngestClient.cs:572`, `new CancellationTokenSource(ReplyTimeout, _timeProvider)`, created
before the write) and the acknowledgement's wait (`IngestClient.cs:599`, created only after the write completed and
the write's source was disposed). `ReplaySenderNoAcknowledgementGivesNoAnswer`
(`tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs:337`) waits for `replyTimers + 1` timers, which the write's
timer alone satisfies. The server's `ReceiveAsync` returns as soon as the frame is in the pipe, possibly before the
client's write has finished, so the test can advance 30 s while the write's source is still armed. It then cancels
the write's token; `ManagedWebSocket` aborts the socket when that token fires during a write, the receive loop reads
the abort as `ConnectionLost` (`IngestClient.cs:389`, `:671`) and `Fail` completes the awaited acknowledgement with
`null` (`:299`): the send returns `ConnectionLost`. When the token fires after the write but before the dispose, no
acknowledgement timer is ever expired and the test fails on its 10 s guard instead.

The same wait sits in `SendTickWithoutAnswerAsync` (`ReplaySenderTests.cs:1886`), the `noAnswer` row of
`ReplaySenderLogsNeitherTokenNorAddressNorNames`. `LiveSenderRetriesCatalogAfterAcknowledgementTimeout`
(`tests/Censio.Companion.Core.Tests/LiveSenderCatalogTests.cs:563`) advances 30 s right after the server received the
catalog, with no timer wait at all: same window.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | A send creates the write's timer before the write and the acknowledgement's timer after the write's source is disposed | `IngestClient.cs:572-599` | confirmed |
| 2 | The hello creates one reply timer; `CountReplyTimers` after `ConnectAcceptedAsync` is 1 | `IngestClient.cs:470`; `ReplaySenderTests.cs:1550` | confirmed |
| 3 | `RecordingTimeProvider` counts every created timer by due time, disposed ones included, and registers the timer before it releases a waiter | `tests/Censio.Pipe.Tests/RecordingTimeProvider.cs`, `CreateTimer` | confirmed |
| 4 | The server can read the tick before the client's write returns (pipe reader continues on the thread pool) | `tests/Censio.Server.Tests/InMemoryDuplexStream.cs`, default `Pipe` | confirmed |
| 5 | `ManagedWebSocket` aborts the socket when the send's token is cancelled during the stream write | to verify: the Tester's scratch run (a stream whose `WriteAsync` waits, token cancelled, `State` is `Aborted`), step 6; the fix does not rest on it | unverified |
| 6 | The catalog test's connection creates exactly two 30 s timers before the catalog's acknowledgement wait (hello, catalog write) | to verify: Tester reads `Delays` in step 6 | unverified |

## Acceptance criteria

- AC1: `ReplaySenderNoAcknowledgementGivesNoAnswer` advances the clock only once the send's acknowledgement timer
  exists (`replyTimers + ReplyTimersPerSend`), and keeps its three assertions.
- AC2: `SendTickWithoutAnswerAsync` waits the same way, so the `noAnswer` row logs `Replay sending failed: server does
  not answer`.
- AC3: `LiveSenderRetriesCatalogAfterAcknowledgementTimeout` advances the clock only once the catalog's acknowledgement
  timer exists.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `ReplaySenderNoAcknowledgementGivesNoAnswer` (adapted, `[TestCategory("AC1")]` added) | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |
| AC2 | `ReplaySenderLogsNeitherTokenNorAddressNorNames` (helper adapted, `[TestCategory("AC2")]` added) | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |
| AC3 | `LiveSenderRetriesCatalogAfterAcknowledgementTimeout` (adapted, `[TestCategory("AC3")]` added) | `tests/Censio.Companion.Core.Tests/LiveSenderCatalogTests.cs` |

## Approach

- `ReplaySenderTests`: a private constant `ReplyTimersPerSend = 2` with an XML doc naming both timers; lines 337
  and 1886 pass `replyTimers + ReplyTimersPerSend`. `ReplaySenderSendNeverCompletesGivesNoAnswer` (line 379) keeps
  `+ 1`: it waits for the write's own timer on purpose.
- `LiveSenderCatalogTests`: before the first `AdvanceUntilAsync(IngestClient.ReplyTimeout, …)`, wait with
  `_timeProvider.WaitForDelaysAsync(IngestClient.ReplyTimeout, 3, …).WaitAsync(_guard, …)` (count per fact 6).
- Verification of the flake (Tester, reported): with *Single test* after a Release build, each of the three tests
  passes 100 consecutive runs (`--no-build`); the unfixed AC1 test may be run the same way for comparison.

Early draft PR: no

## Options considered

- Advance with `RunWaitsAsync` through every timer: lost — it would expire the write's bound first and test the
  write path, not the missing acknowledgement.
- Create the acknowledgement deadline before the write in production: lost — the production order is correct, and a
  behavior change is beyond a test flake.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| Censio.Companion.Core.Tests | `ReplaySenderTests.cs`, `LiveSenderCatalogTests.cs` | timer wait before advancing |

## Signatures (for the Dev's skeleton)

None: no production API changes.

## Test files

`tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs`, `tests/Censio.Companion.Core.Tests/LiveSenderCatalogTests.cs`,
adapted by the Tester.

Existing test code that calls a changed signature: none.

Files no unit test can cover: none.

## Areas

none

## Documentation updates

none

## Architecture check

No guarantee touched; production code is unchanged.

## Security considerations

- [x] No limits.
- [x] None.

## Decision records

- none: no decision beyond the obvious fix

## Out of scope / follow-ups

- Proposed issue "[Companion] A write that times out can be reported as connection lost": when a real write is
  still pending at the reply timeout, the cancelled token aborts the socket (fact 5) and the receive loop's
  `Fail(ConnectionLost)` races `Fail(NoAnswer)` (`IngestClient.cs:415`, `:671`), against
  `docs/areas/replay-sending.md` (a message the server does not take within 30 seconds is *server does not answer*).
  `SendFailingWebSocket` holds sends without aborting, so no test covers it.
