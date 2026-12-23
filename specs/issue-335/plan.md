# Plan: Disposing IngestClient while a send finishes records no failure

Source: Issue #335
Tier: standard — the disposal of `IngestClient` changes behavior, no security control is created, changed or removed
Security areas touched: Outbound calls (`IngestClient`; what is sent, to whom and with which token stays as it is)

## Problem / root cause

`IngestClient.DisposeAsync` (`src/Censio.Companion.Core/IngestClient.cs`, last lines) waits for the status send and
the receive loop, then disposes `_sendLock`. It does not wait for a message send. When the disposal finishes between
the end of the socket's `SendAsync` and the `finally` of `SendCoreAsync`, `_sendLock.Release()` throws
`ObjectDisposedException`. The general `catch` of `SendMessageAsync` then calls `Fail(ConnectionLost)` and returns
`null`; the filter of the cancellation `catch` matches `OperationCanceledException` only, so a cancellation of the
caller is lost whether it comes before or after the release.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The disposal does not wait for a message send before it disposes `_sendLock` | `DisposeAsync` awaits `_lifetime.CancelAsync()`, `_statusSend` and `receiveLoop` only | confirmed |
| 2 | A `Release()` after the disposal ends as `ConnectionLost` and `null` | documented `SemaphoreSlim.Release` behavior (`ObjectDisposedException`); the catch order of `SendMessageAsync`; the red run of step 5 executes it | confirmed |
| 3 | The existing test allows this order | `SendFailingWebSocket.PassSendAsync` completes `PassedSend` before it returns to `SendCoreAsync` | confirmed |
| 4 | This is what failed in the reported run | to verify: the failure message was not kept, so the forced test fails on the unfixed code and passes with this fix alone (Tester, steps 5 and 6). That proves the defect, not the past run | unverified |
| 5 | Nothing else a finished write runs through throws after the disposal | the linked source and the registrations are only disposed; `EndLifetime` catches `ObjectDisposedException`; the wait for the acknowledgement uses only the caller's token and the time provider | confirmed |
| 6 | "The same order is possible outside the test": not with today's callers | `LiveSender.AttemptAsync` and `PipeReplayRunner.RunSendingAsync` dispose in a `finally` after the awaited sends ended; the class itself allows the order | refuted |
| 7 | The status send has no such defect | the disposal awaits `_statusSend` before it disposes the lock | confirmed |
| 8 | Without the disposal the build fails with CA2213; with the suppression below the *Analyzer gate* passes, and the three files of this change carry no older diagnostic | scratch worktree: build error at the field; then `Diagnostics in changed files: 0`, `PASS` | confirmed |

## Acceptance criteria

- AC1: When the client is disposed after a message's write completed and before the send continues, the continuing
  send records no failure (`Failure` stays `null`) and raises no `Failed`.
- AC2: A cancellation by the caller after that disposal is rethrown by the send as `OperationCanceledException`.
- AC3: A test forces the order "write completed, disposal finished, send continues" without depending on timing: it
  fails in every run on the unfixed code and passes in every run on the fixed code.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `IngestClientDisposeBeforeSendContinuesRecordsNoFailure` | `tests/Censio.Companion.Core.Tests/IngestClientTests.cs` |
| AC2 | `IngestClientDisposeBeforeSendContinuesRecordsNoFailure` | `tests/Censio.Companion.Core.Tests/IngestClientTests.cs` |
| AC3 | `IngestClientDisposeBeforeSendContinuesRecordsNoFailure` | `tests/Censio.Companion.Core.Tests/IngestClientTests.cs` |

Repetition check for AC3, by the Tester, with the completed and the failed count in its report: 30 separate runs of
the new test on the unfixed code (step 5: 30 failed, one failure message quoted), and 30 of it together with
`IngestClientCancellationAfterDisposeIsRethrownWithoutFailure` on the fixed code (step 6: 0 failed). If the test
passes on the unfixed code, the cause is wrong: stop and report to the Lead.

## Approach

**Production (Dev), `IngestClient.cs` only.** Remove `_sendLock.Dispose();` from `DisposeAsync` and put this on the
field, in the form `IconReader` and `PageReader` already use for their semaphores:

```csharp
[System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2213", Justification = "The semaphore is never waited on through its handle, so it holds nothing to dispose; a send may release it after the disposal")]
```

`SemaphoreSlim` holds an operating system resource only once `AvailableWaitHandle` is read, which this class never
does.

**Test double (Tester), `SendFailingWebSocket`.** A new public method `HoldPassedSends`, no parameters, no result:
every following message send is passed to the inner socket, completes `PassedSend` once the inner write completed, and
then waits for `ReleaseSends` before it returns successfully. The wait ignores the send's token and `Abort`: the write
is already done, so neither may turn it into a failure. It lives in `PassSendAsync` and reuses `_releasedSends`; the
documentation of `ReleaseSends` and `_releasedSends` then covers both kinds of hold.

**Test (Tester).** Open with the wrapped socket, collect `Failed`, call `HoldPassedSends`, start the send, let the
server receive it, await `PassedSend`, await the disposal, call `ReleaseSends`, cancel the caller's token, expect
`OperationCanceledException`, then assert `Failure` is `null` and `Failed` was not raised. Every wait is bounded by
`_guard`. Cancelling right after the release is no race: on the unfixed code the release throws either way, on the
fixed code the cancellation is rethrown either way.

Early draft PR: no

## Options considered

- **Leave the semaphore undisposed (chosen).** Removes the cause, not its symptom; established in this repository.
- **Let `DisposeAsync` wait for the message send.** Lost: the disposal would depend on a socket ending its write, and
  it would deadlock in the very order the issue asks the test to force (send held until the disposal finished).
- **Catch `ObjectDisposedException` around `Release()`.** Lost: disposing a `SemaphoreSlim` while another thread uses
  it is documented as not thread-safe, and the catch would hide that, for a disposal that frees nothing.
- **Change only the test.** Lost: the class would keep the defect the issue describes.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Companion.Core` | `IngestClient` | `_sendLock` no longer disposed, suppression with its reason |
| `Censio.Companion.Core.Tests` | `SendFailingWebSocket` | `HoldPassedSends` |
| `Censio.Companion.Core.Tests` | `IngestClientTests` | the new test |

## Signatures (for the Dev's skeleton)

None: the change adds no production member and changes no signature.

## Test files

`tests/Censio.Companion.Core.Tests/IngestClientTests.cs` and
`tests/Censio.Companion.Core.Tests/SendFailingWebSocket.cs` (Tester). The existing test
`IngestClientCancellationAfterDisposeIsRethrownWithoutFailure` stays unchanged: it may meet either order, and both
pass after the fix.

Existing call sites of a changed signature: none. Files no unit test can cover: none.

## Areas

None: no documented behavior changes. `docs/areas/replay-sending.md` already says that `Exit` logs no failure, and no
area document describes the disposal of the client.

## Documentation updates

None. The *Test doubles* entry in `docs/UNIT_TESTS.md` names `SendFailingWebSocket` without listing its modes.

## Architecture check

No guarantee is touched: one message at a time is still written under `_sendLock`, and the disposal still ends the
lifetime, aborts the socket and waits for the status send and the receive loop.

## Security considerations

- [x] Byte or length limits on parsed input: no limits are added or changed.
- [x] Exceptions that can reach a user-visible reason: none; the change removes a wrong `ConnectionLost`.

## Decision records

None: a local fix that follows an existing pattern and touches no guarantee.

## Out of scope / follow-ups

- A disposal **before or during** a write (before: `_lifetime.Token` throws `ObjectDisposedException` once the
  lifetime is disposed) still ends that send with `ConnectionLost`, and a send whose caller never cancels
  after the disposal still ends with `NoAnswer` after 30 seconds. All exist today, differ from the issue's case and
  are not reached by today's callers (fact 6); no follow-up issue.

## Challenge notes

The plan holds up: root cause, fix and the forced-order test are right. There are three minor objections and no major ones.

**What I ran**
- I built the planned test and `HoldPassedSends` in a scratch copy of HEAD (since deleted), with analyzers off, and ran it 5 times each way, together with the existing test.
- Unfixed code: the new test failed 5 of 5. The existing test passed each time.
- With only `_sendLock.Dispose()` removed: both tests passed 5 of 5.
- I did not re-run the analyzer gate, so fact 8 is taken from the plan.

**What I checked by reading**
- **Fact 6 holds.** `LiveSender.SendLoopAsync` awaits every client send directly. The `WhenAny` at `LiveSender.cs:1676` does not include a send. `AttemptAsync` disposes in its `finally`, and so does `PipeReplayRunner.RunSendingAsync`.
- **Fact 5 holds.** After the release only the caller's token, the time provider and local sources are used, and `EndLifetime` catches `ObjectDisposedException`.
- **No sibling defect found in the server's `IngestSession`.** `EndAsync` awaits `_timeoutClose` and `_stoppingClose` before the session's `using` in `IngestEndpoint.cs:142` disposes its lock.

**Objections**

1. **minor (Tester): the red run does not show `ConnectionLost`.**
   - Evidence: the plan expects `OperationCanceledException` first and asserts `Failure` and `Failed` afterwards. On the unfixed code all 5 failures read only "Expected exception of type OperationCanceledException (or derived) but no exception was thrown". The AC1 assertions were never reached, so the quoted message does not confirm fact 2 (`ConnectionLost`).
   - Instruction: in `IngestClientDisposeBeforeSendContinuesRecordsNoFailure`, let the send end first and keep its outcome. Then assert that `Failure` is `null` and `Failed` was not raised, before asserting that the caller's cancellation was rethrown. The step 5 failure message must name the recorded `ConnectionLost`.
   - Why minor: the test already fails and passes in the right places; only the evidence is weaker than the plan says.

2. **minor (Tester): `HoldPassedSends` can hang the disposal if a status send is held.**
   - Evidence: the plan holds "every following message send" and ignores the token and `Abort`. Status sends go through the same `socket.SendAsync` (`SendStatusAsync`), and `DisposeAsync` awaits `_statusSend`. A held status send would therefore block the disposal until `ReleaseSends`.
   - Instruction: say in the XML documentation of `HoldPassedSends` that a held status send blocks the client's disposal until `ReleaseSends`. Do not call `NotifyState` in the new test after the hold starts.
   - Why minor: the planned test sends no status, so it only affects later users of the mode.

3. **minor (Lead's document, exact edit): *Out of scope* omits a third order with the same symptom.**
   - Evidence: `SendCoreAsync` yields (`await Task.Yield()`) before it reads `_lifetime.Token` at `IngestClient.cs:629`. If the disposal finishes in between, `_lifetime` is disposed, the read throws `ObjectDisposedException`, and the general `catch` records `ConnectionLost`. A caller's cancellation is lost there too. The fix does not change this. I found it by reading, not by running it.
   - Instruction: in `plan.md`, *Out of scope / follow-ups*, replace "A disposal **during** a write still ends that send with `ConnectionLost`" with "A disposal **before or during** a write (before: `_lifetime.Token` throws `ObjectDisposedException` once the lifetime is disposed) still ends that send with `ConnectionLost`". Also replace "Both exist today, differ" with "All exist today, differ".
   - Why minor: the issue covers only a send that finishes its write, and no caller today reaches this order.
