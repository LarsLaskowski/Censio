# Plan: Bound the whole close of an ingest connection by its 2 seconds

Source: Issue #290
Tier: standard — the close of `IngestClient` changes behavior (a bound and a cancellation it lacks today) and creates, changes or removes no security control.
Security areas touched: Outbound calls (`IngestClient`, the replay's and live sending's WebSocket; `.squad/project.md`, *Security areas*)

## Problem / root cause

`IngestClient.CloseAsync` (`src/Censio.Companion.Core/IngestClient.cs:230`) runs three steps, and only the last is
bounded:

1. `await _statusSend` (`:241`) — no token at all. The status write it waits for (`SendStatusAsync`, `:651`) takes
   the send lock and writes with `_lifetime.Token` only (`:670`, `:674`); the lifetime ends only in `DisposeAsync`
   or on the caller's cancellation of a *send*, both after or outside the close.
2. `socket.CloseOutputAsync(..., cancellationToken)` (`:255`) — the caller's token only.
3. `WaitForCloseAsync` (`:565`) — `receiveLoop.WaitAsync(_closeTimeout, ...)`, the 2 seconds start here.

A write that does not end (a peer that stops reading once the send buffers are full) holds step 1 or 2 without
limit, though `docs/areas/replay-sending.md` (*Order of a run*, step 6) and `docs/areas/live-sending.md` (a switch:
"the close handshake (at most 2 seconds)") bound the close by 2 seconds.

Related defect, same line: step 1 ignores the caller's cancellation too. A live profile switch closes with the run's
token (`LiveSender.cs:1082`); `LiveSender.DisposeAsync` (`:1698`) cancels that token and awaits the run, which stays in
step 1 until the status write ends — so `Exit` (`App.xaml.cs`, `stopLive.Wait(250 ms)`) gives up on the live sender,
and on an exit for a restart the single-instance mutex is not released (`isLiveStopped` false).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The close first awaits the last status send without any token | `IngestClient.cs:241` | confirmed |
| 2 | The status write uses only the client's lifetime token | `IngestClient.cs:670`, `:674` (the issue's `:648` is the method's comment; the write is `:674`) | confirmed |
| 3 | The close frame is written with only the caller's token | `IngestClient.cs:255` | confirmed |
| 4 | The 2-second wait starts after both | `WaitForCloseAsync`, `IngestClient.cs:565-575`, called at `:256` | confirmed |
| 5 | The area documents bound the close by 2 seconds | `replay-sending.md` *Order of a run* step 6; `live-sending.md` *Profiles* switch bullet ("at most 2 seconds") | confirmed |
| 6 | The caller's cancellation does not end the wait of step 1 | `:241` passes no token; `LiveSender.DisposeAsync` `:1713-1719` cancels and awaits the run | confirmed |
| 7 | No `NotifyState` reaches the client while its close runs, so no status is queued after the close took its snapshot | `LiveSender` sets `_notify = null` under `_lock` before `CloseAsync` (`LiveSender.cs:1072-1082`) and calls `_notify` only under `_lock` (`:448-454`); the replay notifies from `Observe` on the reading path, which has ended before `PipeReplayRunner` closes (`:339`, `:368`) | confirmed |
| 8 | `WebSocket.Abort` ends every pending operation of the socket, a pending send or close frame included | .NET API documentation of `WebSocket.Abort` ("Aborts the WebSocket connection and cancels any pending IO operations"); the client already relies on it (`Fail` aborts a pending write, comment `:611`) | confirmed |
| 9 | Ending the lifetime before the abort keeps the receive loop and the status send silent | `ReceiveLoopAsync` returns without `Fail` when its token (the lifetime) is cancelled (`:705`); `SendStatusAsync` catches silently `when (_lifetime.IsCancellationRequested)` (`:681`); `AbortForCaller` (`:799`) already orders them so | confirmed |
| 10 | Today a close the server does not answer ends with no problem after 2 seconds | `WaitForCloseAsync` returns after `AbortSocket`; test `ReplaySenderCloseWithoutServerCloseAbortsAfterTwoSeconds` | confirmed |
| 11 | A `CancellationTokenSource` with a `TimeProvider` creates its timer at construction, so a test can advance the fake clock right after `CloseAsync` returned its task | the constructor `CancellationTokenSource(TimeSpan, TimeProvider)` calls `TimeProvider.CreateTimer`; the same pattern bounds the hello (`:467`) and is tested with `FakeTimeProvider` | confirmed |

## Acceptance criteria

- AC1: A close that starts while a status send's write does not end returns 2 seconds of the client's time provider
  after `CloseAsync` was called, not one tick earlier, with no problem (`null`); the socket is aborted, `Failure` stays
  `null` and `Failed` is not raised.
- AC2: A close whose close-frame write does not end returns 2 seconds of the time provider after `CloseAsync` was
  called, not one tick earlier, with no problem; the socket is aborted, `Failure` stays `null` and `Failed` is not
  raised.
- AC3: The caller's cancellation while the close waits for a status send whose write does not end makes `CloseAsync`
  throw `OperationCanceledException` without the time provider advancing; the socket is aborted, and `Failure` stays
  `null` and `Failed` is not raised, also after the client is disposed.
- AC4: Unchanged behavior stays: a close the server does not answer still ends without a problem at 2 seconds, a
  status send that fails before the close still makes the close return `ConnectionLost`, and the caller's
  cancellation of the close-frame step is still rethrown.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `IngestClientCloseBehindHeldStatusSendEndsAfterTwoSeconds` | `tests/Censio.Companion.Core.Tests/IngestClientTests.cs` |
| AC2 | `IngestClientCloseWithHeldCloseFrameEndsAfterTwoSeconds` | `tests/Censio.Companion.Core.Tests/IngestClientTests.cs` |
| AC3 | `IngestClientCancellationDuringCloseBehindStatusSendRecordsNoFailure` | `tests/Censio.Companion.Core.Tests/IngestClientTests.cs` |
| AC4 | existing, unchanged: `ReplaySenderCloseWithoutServerCloseAbortsAfterTwoSeconds`, `ReplaySenderStatusQueuedBehindFailedSendIsNotWritten`, the `close` row of the cancelled-step test (`StartCancelledStepAsync`) | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |

AC1: hold the status write with `SendFailingWebSocket.HoldSends()` after the hello, `NotifyState`, await `HeldSend`,
then call `CloseAsync`. AC2: the new mode `HoldCloseFrame()` (*Test files*), no status. AC1 and AC2 advance the
`FakeTimeProvider` by 2 seconds minus one tick, check the close has not ended, then by one tick.

## Approach

`CloseAsync` keeps its signature and becomes, in this order:

1. Under `_stateLock`, take `_socket`, `_receiveLoop` and `_statusSend`. No socket: return `GetFailure()` at once (no
   deadline is created).
2. **One deadline for the whole close, started synchronously before the first `await`:**
   `closeTimeout = new CancellationTokenSource(_closeTimeout, _timeProvider)`, `closeCancel =` linked from the
   caller's token and `closeTimeout.Token`, and a registration on `closeTimeout.Token` that calls
   `EndLifetimeAndAbort()` — ends the lifetime, then aborts the socket. The abort ends a pending status write and a
   pending close-frame write whether or not the write observes its token (fact 8); ending the lifetime first keeps
   the status send and the receive loop from recording a failure (fact 9). Disposing the registration (scope end)
   waits for a running callback, so the socket is aborted before `CloseAsync` returns after a deadline.
3. In a private `CloseCoreAsync`, all awaits on `closeCancel.Token`: `await statusSend.WaitAsync(token)`; then under
   the lock, `_failure` set → return it, else `_isClosing = true` (as today, after the status wait, so a server
   failure during that wait still counts); `await socket.CloseOutputAsync(NormalClosure, null, token)`; `await
   receiveLoop.WaitAsync(token)`; return `null`.
4. Catches in `CloseAsync`, in this order: `OperationCanceledException` when the caller's token is cancelled →
   `EndLifetimeAndAbort()` and rethrow (the caller wins when both fired); any exception when
   `closeTimeout.IsCancellationRequested` → return `GetFailure()` (`null` unless a failure was recorded before);
   any other exception → `Fail(ConnectionLost)` as today.

`WaitForCloseAsync` is deleted (its wait is step 3's last await, its timeout the deadline). `AbortForCaller` is
renamed `EndLifetimeAndAbort` (private; its three callers and the deadline), its summary saying it serves the
caller's cancellation and the close deadline. The receive loop's silence on the deadline does not depend on the
order in which the linked token and the abort registration run: the only socket operation on `closeCancel.Token` is
the close-frame write, which runs with `_isClosing` set. No new user-visible text; the status texts and log lines
are today's.

Early draft PR: no

## Options considered

- **Chosen: one 2-second deadline from the start of the close over the status wait, the close frame and the
  server's close, enforced by an abort.** Matches the documented bound and the switch's "at most 2 seconds".
- **A bound per step** (the status wait by the 30-second reply timeout like other writes, the close frame by 2
  seconds, then today's 2-second wait): lost — up to 34 seconds, against the area documents' 2, and a live switch
  waits that long before the next hello.
- **Not waiting for the status send at the close** (write the close frame at once): lost — a status frame half
  written cannot be skipped, and two concurrent sends on one `WebSocket` are not supported; the wait stays, bounded.
- **The deadline as a problem (`NoAnswer`)** instead of no problem: lost — today a close the server does not answer
  ends without a problem (fact 10, the area document's step 6); every counted message was acknowledged before the
  close, so a replay would report an error for data the server stored.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Companion.Core` | `IngestClient` (`src/Censio.Companion.Core/IngestClient.cs`) | `CloseAsync` as *Approach*; `CloseCoreAsync` new, private; `WaitForCloseAsync` deleted; `AbortForCaller` renamed `EndLifetimeAndAbort` |
| `Censio.Companion.Core.Tests` | `SendFailingWebSocket`, `IngestClientTests` | new mode `HoldCloseFrame()`; three tests and a time-provider overload of the `OpenAsync` helper |

## Signatures (for the Dev's skeleton)

None: no public or internal member changes, so step 4 is skipped. The private members are in *Approach*:
`CloseCoreAsync(WebSocket socket, Task statusSend, Task receiveLoop, CancellationToken cancellationToken)` returning
`Task<ReplaySendProblemKind?>` (four parameters, within the analyzer's limit), `EndLifetimeAndAbort()`.

## Test files

- `tests/Censio.Companion.Core.Tests/IngestClientTests.cs` — the tests of AC1–AC3 (Tester). The private helper
  `OpenAsync` gets an overload taking the `FakeTimeProvider` (or returning it); its existing callers stay as they are.
- `tests/Censio.Companion.Core.Tests/SendFailingWebSocket.cs` — new public method `HoldCloseFrame()` (Tester): every
  following `CloseOutputAsync` waits until `Abort` or the cancellation of its token, then throws
  `OperationCanceledException`; `HeldCloseFrame` (a `Task`) completes when a close frame is held. It models a close
  frame a peer does not take, ended by the abort (fact 8); the *Test doubles* line of `docs/UNIT_TESTS.md` already
  names the double, so no documentation change.

Existing test code that calls a changed signature: none. Existing tests whose signal moves: the 2-second timer is now
created when the close starts, before the status wait and the close frame, not after the close frame. The tests
that wait for it as "a close is under way" — `ReplaySenderCloseWithoutServerCloseAbortsAfterTwoSeconds` and in
`LiveSenderProfileTests` `LiveSenderProfileCancelDuringSwitchCloseEndsRun`,
`LiveSenderProfileDeletionHelloNeverNamesDeletedProfile`, `LiveSenderProfileDeletionWithoutHistoryHelloNamesActiveProfile`
and the helper `HoldSwitchAsync` with its callers — assert nothing that
needs the frame written before the timer; the Tester confirms them green unchanged in its coverage pass and adapts
one that is not (owner: Tester).

Files of the change no unit test can cover: none.

## Areas

- `docs/areas/replay-sending.md (+15 words)` — *Order of a run*, step 6: the 2 seconds count from the start of the
  close and cover a status still being written, the close frame and the server's close; then the connection is
  aborted, and the run ends without a problem of its own.

## Documentation updates

- `docs/areas/replay-sending.md` — step 6 as *Areas* (Dev), written once the code is green.
- Swept, no change: `docs/areas/live-sending.md` (the switch's "at most 2 seconds" becomes true as written),
  `docs/areas/ingest.md` (the server's own close wait), `docs/areas/companion.md` and `docs/USER_GUIDE.md` (`Exit`
  within 2 seconds is bounded by `App`'s own waits), `docs/ARCHITECTURE.md` (no close bound stated), `README.md`
  (no setting). The PR template asks for no changelog.

## Architecture check

No guarantee of `.squad/project.md` is touched. The close keeps "one message in flight" and the order of frames
(the close frame still follows the last status). `Exit` within 2 seconds holds as before; the live sender's disposal
during a switch's close now ends with the cancellation instead of waiting for the status write.

## Security considerations

- [x] No limits on parsed input.
- [x] No exception reaches a user-visible text: every outcome of the close is `null`, a recorded
  `ReplaySendProblemKind` or the caller's `OperationCanceledException`, as today.
- Fail closed: whatever the socket does at the deadline, the client aborts it and returns; the connection is never
  left open past the 2 seconds.

## Decision records

- none: the fix makes the code meet the documented bound; the options are in this plan.

## Out of scope / follow-ups

- none.

## Challenge notes

Plan challenge, issue #290 (/home/user/Censio/specs/issue-290/plan.md)

I checked the plan's facts against the code and they hold:
- `CloseAsync` awaits `_statusSend` with no token (IngestClient.cs:241).
- The status write uses only `_lifetime.Token` (:670, :674).
- The close frame is sent with only the caller's token (:255).
- The 2-second timer starts only inside `WaitForCloseAsync` (:569).
- The receive loop and `SendStatusAsync` stay silent once the lifetime has ended (:705, :681).
- `AbortForCaller` has exactly three callers (:170, :260, :409).
- `LiveSender.CloseAsync` (LiveSender.cs:593-603) swallows every exception, so the rethrown cancellation does not change the switch.
- Ending the lifetime at the deadline, where today only `AbortSocket` runs (:573), does not break reuse: each `IngestClient` is opened once (ReplaySender.cs:116/234, LiveSender.cs:1035/1041). It also stops a later status write on the aborted socket from recording a failure.
- The existing tests that wait for a 2-second timer as the sign that a close has started (ReplaySenderTests.cs:1405; `HoldSwitchAsync` in LiveSenderProfileTests.cs:2070) still find one 2-second timer. The CTS constructor and `WaitAsync(TimeSpan, TimeProvider)` both create it through `TimeProvider.CreateTimer`. The plan already makes the Tester responsible for confirming them.

Objections:

1. minor: "the socket is aborted before `CloseAsync` returns" depends on the order the token's callbacks run in. Approach step 2 relies on disposing the registration waiting for a running callback. But when the deadline fires, `closeTimeout.Token` runs two callbacks: the linked `closeCancel` and the abort registration. If `closeCancel` runs first, `statusSend.WaitAsync(token)` or `receiveLoop.WaitAsync(token)` can complete, and with `ConfigureAwait(false)` its continuation can run inline on the timer thread. `CloseAsync` then reaches the deadline catch and disposes the registration before the abort callback has started. `CancellationTokenRegistration.Dispose` waits only for a callback that is already running, not for one still waiting its turn. So `CloseAsync` can return before the socket is aborted, and AC1/AC2's assertion that it is aborted could fail sometimes. Today the order is safe only because .NET runs callbacks last-registered-first and the plan registers the abort after creating the linked source; nothing documents that order. Instruction for the Dev: in the catch for `closeTimeout.IsCancellationRequested`, also call `EndLifetimeAndAbort()` before `return GetFailure()`. Both calls are idempotent, so the abort before return no longer depends on callback order, and the registration stays only to end a write that does not observe its token. Keep creating the registration after the linked source.

The rest of the plan holds:
- The tier is right.
- The scope is right: the live switch close is fixed through the same method, and there is no sibling close path.
- The rejected alternatives are argued from the area documents.
- AC1-AC4 would catch the reported hang. With plain `HoldSends()` (SendFailingWebSocket.cs:147, :283) the held status write ends through the lifetime token, and the AC1 test also asserts the socket was aborted, so it is not vacuous.
