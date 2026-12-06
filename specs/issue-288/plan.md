# Plan: Exit during a pending send may log a connection loss

Source: Issue #288
Tier: standard — the fix changes the order of cancellation and abort in `IngestClient` (control flow), so a failure is no longer recorded or logged after the caller's cancellation; no security control is created, changed or removed.
Security areas touched: Outbound calls (`IngestClient`, the replay's and live sending's WebSocket client, `.squad/project.md`, *Security areas*)

## Problem / root cause

The caller's cancellation aborts the socket while the client's lifetime (`_lifetime`, the token that silences the
receive loop and the status sends) is still running; `DisposeAsync` ends it only later (`ReplaySender.DisposeAsync` in
the `finally` of `PipeReplayRunner.RunSendingAsync`, `PipeReplayRunner.cs:286-289`). The abort ends the receive loop's
pending read, `ReadMessageAsync` turns that into `ConnectionLost` (`IngestClient.cs:387-389`), and the receive loop,
whose only guards are the lifetime and `IsClosing()` (`IngestClient.cs:702`), calls `Fail(ConnectionLost)`
(`:709-711`). `Fail` raises `Failed`, and `ReplaySender.OnClientFailed` logs `Replay sending failed: server connection
lost` (`ReplaySender.cs:415-433`).

Two paths reach the abort before the lifetime ends:

1. `SendMessageAsync`'s catch for the caller's cancellation calls `AbortSocket()` (`IngestClient.cs:407-411`) — the
   issue's path, while the acknowledgement is awaited (`:639`).
2. **Related defect, not in the issue:** while the message's write is pending, `writeCancel` is linked to the caller's
   token (`:612`), and cancelling a pending write aborts a real socket inside the token's callback (the code's own
   comment, `:607-608`), before the catch at `:407` runs. A fix only in that catch misses this path.

**Related defect, not in the issue:** a status send pending on the aborted socket fails with an exception that is no
`OperationCanceledException` of the running lifetime and calls `Fail(ConnectionLost)` (`SendStatusAsync`, `:678-685`),
with the same log line.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The caller's cancellation of a send aborts the socket before `DisposeAsync` cancels the lifetime | `IngestClient.cs:407-411`; `DisposeAsync` cancels `_lifetime` at `:815`, called from `PipeReplayRunner.cs:288` after the OCE is caught at `:282` | confirmed |
| 2 | The receive loop then calls `Fail(ConnectionLost)` | `ReadMessageAsync` catches every exception as `ConnectionLost` (`:387-389`); the loop returns early only on a cancelled lifetime or `IsClosing()` (`:702`), else `Fail` (`:711`) | confirmed |
| 3 | A replay logs `Replay sending failed: server connection lost` from it | `ReplaySender.cs:117`, `:415-433`; text `CompanionTexts.cs:99`, `CompanionLog.cs:161` | confirmed |
| 4 | `ReplaySenderCallerCancellationIsRethrown` does not check the log | `ReplaySenderTests.cs:1250-1263`: asserts the OCE and the aborted state only | confirmed |
| 5 | A pending write cancelled through `writeCancel` aborts the real socket inside the cancellation callback | Comment `IngestClient.cs:607-608`, as recorded by #289; modelled by `SendFailingWebSocket.HoldSendsAbortingOnCancellation` | confirmed |
| 6 | A status send pending at the abort can call `Fail(ConnectionLost)` | `SendStatusAsync` `:678-685`: only an OCE with a cancelled lifetime is silent | confirmed |
| 7 | Connect and close are not affected | Open: no receive loop exists before `helloAccepted` (`:514`), the hello read is observed and discarded (`:480-483`), no status send before it. Close: `_isClosing` is set before `CloseOutputAsync` (`:250`), the loop returns on it, `_statusSend` is awaited first (`:241`) and `NotifyState` refuses while closing (`:190`) | confirmed |
| 8 | Live sending shows nothing: `Failed` only completes a `TaskCompletionSource` nobody reads after the cancellation | `LiveSender.cs:1039`, the OCE is rethrown at `:1059`; live sending logs no line from `Failed` | confirmed |
| 9 | A cancellation token source sets `IsCancellationRequested` before it runs any callback, so every guard reading the lifetime sees it during the callbacks `Cancel` runs | to verify: the Dev reads `CancellationTokenSource.cs` (`dotnet/runtime` `release/11.0`, `NotifyCancellation` before `ExecuteCallbackHandlers`) in step 6; AC1 fails otherwise | unverified |
| 10 | A real `ManagedWebSocket`'s `Abort` ends a pending `ReceiveAsync` with an exception (what the new double mode of *Test files* models) | to verify: the Tester, before writing the mode in step 5, by reading `ManagedWebSocket.cs` (`dotnet/runtime` `release/11.0`) or a scratch run over `ScriptedIngestServer` (pending receive, `Abort`, the receive faults) | unverified |

## Acceptance criteria

The tests use `SendFailingWebSocket` over `ScriptedIngestServer`, whose abort ends the pending receive inline, so the
receive loop runs before the cancellation is rethrown and each test fails on the current code deterministically.

- AC1: The caller's cancellation while a tick's write is pending, on a socket that aborts itself when the write's token
  is cancelled (`HoldSendsAbortingOnCancellation`), rethrows `OperationCanceledException`, leaves the socket aborted, and
  no log entry starts with `Replay sending failed` — also after the sender is disposed.
- AC2: The caller's cancellation while a tick's acknowledgement is awaited (the write done), on a socket whose abort ends
  the pending receive inline, rethrows `OperationCanceledException`, leaves the socket aborted, and no log entry starts
  with `Replay sending failed` — also after the sender is disposed.
- AC3: The caller's cancellation of a tick send waiting behind a pending status send (`HoldSendsEndingOnAbort`,
  `NotifyState`) rethrows `OperationCanceledException`, and no log entry starts with `Replay sending failed` — also
  after the sender is disposed.
- AC4: For the caller's cancellation while connecting, sending or closing (`ReplaySenderCallerCancellationIsRethrown`),
  after the sender is disposed no log entry starts with `Replay sending failed`.
- AC5: A real failure is still recorded and logged once: the existing write-timeout, status-failure and lost-connection
  tests of `ReplaySenderTests` (`ReplaySenderWriteTimeoutOnAbortingSocketGivesNoAnswer`,
  `ReplaySenderStatusSendFailureGivesConnectionLost`, `ReplaySenderStatusQueuedBehindFailedSendIsNotWritten`) pass
  unchanged.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `ReplaySenderCancellationDuringPendingWriteLogsNoFailure` | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |
| AC2 | `ReplaySenderCancellationAwaitingAcknowledgementLogsNoFailure` | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |
| AC3 | `ReplaySenderCancellationDuringStatusSendLogsNoFailure` | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |
| AC4 | `ReplaySenderCallerCancellationIsRethrown` (adapted: disposes the sender, then asserts the log; category `AC4` added) | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |
| AC5 | `ReplaySenderWriteTimeoutOnAbortingSocketGivesNoAnswer`, `ReplaySenderStatusSendFailureGivesConnectionLost`, `ReplaySenderStatusQueuedBehindFailedSendIsNotWritten` (existing, unchanged; no new test) | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |

AC1–AC3 are written first (step 5) and fail on the current code; AC4 is an adaptation, written in step 5 too, which may
pass on the current code (its real socket's abort runs the receive loop on another thread).

## Approach

Rule: **every abort on the caller's behalf ends the client's lifetime first.** The receive loop (`:702`) and the
status send already stay silent once the lifetime has ended, as they do at `DisposeAsync`; the fix moves that end in
front of the abort. All in `src/Censio.Companion.Core/IngestClient.cs`, private members only:

1. `private void EndLifetime()` — cancels `_lifetime` synchronously (`Cancel()`, so the state is set before the abort
   that follows), ignoring an `ObjectDisposedException` (a callback that runs after `DisposeAsync`), as
   `RegisterNoAnswerTimeout` ignores one.
2. `private void AbortForCaller()` — `EndLifetime()`, then `AbortSocket()`. The three catches of the caller's
   cancellation (`OpenAsync` `:170`, `CloseAsync` `:260`, `SendMessageAsync` `:409`) call it instead of
   `AbortSocket()`; `WaitForCloseAsync` keeps `AbortSocket()` (no caller's cancellation; `_isClosing` already silences
   the loop). Open and close need no change for correctness (fact 7) and take it for the one rule.
3. `SendCoreAsync`: `writeCancel` is linked to `_lifetime.Token` instead of the caller's token, and a registration on
   the caller's token, scoped like the write-timeout registration, calls `EndLifetime()`. The caller's cancellation thus
   ends the lifetime, which cancels the write; a real socket that aborts on that cancellation does so with the lifetime
   already ended. This mirrors the write timeout of #289, which records `NoAnswer` before it cancels the write. The
   `TimeoutException` filter (`:633`) stays as it is; the acknowledgement wait (`:639`) keeps the caller's token and
   reaches `AbortForCaller()` through the catch at `:407`.
4. `SendStatusAsync`: the silent catch becomes `catch (Exception) when (_lifetime.IsCancellationRequested)`, so any
   exception of a status write after the lifetime ended — not only an `OperationCanceledException`, which is not what an
   aborted socket's write is known to throw (fact 10's measurement does not cover writes) — is the end, not a failure.
   Fails closed: after the owner ended the connection nothing more is recorded.

`Fail` itself is not changed. No new user-visible output: one log line no longer appears at `Exit`.

Early draft PR: no

## Options considered

- **Chosen: end the lifetime before every caller-caused abort**, reusing the guards `DisposeAsync` already relies on.
- **A flag set before the abort and checked in `Fail`** (no record, no `Failed` after the caller's cancellation): one
  choke point, but a second "ended" state beside `_lifetime`; after the ordering fix its branch is reachable only by
  races no test drives deterministically, an uncovered condition. Lost.
- **A check in each failure site** (receive loop, status send) without the ordering: still misses the pending write,
  whose abort runs inside the token callback before any catch (path 2). Lost.
- **Fix only `ReplaySender`** (ignore `Failed` once its caller cancelled): leaves `IngestClient.Failure` wrong and
  races with the event, which is raised on the aborting thread before the sender knows of the cancellation. Lost.
- **Only cancel the lifetime in the catch at `:407`** (the issue's line): misses path 2 and the status send. Lost.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Companion.Core` | `IngestClient` (`src/Censio.Companion.Core/IngestClient.cs`) | Approach 1–4 |
| `Censio.Companion.Core.Tests` | `ReplaySenderTests`, `SendFailingWebSocket` | AC1–AC4 tests, one double mode |

## Signatures (for the Dev's skeleton)

None: the change adds only private members of `IngestClient` (*Approach*) and changes no public or internal member, so
step 4 is skipped.

## Test files

- `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` — the AC1–AC3 tests, the AC4 adaptation (Tester).
- `tests/Censio.Companion.Core.Tests/SendFailingWebSocket.cs` — one new mode for AC2, written by the Tester:
  `public void EndReceivesOnAbort()`, after which `Abort()` ends the pending receive inline with an
  `OperationCanceledException` while writes pass through (today only `HoldSendsAbortingOnCancellation` does so, and it
  holds the writes). The *Test doubles* line in `docs/UNIT_TESTS.md` already names the double; no edit there.

Existing test code that calls a changed signature: none. Existing tests whose input a criterion handles differently:
`ReplaySenderCallerCancellationIsRethrown` (AC4, Tester). The other tests that cancel a send or hold a status send keep
their expectations (`ReplaySenderDisposedDuringStatusSendLogsNoFailure`, `ReplaySenderCancellationDuringHelloWriteIsRethrown`,
the write-timeout tests): the Tester runs them unchanged.

Files of the change no unit test can cover: none.

## Areas

- `docs/areas/replay-sending.md (+4 words)` — *Ending a run*: "`Exit` during a run aborts the connection at once and
  raises no further status" gains "and logs no failure".

## Documentation updates

- `docs/areas/replay-sending.md` — as *Areas* (Dev, after the code is green).
- Sweep: `docs/areas/companion-log.md` (lists the replay lines and when they appear only by pointer to
  `replay-sending.md`), `docs/areas/live-sending.md` (*Exit*: no visible change, fact 8), `docs/USER_GUIDE.md` (reason
  table, unchanged), `docs/ARCHITECTURE.md` (no flow or guarantee changes) — no edit. No changelog file exists; the PR
  carries the `bug` release-notes label (`docs/CONTRIBUTING.md`).

## Architecture check

No guarantee of `.squad/project.md` is touched: the connection still ends at once at `Exit`, an unacknowledged message
may or may not be stored as before, and real failures are still recorded once (AC5).

## Security considerations

- [x] No limits.
- [x] Exceptions reaching a user-visible text: none new; the change only removes a `Replay sending failed` log line after
  the caller's cancellation, and the log still holds no exception text.

## Decision records

- none: no decision beyond the obvious fix.

## Out of scope / follow-ups

- A `DisposeAsync` during a pending send (no caller's cancellation) still records `ConnectionLost`; no product flow does
  that — both senders cancel or finish their sends before disposing — so it stays as it is.
