**Tier: patch.** Only test code changes: 19 changed lines (18 added, 1 removed) in two files under `tests/`. There is no production logic, dependency, permission or schema change, and every edit is exact. Security areas touched: none (`IngestSession` itself is not edited). No `plan.md`, no decision record, no documentation update. The `InMemoryDuplexStream` row in `docs/UNIT_TESTS.md` ("a connection end, for real `WebSocket` pairs") and `docs/areas/ingest.md` stay true. Early draft PR: no.

## Root cause: confirmed

The issue's likely cause is right, and it is a defect of the tests, not of the server.

- `IngestSession.SendAsync` bounds the hello reply with `new CancellationTokenSource(SendTimeout, _timeProvider)` (30 seconds). It disposes the source only after `WebSocket.SendAsync` returns.
- The client can receive the reply before that. `StartAcceptedSessionAsync` then returns, and the test's `Advance` of 30 seconds or more cancels the send that is still finishing. The cancelled send aborts the server's socket.

**Measurement** (scratch worktree, removed since). The server end's `InMemoryDuplexStream.WriteAsync` was held for 300 ms after its bytes were in the pipe:

| State | Result of the three tests |
| ----- | ------------------------- |
| Write held, without the fix | 3 of 3 fail with the issue's exact exception |
| Write held, with the fix below | 3 of 3 pass |

**Other claims checked by reading**
- The hello timer is not the cause: `_helloPhase` is decided and the timer disposed before the reply is sent.
- The three named tests are the only ones in `IngestSessionTests` exposed to this. The other `Advance` calls there come before any reply, advance only the 2-second close wait, or (`IngestSessionRepliesNotReadEndsConnectionAfterSendTimeout`) first wait for the acknowledgement's own timer, which is created after the hello reply's send ended.

## Approach, and where it deviates from the issue

The issue proposes sending a `status` message, or the first part, and waiting on `BytesRead`. Instead, the shared `StartAcceptedSessionAsync` waits until the server's end has a read in progress.

- **Why it proves the send ended:** the hello's read is over before the reply is sent. The session starts its next read only in `RunMessagePhaseAsync`, after `SendAsync` returned and disposed its timeout.
- **Why it is better here:**
  - The two idle tests keep their meaning: the Companion really sends nothing after its hello.
  - The three test bodies stay unchanged.
  - Every later test that uses the helper is protected too.
- The wait is bounded by `_followerBound` (10 seconds) and is not a fixed delay.

## Exact edits (orchestrator)

Both files use CRLF. The same diff is ready as a patch, and `git apply --check` passes on the current head: `/tmp/claude-0/s/175621363183/scratchpad/lead392.peHW/fix.patch`

**1. `tests/Censio.Server.Tests/InMemoryDuplexStream.cs`**: after the `BytesRead` property, before `#endregion // Properties`, add:

```csharp
    /// <summary>
    /// Gets a value indicating whether a read from this end is in progress.
    /// </summary>
    public bool IsReading
    {
        get
        {
            lock (_lock)
            {
                return _isReading;
            }
        }
    }

```

**2. `tests/Censio.Server.Tests/IngestSessionTests.cs`**, `StartAcceptedSessionAsync`:

- Replace the summary line `/// Starts a session and has its hello with the stored token accepted.` with
  `/// Starts a session, has its hello with the stored token accepted and waits until the session reads its next message.`
- Between the `Assert.IsInstanceOfType<ContractHelloAccepted>(...)` line with its blank line and `return session;`, add:

```csharp
        // The session reads on only after the reply's send ended, so a test that advances the clock cannot run into its send timeout
        Assert.IsTrue(SpinWait.SpinUntil(() => session.ServerStream.IsReading, _followerBound), "The session should read on after its reply");

```

In the scratch worktree with exactly these edits, the *Analyzer gate* passed with 0 diagnostics in changed files, and *Format check* found 0 files to format. No suppression is needed.

## Acceptance criteria and their checks

- **AC1:** The cause is confirmed. Check: the measurement above, first row.
- **AC2:** None of the three tests advances the clock while the send of the hello reply can still be running. Check: the measurement above, second row. Covers both edits; removing the wait brings back the first row's failures.
- **AC3:** The three tests pass in 50 repeated runs, and the full `Censio.Server.Tests` run passes. Check: the `--check` loop and *Test (project)* below. **Not run yet; owner: orchestrator.**
- **AC4:** `IngestSession` keeps its behavior, including the 30-second send timeout. Check: the diff holds no file under `src/`, and the existing `IngestSessionRepliesNotReadEndsConnectionAfterSendTimeout` (asserts 30 seconds) passes in the full project run.

No new test is written: the edits are test support code, exercised by every caller of `StartAcceptedSessionAsync`. The existing tests keep their `TestCategory` ids, which belong to earlier specs.

## Gate stamp

`Censio.Companion.Core.Tests` links `InMemoryDuplexStream.cs`, so both test projects run. The filter `StaysConnected` matches exactly the three tests in `Censio.Server.Tests`.

```bash
python3 .squad/tools/gate-stamp.py issue-392 --project Project=Server --project Project=Companion.Core --check 'failed=0; for i in $(seq 50); do dotnet test tests/Censio.Server.Tests -c Release --no-build --filter FullyQualifiedName~StaysConnected >/dev/null || failed=$((failed+1)); done; echo "completed 50, failed $failed"; test $failed -eq 0'
```

The loop needs a current Release build. If `gate-stamp.py` does not run the check after the *Analyzer gate*'s build, run *Build* first. Log the completed and failed counts.

RESULT: DONE
