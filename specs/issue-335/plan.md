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

- A disposal **during** a write still ends that send with `ConnectionLost`, and a send whose caller never cancels
  after the disposal still ends with `NoAnswer` after 30 seconds. Both exist today, differ from the issue's case and
  are not reached by today's callers (fact 6); no follow-up issue.
