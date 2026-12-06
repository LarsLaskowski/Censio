# Plan: A write that times out can be reported as connection lost

Source: Issue #285
Tier: standard — a behavior change (which problem a timed-out write ends with) in the shared `IngestClient`; it creates, changes or removes no security control.
Security areas touched: Outbound calls (`IngestClient`, used by the replay's WebSocket and by live sending)

## Problem / root cause

`IngestClient.SendCoreAsync` (`src/Censio.Companion.Core/IngestClient.cs:572-596`) bounds the write by a
`CancellationTokenSource(ReplyTimeout, _timeProvider)` linked into the token it hands to `socket.SendAsync`. When the
timer fires while the write is pending, the real WebSocket aborts itself inside `Cancel` (fact 2), **before** the
send path records anything. The aborted socket fails the receive loop's pending read, which `ReadMessageAsync` maps
to `ConnectionLost` (387-390) and `ReceiveLoopAsync` passes to `Fail` (671). The send path meanwhile turns the
cancellation into a `TimeoutException` (593-596) and calls `Fail(NoAnswer)` (415). `Fail` keeps the first problem
(285-286), so the thread that reaches it first decides: `NoAnswer` or `ConnectionLost`. The area documents promise
`NoAnswer` (fact 8). Live sending runs over the same client (fact 9) and has the same race (`Server: connection
lost, retrying` instead of `Server: not answering, retrying`).

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The write's timeout token is linked into the token passed to `socket.SendAsync`; the send-lock wait uses the same token | `IngestClient.cs:572-586` | confirmed |
| 2 | Cancelling the token of a pending `ManagedWebSocket.SendAsync` aborts the socket synchronously inside `Cancel` (state `Aborted`, stream disposed); the pending receive then ends with `TaskCanceledException`, asynchronously (not yet completed right after `Cancel`); `Abort()` ends a pending send that has no token (`TaskCanceledException`) | Lead's scratch probe outside the repository, .NET SDK 11.0.100: `WebSocket.CreateFromStream` over a stream whose reads and writes hang until disposed. Output: `1 right after Cancel (same thread): state=Aborted streamDisposed=True recvDone=False`, `1 send: TaskCanceledException`, `1 recv: TaskCanceledException`, `2 send after Abort: TaskCanceledException`. The runtime source could not be opened from the session | confirmed |
| 3 | Any exception of a read is `ConnectionLost`; the receive loop fails with it unless the lifetime is cancelled or a close started | `IngestClient.cs:387-390`, `658-673` | confirmed |
| 4 | The send path maps the write timeout to `TimeoutException` → `Fail(NoAnswer)` | `IngestClient.cs:593-596`, `413-418` | confirmed |
| 5 | `Fail` records the first problem under the lock, raises `Failed` once with it, then aborts the socket and releases the awaited acknowledgement; a later `Fail` returns the recorded problem | `IngestClient.cs:277-302` | confirmed |
| 6 | The race of the issue is real: facts 1-5 leave the order of the two `Fail` calls to thread scheduling | reading of facts 1-5 | confirmed |
| 7 | No test covers it: `SendFailingWebSocket.HoldSends` ends a held send by its token's cancellation without aborting the socket, so the receive loop never fails | `tests/Censio.Companion.Core.Tests/SendFailingWebSocket.cs` (`HoldAsync`, `Abort`) | confirmed |
| 8 | `docs/areas/replay-sending.md` (*Limits and errors*): a message the server does not take within 30 seconds is `server does not answer`; `docs/areas/live-sending.md:211`: no acceptance of a message within 30 seconds is `Server: not answering, retrying` | both files | confirmed |
| 9 | Live sending uses the same client and reads its problem from `Failed` / `Failure` | `LiveSender.cs:1035-1039`, `1470`, `1533` | confirmed |
| 10 | The tests count reply timers: a send has two timers of `ReplyTimeout` (write and acknowledgement), and `ReplaySenderSendNeverCompletesGivesNoAnswer` waits for the write's one | `ReplaySenderTests.cs:50` (`ReplyTimersPerSend = 2`), `386`, `1558` | confirmed |
| 11 | A send-lock wait that times out (a status write holds the lock) aborts nothing, so that case has no race today | `SemaphoreSlim.WaitAsync` with a token; `IngestClient.cs:577` | confirmed |
| 12 | The log line of the replay's `NoAnswer` is `Replay sending failed: server does not answer` | `ReplaySenderTests.cs:818` | confirmed |

## Acceptance criteria

- AC1: When a message's write is still pending at the reply timeout on a socket that aborts itself when the token of
  a pending write is cancelled and whose pending receive then fails, the send ends with `NoAnswer` (replay: problem
  `NoAnswer`), and the failure is logged exactly once, as `Replay sending failed: server does not answer`; no
  `Replay sending failed: server connection lost` line is logged. The decision is made by `IngestClient.Fail`
  (first problem wins) and the order in which the write timeout and the receive loop reach it.
- AC2: Unchanged behavior: a write that never completes is still not finished one tick before the reply timeout and is
  `NoAnswer` at it, with exactly one reply-timeout timer for the write (also behind a hanging status write); the
  caller's cancellation of a send is still rethrown and aborts the connection.
- AC3: When the socket's abort ends the pending write at once, on the aborting thread, the write timeout still ends the
  send with `NoAnswer`, logged once, and no exception leaves the timer's callback (on a real timer it would end the
  process). Decided by the write timeout's callback in `IngestClient.SendCoreAsync`.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `ReplaySenderWriteTimeoutOnAbortingSocketGivesNoAnswer` (new) | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |
| AC2 | `ReplaySenderSendNeverCompletesGivesNoAnswer` (both rows), `ReplaySenderCallerCancellationIsRethrown` (existing, unchanged but for the added `[TestCategory("AC2")]`) | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |
| AC3 | `ReplaySenderWriteTimeoutWithSendEndedByAbortGivesNoAnswer` (new) | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |

AC1's test, Arrange as `ReplaySenderSendNeverCompletesGivesNoAnswer` (`isStatusWriteHanging = false`) with the new
mode of the double (*Test files*): advance to one tick before the reply timeout (not completed), then one tick; assert
the problem `NoAnswer`, exactly one `Replay sending failed: server does not answer` entry and no
`Replay sending failed: server connection lost` entry. It must fail on the unfixed code in step 5 on every run.

AC3's test, Arranged as AC1's but with `HoldSendsEndingOnAbort` (*Test files*): the same two advances, the last one
must not throw; assert the problem `NoAnswer` and exactly one `Replay sending failed: server does not answer` entry.
The Tester runs it on `ee4d0b1` first and confirms it fails there because `Advance` throws (an
`ObjectDisposedException` of `writeCancel`, possibly inside an `AggregateException`), not by an assert.

## Approach

Record the failure before anything can abort the socket. In `SendCoreAsync`:

1. Keep the one `CancellationTokenSource(ReplyTimeout, _timeProvider)` (`writeTimeout`) — two reply timers per send
   stay (fact 10) — but no longer link it into the token of the lock wait and the write.
2. Add `writeCancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken)`; `_sendLock.WaitAsync` and
   `socket.SendAsync` take `writeCancel.Token`, so the caller's cancellation still aborts the write (AC2).
3. Register on `writeTimeout.Token` one callback that calls `Fail(ReplaySendProblemKind.NoAnswer)` first — which
   records `NoAnswer`, raises `Failed`, then aborts the socket (fact 5) — and then `writeCancel.Cancel()`, which ends a
   lock wait or a write on any socket, whether or not its abort ends it (fact 2: it does for the real one). Declare
   the registration after `writeCancel` so it is disposed first; disposing it waits for a callback running on
   another thread, but not for one on its own thread: when the abort inside `Fail` ends the write at once on the
   timer's thread, the send path leaves its `using` blocks inside the callback and `writeCancel` is already disposed
   when the callback cancels it. The callback therefore wraps `writeCancel.Cancel()` in
   `try { … } catch (ObjectDisposedException) { … }`, with a comment inside the catch block saying the write has
   already ended (AC3). An unhandled exception there would end the process.
4. The existing catch maps the resulting `OperationCanceledException` (caller not cancelled, `writeTimeout` cancelled)
   to `TimeoutException` → `Fail(NoAnswer)`, a no-op now; any other exception of the aborted write reaches
   `Fail(ConnectionLost)`, also a no-op. The receive loop's `Fail(ConnectionLost)` after the abort is a no-op too.
   `Failed` is raised once, with `NoAnswer`.

The receive loop, `ReadMessageAsync`, `Fail` and the acknowledgement wait (line 599, whose timeout aborts nothing
before `Fail`) are unchanged. A timer that fires in the instant after the write completed but before the
registration is disposed fails the run with `NoAnswer`: a write that ends exactly at 30 seconds may count either
way, as the 30-second bound allows. No new user-visible output.

Early draft PR: no

## Options considered

- **Chosen: the timeout's callback records `NoAnswer` before the write is cancelled** — one place, deterministic,
  independent of how a socket reacts to cancellation or abort (AC3 covers an abort that ends the write inline).
- **Tolerate the disposed `writeCancel` with a flag that the send path sets before it leaves the scope**, checked by
  the callback before `Cancel` (round-1 finding): lost — correct only together with the dispose-waits rule for
  other threads, while the `ObjectDisposedException` catch is correct on its own and local to the callback.
- **Register a callback on the existing linked timeout token and rely on callback order** (LIFO on one
  `CancellationTokenSource`): lost — the order of callbacks is an implementation detail of the runtime, not a
  documented guarantee.
- **Let the receive loop map `ConnectionLost` to `NoAnswer` while a timed-out write is pending** (a flag set by the
  timer): lost — the same callback is needed to set the flag, plus logic in a second place.
- **Await the write with `WaitAsync(ReplyTimeout)` and call `Fail(NoAnswer)` on `TimeoutException`, as the hello
  does**: lost — the 30 seconds bound the lock wait and the write together, which would need a remaining-time
  computation, and a write ended only by `Abort` would have to be observed afterwards.
- **Let `NoAnswer` override an earlier `ConnectionLost` in `Fail`**: lost — `Failed` has already been raised and
  logged with the first problem; it breaks "a failure is logged once".

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Companion.Core` | `IngestClient` (`src/Censio.Companion.Core/IngestClient.cs`) | `SendCoreAsync` as *Approach* |
| `Censio.Companion.Core.Tests` | `SendFailingWebSocket`, `ReplaySenderTests` | new double mode, new test, `AC2` categories |

## Signatures (for the Dev's skeleton)

None: the change is private to `IngestClient.SendCoreAsync`; no skeleton (step 4 skipped).

## Test files

- `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` — AC1's new test; `[TestCategory("AC2")]` added to the two
  existing tests of AC2 (Tester).
- `tests/Censio.Companion.Core.Tests/SendFailingWebSocket.cs` — new public method
  `public void HoldSendsAbortingOnCancellation()` (Tester): every following message send is held as by `HoldSends`,
  except that the cancellation of a held send's token, in one callback, first aborts the socket and then ends the
  held send; while this mode is on, `Abort()` also ends a pending `ReceiveAsync` of the double at once, on the
  aborting thread. The abort on cancellation models the real socket (fact 2); ending the receive synchronously is a
  deliberate worst-case ordering (the real receive ends asynchronously), chosen so the receive loop reaches `Fail`
  before the send path on the unfixed code on every run. Its XML documentation says both. `HoldSends` and the
  existing tests are unchanged.
- `tests/Censio.Companion.Core.Tests/SendFailingWebSocket.cs` — new public method `public void HoldSendsEndingOnAbort()`
  (Tester, amendment AC3): every following message send is held as by `HoldSends`, and `Abort()` ends a held send at
  once with an `OperationCanceledException`, through a `TaskCompletionSource` created **without**
  `RunContinuationsAsynchronously`, so the send's awaiting continuation runs on the aborting thread (the reviewer's
  probe, `/tmp/claude-0/s/444654161379/scratchpad/odeprobe/Program.cs`, shows the shape). The cancellation of the
  held send's token also ends it, as in `HoldSends`. The existing double cannot cover AC3: in
  `HoldSendsAbortingOnCancellation`, `Abort()` ends only the receive, and the held send ends from the token's own
  callback, after `Cancel` has started. XML documentation says it models an abort that completes the write inline.

Existing test code that calls a changed signature: none.

Files of the change no unit test can cover: none.

## Areas

- `docs/areas/replay-sending.md (+0 words)` and `docs/areas/live-sending.md (+0 words)`: unchanged; both *Limits and
  errors* sections already state the behavior the fix restores (fact 8).

## Documentation updates

- `docs/UNIT_TESTS.md` (Test doubles +0 words): none needed — the entry names `SendFailingWebSocket` without its modes.
- None other: no setting, text or format changes; the PR carries the bug release-notes label (`docs/CONTRIBUTING.md`).

## Architecture check

`docs/ARCHITECTURE.md` and the guarantees in `.squad/project.md` are untouched: one message in flight, the 30-second
bounds, "a failure is logged once" and "no exception text reaches the status or the log" all hold; the fix only makes
the documented reason deterministic.

## Security considerations

- [x] No limits: no parsed input or byte limit changes.
- [x] Exceptions reaching a user-visible reason: none new. The timer callback runs `Fail`, whose `Failed`
  subscribers (`ReplaySender.OnClientFailed` → `CompanionLog`, `LiveSender` → `TrySetResult`) run on the timer's
  thread instead of a pool thread; the problem kind, not an exception, reaches the status and the log.
- The connection still fails closed: the socket is aborted at the timeout as before, only after the reason is
  recorded.

## Decision records

- none: no decision beyond the obvious fix; the options above are implementation variants of one documented rule.

## Out of scope / follow-ups

Related defects found while reading, not fixed here (proposed issues for the orchestrator):

1. **[Companion] The hello's write has no time bound** — body: `IngestClient.OpenCoreAsync` (`IngestClient.cs:463`)
   writes the hello with only the caller's token; the 30-second wait starts after the write, so a server that
   accepts the upgrade but never reads hangs the run until Exit, although `docs/areas/replay-sending.md` bounds the
   hello's answer by 30 seconds. Unverified by a test.
2. **[Companion] Exit during a pending send may log a connection loss** — body: the caller's cancellation aborts the
   socket (`IngestClient.cs:407-411`) before `DisposeAsync` cancels the lifetime, so the receive loop can call
   `Fail(ConnectionLost)`, and a replay may log `Replay sending failed: server connection lost` at Exit. Unverified:
   found by reading; `ReplaySenderCallerCancellationIsRethrown` does not check the log.

## Challenge notes

I found no major objections and one minor one about how the new test double has to be built.

**What I checked in the code:**
- The race is real. `SendCoreAsync` links `writeTimeout` into the token it passes to the lock wait and the write (`src/Censio.Companion.Core/IngestClient.cs:572-586`). A failed read maps to `ConnectionLost` (387-390). The receive loop calls `Fail` with it (671). The send path maps the timeout to `TimeoutException`, which becomes `Fail(NoAnswer)` (593-596, 413-418). `Fail` keeps whichever problem arrives first, raises `Failed` once and only then aborts the socket (277-302).
- The plan does not miss a sibling path:
  - The hello's answer timeout (470-473) and the acknowledgement timeout (599) both call `Fail` before anything aborts the socket.
  - The status write (627-631) has no timer.
  - The catalog upload goes through the same `SendMessageAsync` (210).
  - The hello's write with no time bound (463) is correctly listed as a follow-up.
- The fix keeps the caller's cancellation intact. With `writeCancel` linked to the caller's `cancellationToken`, the catch filter at 593 still lets that cancellation through to `AbortSocket` and the rethrow (407-411).
- Moving `Failed` onto the timer's thread is safe:
  - `ReplaySender.OnClientFailed` only logs (`src/Censio.Companion.Core/ReplaySender.cs:415-418`).
  - The `Failed` handler in `src/Censio.Companion.Core/LiveSender.cs:1037-1039` completes a `TaskCompletionSource` that runs its continuations asynchronously.
  - The callback holds no lock while it runs, so disposing the registration cannot deadlock.
- The replay logs a failure only from `OnClientFailed`, so "logged exactly once" in AC1 can be tested.
- The test double: `SendFailingWebSocket.Abort` only forwards to the inner socket, and `HoldAsync` ends on the token without aborting (`tests/Censio.Companion.Core.Tests/SendFailingWebSocket.cs`), so fact 7 is right.
- The existing test keeps its `AC7` category. Adding `AC2` as a second category is allowed (`docs/UNIT_TESTS.md:101-106`).

**Objection:**
- `minor`: AC1's new test only fails on the unfixed code every time if the receive loop reaches `Fail(ConnectionLost)` within the same callback, before the held send ends. That works only if the receive completes inline: `ReadMessageAsync` (`IngestClient.cs:349`) and `ReceiveLoopAsync` (`IngestClient.cs:660`) both await with `ConfigureAwait(false)`.
  - Instruction to the Tester: in `HoldSendsAbortingOnCancellation`, wrap the pending `ReceiveAsync` (the `ArraySegment` overload, which `IngestClient.cs:349` uses) in a `TaskCompletionSource` created **without** `TaskCreationOptions.RunContinuationsAsynchronously`. Every other `TaskCompletionSource` in this double has that option. Ignore and observe the inner socket's receive that ends later.
  - When the test is run against the unfixed code, confirm that the run logs `Replay sending failed: server connection lost`, not just that the test failed.
  - Why this is minor: the plan already says what is intended ("on the aborting thread"). This is a detail the Tester can follow without changing the plan.

Relevant files:
- /home/user/Censio/specs/issue-285/plan.md
- /home/user/Censio/src/Censio.Companion.Core/IngestClient.cs
- /home/user/Censio/tests/Censio.Companion.Core.Tests/SendFailingWebSocket.cs
- /home/user/Censio/tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs

## Amendments

| Criterion | Change | Reason | Step | Decided by |
| --------- | ------ | ------ | ---- | ---------- |
| AC3 | added: the write timeout tolerates an abort that ends the write inline on the timer's thread | review round 1 (non-blocking): `writeCancel.Cancel()` after its disposal threw `ObjectDisposedException` on the timer thread in a probe | 8 | Lead |
