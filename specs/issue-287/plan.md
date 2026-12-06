# Plan: The hello's write has no time bound

Source: Issue #287
Tier: standard — a behavior change in the Companion's connection (a hung hello write now ends as no answer) that creates, changes or removes no security control.
Security areas touched: Outbound calls (`IngestClient`, used by `ReplaySender` and `LiveSender`)

## Problem / root cause

`IngestClient.OpenCoreAsync` (`src/Censio.Companion.Core/IngestClient.cs:463`) writes the hello with the caller's token
only; the reply timer starts at line 470, after the write has completed. A server that accepts the upgrade but never
reads leaves the write pending until the caller cancels (Exit). Both callers are affected: the replay hangs in
`Replay: Connecting to server`, and live sending (`LiveSender.AttemptAsync`, `LiveSender.cs:1041`) never reaches its
retry, so `Server: connecting` stays until Exit. `docs/areas/replay-sending.md` (*Hello and profile*, *Limits and
errors*) and `docs/areas/live-sending.md` (*Start and hello*) promise 30 seconds for the hello's answer.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The hello is written with the caller's token only, the 30-second wait starts after the write | `IngestClient.cs:463`, `:470` | confirmed |
| 2 | Messages already bound their write by `ReplyTimeout`, the timeout recording `NoAnswer` before it cancels the write (#285/#289) | `IngestClient.cs:571-613` | confirmed |
| 3 | `Fail` keeps the first problem and returns it, so a later `Fail(ConnectionLost)` from `OpenAsync`'s catch-all returns `NoAnswer` once the timeout recorded it | `IngestClient.cs:277-302`, `:174-177` | confirmed |
| 4 | Both `ReplaySender.ConnectServerAsync` and `LiveSender.AttemptAsync` open through `IngestClient.OpenAsync`; neither calls `NotifyState` before it returns, so no other write or failure source runs during the hello | `ReplaySender.cs:234`, `LiveSender.cs:1041`, `:1116-1120`, `PipeReplayRunner.cs:266-278` | confirmed |
| 5 | A failure during the hello is raised through `Failed` and logged once by `ReplaySender` as `Replay sending failed: <reason>`; `NoAnswer` reads `server does not answer` | `ReplaySender.cs:415-427`, `ReplaySenderTests.cs` (`ReplaySenderWriteTimeoutOnAbortingSocketGivesNoAnswer`) | confirmed |
| 6 | `RecordingTimeProvider.CreateTimer` records every due time, including the timer of `new CancellationTokenSource(TimeSpan, TimeProvider)`; tests count reply timers through it | `tests/Censio.Pipe.Tests/RecordingTimeProvider.cs:171`, `LiveSenderCatalogTests.cs:564` (counts the catalog write's bound) | confirmed |
| 7 | `SendFailingWebSocket` can hold the hello's write: `HoldSends`, `HoldSendsAbortingOnCancellation` and `HoldSendsEndingOnAbort` act on every `SendAsync` once set, and `DuplexReplayConnector`/`QueuedIngestConnector.Enqueue` hand out any `WebSocket` | `SendFailingWebSocket.cs:117-146`, `:314-334`, `QueuedIngestConnector.cs:75` | confirmed |
| 8 | Today every hello starts exactly one `ReplyTimeout` timer, and the tests that count or step through timers (`ExpireReplyTimeoutAsync(…, 1)`, `AdvanceRetryAsync(…, ReplyTimeout, 1)`, `WaitForDelaysAsync(ReplyTimeout, 3)`, `AdvanceThroughTimersAsync`) rely on that count and order | `ReplaySenderTests.cs:298-319`, `LiveSenderTests.cs:2049`, `LiveSenderCatalogTests.cs:564` | confirmed |
| 9 | On the real `ClientWebSocket`, cancelling a pending write aborts the socket; whether the write then throws `OperationCanceledException` or `WebSocketException` is not relied on by this plan (the outcome is decided by the timeout's state, not the exception type) | `IngestClient.cs:572-575` comment; design choice | confirmed |

## Acceptance criteria

- AC1: A hello whose write does not complete is `NoAnswer` once `ReplyTimeout` (30 s) of the time provider has passed
  since the hello's write began, and not one tick before. The replay logs `Replay sending failed: server does not
  answer` exactly once and never `Replay sending failed: server connection lost`, and the socket is aborted. This holds
  for each of the three hung-write behaviors of `SendFailingWebSocket` (held until its token is cancelled; the
  cancellation aborts the socket first; the abort ends the write inline). The path that decides it: the timeout
  callback in `OpenCoreAsync` calls `Fail(NoAnswer)` before it cancels the write, and `Fail` keeps the first problem.
- AC2: The hello's write and the wait for its answer share one bound: an accepted hello starts exactly one timer of
  `ReplyTimeout`, and that timer exists while the hello's write is still pending.
- AC3: In live sending, a hello whose write does not complete ends the attempt after `ReplyTimeout` with the status
  `Retrying` and problem `NoAnswer` (menu line `Server: not answering, retrying`), and a new connection attempt follows
  after the first retry delay (1 s).
- AC4: The caller's cancellation (Exit) while the hello's write is pending is rethrown as `OperationCanceledException`,
  aborts the socket and records no problem (`Failure` stays `null`, no `Replay sending failed` line).

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `ReplaySenderHelloWriteNeverCompletesGivesNoAnswer` (DataRow per hold mode: `held`, `abortingOnCancellation`, `endingOnAbort`) | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |
| AC2 | `ReplaySenderAcceptedHelloStartsOneReplyTimer`; the timer-while-held assertion inside `ReplaySenderHelloWriteNeverCompletesGivesNoAnswer` (it waits for the timer before it advances, as `ReplaySenderSendNeverCompletesGivesNoAnswer` does) | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |
| AC3 | `LiveSenderHelloWriteNeverCompletesRetriesAfterNoAnswer` | `tests/Censio.Companion.Core.Tests/LiveSenderTests.cs` |
| AC4 | `ReplaySenderCancellationDuringHelloWriteIsRethrown` | `tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` |

Each test sets the hold mode on a `SendFailingWebSocket` wrapping the scripted server's client socket before the
connection is opened, so the hello is the held write. Before advancing, a test waits for the reply timer to exist
(`WaitForReplyTimersAsync` / `WaitForDelaysAsync`), never only for the held write.

## Approach

In `OpenCoreAsync`, after the writer check, one deadline bounds the hello's write and the wait for its answer
together, created before the write:

1. `using var helloTimeout = new CancellationTokenSource(ReplyTimeout, _timeProvider);` and a linked source over the
   caller's token, with the timeout registration of step 2. The write uses the linked token.
2. The registration is the one `SendCoreAsync` already has (record `NoAnswer` through `Fail`, then cancel the linked
   source, ignoring `ObjectDisposedException`). It moves into one shared private helper of `IngestClient`,
   `CancellationTokenRegistration RegisterNoAnswerTimeout(CancellationTokenSource timeout, CancellationTokenSource cancel)`,
   used by both `SendCoreAsync` (behavior unchanged) and `OpenCoreAsync`, so no second copy of the callback exists.
3. The answer is awaited with `receiving.WaitAsync(linked token)` instead of `WaitAsync(ReplyTimeout, _timeProvider,
   cancellationToken)`: no second timer. `ObserveAsync` stays in the `finally`.
4. Outcome on the deadline: whatever the write or the wait throws then, `NoAnswer` is already recorded; the existing
   catch-all of `OpenAsync` (`Fail(ConnectionLost)`) returns the recorded `NoAnswer` (fact 3). An explicit
   `catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested == false &&
   helloTimeout.IsCancellationRequested)` returning `Fail(ReplaySendProblemKind.NoAnswer)` around the wait is allowed
   for clarity; the `TimeoutException` catch of today's wait goes, as the wait no longer throws it.
5. The timeout sources and the registration are disposed before `HandleHelloReply` starts the receive loop, so a timer
   firing after an accepted answer cannot fail the connection that was just accepted. After disposing the
   registration (whose `Dispose` waits for a callback running on another thread), `OpenCoreAsync` returns
   `GetFailure()` when it is not null, before `HandleHelloReply`, so a deadline that fired after the answer arrived
   ends the hello as `NoAnswer` instead of accepting it; a code comment says why, as `SendCoreAsync` does.
6. Caller cancellation is unchanged: `OpenAsync` aborts the socket and rethrows when the caller's token is cancelled.

The resource bound (one write over the network) is observed through the injected `TimeProvider`: the tests count the
`ReplyTimeout` timers of `RecordingTimeProvider` and advance it.

No new user-visible text: `server does not answer` and `Server: not answering, retrying` exist.

Early draft PR: no

## Options considered

- **One deadline over write and answer (chosen).** Keeps the documented promise literally (the answer within 30
  seconds of the hello), starts one timer per hello as today, so no existing timer-counting test changes.
- **A separate 30-second write bound, then today's 30-second answer wait**, as #285 did for messages: lost, because
  the hello's answer could then take up to 60 seconds against the 30 the area documents state, and every test that
  counts or steps through hello timers (fact 8) would need a second timer and a new order, in replay and live tests.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Companion.Core` | `IngestClient` (`src/Censio.Companion.Core/IngestClient.cs`) | `OpenCoreAsync` bounded by one deadline; new private helper `RegisterNoAnswerTimeout` shared with `SendCoreAsync` |

## Signatures (for the Dev's skeleton)

None: no public or internal member changes. The private helper is described in *Approach*; the skeleton holds nothing
the tests depend on.

## Test files

`tests/Censio.Companion.Core.Tests/ReplaySenderTests.cs` and `tests/Censio.Companion.Core.Tests/LiveSenderTests.cs`
(Tester). Existing test code that calls a changed signature: none. Existing tests kept unchanged: the hello-timeout
and timer-stepping tests of fact 8 — the hello still starts one `ReplyTimeout` timer, now before the write, which
creates no timer of its own; the Tester confirms they pass unchanged and adapts one (with the reason in the result)
only if it does not.

Files no unit test can cover: none.

## Areas

- `docs/areas/replay-sending.md` (+20 words; 3,040 words now): *Hello and profile* — the 30 seconds for the answer are counted from the
  start of the hello's write, so a server that does not take the hello is no answer too; *Limits and errors*, row
  `server does not answer` — "within 30 seconds of the hello" becomes "within 30 seconds of the start of the hello,
  also a hello the server does not take".
- `docs/areas/live-sending.md` (+3 words; 4,984 words now, 16 below `AREA_MAX_WORDS`, so the edit stays this short):
  *Start and hello* — "30 seconds for the upgrade and for the hello's answer" becomes "30 seconds for the upgrade and
  from the hello's write to its answer".

## Documentation updates

- `docs/areas/replay-sending.md`, `docs/areas/live-sending.md`: as *Areas* (Dev, once the code is green).
- Sweep: `docs/ARCHITECTURE.md` names only the server's 30-second send bound (line 97), not the Companion's hello —
  no change; `README.md` and `docs/USER_GUIDE.md` state no hello timeout — no change. No changelog file exists; the
  PR's release-notes label is the orchestrator's.

## Architecture check

No guarantee of `.squad/project.md` is touched: the token and what is sent are unchanged; only the time a hung hello
can hold a run is bounded, as `docs/areas/replay-sending.md` already promises.

## Security considerations

- [x] No limits on parsed input change — no limits.
- [x] Exceptions reaching a user-visible reason: any exception of the hello's write or wait after the deadline ends as
  `NoAnswer` (`Replay error: server does not answer`, `Server: not answering, retrying`); before it, as today
  (`ConnectionLost`, caller cancellation rethrown). No exception text reaches the status or log.

## Decision records

- none: no decision beyond the obvious fix — the bound and its start are behavior, stated in the area documents;
  the rejected separate write bound is named here and in the PR description, and no guarantee is touched.

## Out of scope / follow-ups

Related defect found while planning, proposed as a linked issue (orchestrator creates it):

- Title: `[Companion] Closing a connection can hang on an unbounded write`
- Body: `IngestClient.CloseAsync` (`src/Censio.Companion.Core/IngestClient.cs:241`, `:255`) first awaits the last
  status send, whose write uses only the client's lifetime token (`SendStatusAsync`, `:648`), then writes the close
  frame with only the caller's token; the 2-second wait for the server's close starts after both. A server that stops
  reading at the end of a run hangs the close until Exit, although `docs/areas/replay-sending.md` (*Order of a run*,
  step 6) bounds it by 2 seconds. Found while planning #287.

## Challenge notes

Devil's Advocate, plan mode, issue #287 (`/home/user/Censio/specs/issue-287/plan.md`). I read the issue through the REST API. Its text matches the plan's problem statement.

The plan holds up on the main points:
- **Root cause confirmed.** `src/Censio.Companion.Core/IngestClient.cs:463` writes the hello with only the caller's token. The 30-second wait (`:470`) starts after that write.
- **Fact 3 is correct.** `Fail` keeps the first problem (`:277-302`), so the catch-all in `OpenAsync` (`:174-177`) returns the `NoAnswer` the timeout already recorded.
- **The timer count stays the same.** `new CancellationTokenSource(TimeSpan, TimeProvider)` creates its timer through `RecordingTimeProvider.CreateTimer` (`tests/Censio.Pipe.Tests/RecordingTimeProvider.cs:171`). That timer replaces the timer of today's `WaitAsync(ReplyTimeout, _timeProvider, …)`, so tests that count or step through timers (`ReplaySenderTests.cs:310`, `:1811-1838`, `LiveSenderTests.cs:2049`) still see one `ReplyTimeout` timer per hello.
- **AC3's 1 s first retry is correct.** `LiveSender.RetryDelays[0]` (`LiveSender.cs:251`, `:972`) applies after a failed attempt, `Retrying` is set at `:964`, and the menu text is in `TrayMenu.cs:353`.
- **The rejected option, alternatives, scope and tier are sound.** The sibling unbounded writes (`CloseAsync`, `SendStatusAsync`) are already in the proposed follow-up issue.

Objection 1 (minor): Approach step 5 claims that "a timer firing after an accepted answer cannot fail the connection that was just accepted". Disposing the timeout sources first does not guarantee that. Today `receiving.WaitAsync(ReplyTimeout, …)` (`IngestClient.cs:470`) ends one way only: with the answer or with a `TimeoutException`. With the new design, the deadline timer can fire after `receiving.WaitAsync(linked token)` has returned the answer and before the registration is disposed. Its callback then calls `Fail(NoAnswer)`, which aborts the socket and raises `Failed`. `HandleHelloReply` would still return `null` (accepted) and start the receive loop on an aborted socket, so `OpenAsync` reports an accepted hello while `Failure` is `NoAnswer`. Why minor: the Dev can close this window without changing the plan. Instruction for the Dev: dispose the timeout registration (its `Dispose` waits for a callback running on another thread) before `HandleHelloReply`. After that, if `GetFailure()` is not null, return it instead of handling the reply. Write a code comment saying why, as `SendCoreAsync` (`:572-577`) does for its own ordering.

## Security notes

Security plan review, issue #287: `/home/user/Censio/specs/issue-287/plan.md` at HEAD dabe8ce

I read the plan alongside `src/Censio.Companion.Core/IngestClient.cs` (`OpenAsync` :162-178, `Fail` :277-302, `OpenCoreAsync` :441-485, `HandleHelloReply`, `SendCoreAsync` :571-613), `.squad/routing.md` (*Tiers*) and `.squad/project.md` (*Security areas*, Outbound calls). I ran no probes and no measurements; none were needed (see Measurements).

**Tier and areas**
- `standard` is correct. The change adds a time bound so a server that never reads cannot hold the Companion's outbound connection. That is robustness on an outbound call. It creates, changes or removes no security control: the token, the hello's content, the target address and the network exposure all stay the same.
- *Security areas touched* lists Outbound calls (`IngestClient`, used by `ReplaySender` and `LiveSender`). That is complete:
  - The user-visible text is unchanged (`server does not answer`, `Server: not answering, retrying`).
  - No exception text reaches the status or the log, because `OpenAsync`'s catch-all maps everything to a kind.
  - No log call is added.

**Failure handling (fail closed)**
- On the deadline, the callback calls `Fail(NoAnswer)` before it cancels the write. `Fail` keeps the first problem (:283-284) and returns `GetFailure()`. So any later `Fail(ConnectionLost)` still returns `NoAnswer`, whether it comes from `OpenAsync`'s catch-all or from `HandleHelloReply` after the aborted read. This holds for all three hold modes of `SendFailingWebSocket` and whatever exception type the real `ClientWebSocket` throws (fact 9).
- When the user exits (the caller cancels), the `when (cancellationToken.IsCancellationRequested)` filter still aborts the socket and rethrows (AC4).
- Reusing the existing `SendCoreAsync` callback through one shared helper avoids a second copy of the abort logic.

**Measurements**
- Fact 6 (a `CancellationTokenSource(TimeSpan, TimeProvider)` timer is recorded by `RecordingTimeProvider.CreateTimer`) is already confirmed by an existing passing test that counts the catalog write's bound (`LiveSenderCatalogTests.cs:564`).
- Fact 9 is deliberately not relied on: the outcome depends on the timeout's state, not on which exception the write throws.
- No security property in the plan rests on an unmeasured library behavior.

**Findings**

1. [NON-BLOCKING] Plan, *Approach* step 5: the claim "a timer firing after an accepted answer cannot fail the connection that was just accepted" does not hold as written.
   - Today, `receiving.WaitAsync(ReplyTimeout, …)` (`IngestClient.cs:470`) settles the race in one step: either the wait times out or it returns the answer.
   - Under the plan, the deadline is a separate callback. It can fire after `receiving` has completed with `ContractHelloAccepted` but before the registration is disposed. It then runs `Fail(NoAnswer)`: it records the failure, raises `Failed` (which `ReplaySender.OnClientFailed` logs as `Replay sending failed: server does not answer`; `LiveSender` :1039 sets `failed`) and aborts the socket.
   - `HandleHelloReply` then still takes the `ContractHelloAccepted` branch and returns `null`, and it starts `ReceiveLoopAsync` on the aborted socket. `OpenAsync` therefore reports "accepted" while `Failure` is `NoAnswer`.
   - The fail-safe parts hold (the socket is aborted, and later sends return `null`), but the caller sees two contradictory outcomes.
   - Smallest fix: add one sentence to step 5 of *Approach*: "After disposing the registration (whose `Dispose` waits for a callback running on another thread), `OpenCoreAsync` returns `GetFailure()` when it is not null, before `HandleHelloReply`, so a deadline that fired after the answer arrived ends the hello as `NoAnswer` instead of accepting it." No new test is required; the Tester may pin it if the window can be reached deterministically.
   Recommendation: fix now

2. [NON-BLOCKING] *Out of scope / follow-ups*: the proposed issue for the unbounded writes in `CloseAsync` (`IngestClient.cs:241`, `:255`, and `SendStatusAsync` :648 with only `_lifetime.Token`) is the right place for that defect. A status write with no time bound is the same hang class on the same outbound connection, so the issue should be created as written. It is not part of this change.
   Recommendation: issue
