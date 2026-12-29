# Result: issue #381, plan

**Tier: `patch`.** The change edits test code in one file, 18 changed lines (17 added, 1 removed) against a limit of 30. It touches no production code, dependency, CI or build file, and I can name the exact edits. No `plan.md` and no decision record. Security areas touched: none.

## Cause (reproduced)

The test is at fault, not `GoodsSearchField`. Its setup is a state MudBlazor does not produce itself, and that starts a background task which races with the rest of the test.

1. `TypeAsync("Ho")` starts MudBlazor's 300 ms delay. The test drops the text, but the delay is still pending.
2. The value change that follows makes MudBlazor validate the field. For row `(False, "wo")` that change is the late text itself. For row `(True, "")` it is the new `Value`.
3. With a delay pending, that validation cancels it through `CancelAsync`, which finishes on the thread pool. Nothing in the test awaits it.
4. If it finishes only after the test has typed `Ho` again, it sets MudBlazor's private `_validated` to true.
5. The blur then skips validation, which is the step that applies a pending text. `applied` stays empty.

When MudBlazor applies a late text itself, on blur or at the end of the delay, it has already cleared the pending delay.

**Failing assertion**, the same in all 5 failures I got, on the last line of `AssertLateTextIgnoredAsync`:
```
Assertion failed. Expected sequences to be equal.
Sequences have different lengths (expected: 1, actual: 0).
The same text typed again should take effect
expected: ["Ho"]
actual:   []
```

**Deterministic proof**, from a scratch probe that blocks the thread pool from before the value change until `Ho` is typed again:
- Without the fix, both rows show `pool released: pending=True validated=True`, then `blurred: applied=[]`, then `300 ms later: applied=[Ho]`.
- With the delay ended first, both rows show `blurred: applied=[Ho]`. This also holds when the pool is already blocked before the clock advances.

## Claims of the issue

| Claim | Status |
| --- | --- |
| Row `(False, "wo")` fails intermittently | Confirmed. Row `(True, "")` fails too, and more often in my runs (3 of 5 failures were not the reported row). |
| The test depends on the order of renders | Refuted. It depends on when a thread-pool cancellation finishes. |
| The field can apply a dropped text or keep a wrong state | Not seen. In every failure the assertions on the dropped text, `Value`, `Text` and the input passed. |
| Tests run in parallel with the rest of the project | Not possible inside the project (`[assembly: DoNotParallelize]`). I ran the full project as a second process beside the repeated runs instead. |

## Repeated runs

Each run is a separate process, in scratch copies:
`dotnet test tests/Censio.Server.Tests -c Release --no-build --filter "FullyQualifiedName~GoodsSearchFieldTests"`

| Code | Condition | Output |
| --- | --- | --- |
| Before | alone | `alone completed=40 failed=1` |
| Before | full project running beside it | `base-loaded completed=50 failed=4` |
| With the edits | alone | `fixed-alone completed=50 failed=0` |
| With the edits | full project running beside it | `fixed-loaded completed=50 failed=0` |

- One full project run with the edits passed: `Passed: 2393, Skipped: 1`.
- With exactly these edits, *Format check* reported 0 files to format, the *Analyzer gate* passed with 0 diagnostics in changed files, and `scope-check.py --tier patch` passed.
- The file carries no older diagnostics.
- These runs meet the issue's request, so the pipeline need not repeat the loop if the edits are applied unchanged.

## Exact edits (owner: orchestrator)

File: `/home/user/Censio/tests/Censio.Server.Tests/GoodsSearchFieldTests.cs` (CRLF). The finished file is `/tmp/claude-0/s/614832437745/scratchpad/fixed/tests/Censio.Server.Tests/GoodsSearchFieldTests.cs` and can be copied over.

1. In `GoodsSearchFieldClearIgnoresLateText`, insert the call after the click and delete `applied.Clear();`, which the helper now does:
```csharp
        await field.Find(ClearSelector).ClickAsync(new MouseEventArgs());
        EndDelay(host, applied);
        field.Render(parameters => parameters.Add(search => search.Value, string.Empty));
```
This test has the same setup, so I fix it too. I did not see it fail.

2. In `GoodsSearchFieldDroppedTextIsNotApplied`, insert the call between the drop and the render:
```csharp
        await field.InvokeAsync(empty ? field.Instance.Empty : field.Instance.DropPendingText);
        EndDelay(host, applied);
        field.Render(parameters => parameters.Add(search => search.Value, shown));
```

3. Add this method between `TypeAsync` and `ApplyLateAsync`:
```csharp
    /// <summary>
    /// Ends the delay of the dropped text <c>Ho</c> and forgets the texts applied so far. The text field has no delay running
    /// when it applies a late text; with one, it would cancel it on the thread pool and could then ignore the next blur.
    /// </summary>
    /// <param name="host">The host</param>
    /// <param name="applied">The list that receives the applied texts</param>
    private static void EndDelay(PageTestHost host, List<string> applied)
    {
        ((FakeTimeProvider)host.Context.Services.GetRequiredService<TimeProvider>()).Advance(TimeSpan.FromMilliseconds(300));

        Assert.DoesNotContain("Ho", applied, "The dropped text should not take effect when the delay ends");

        applied.Clear();
    }
```

There is no retry and no real delay; the clock is the existing fake one. The new assertion also checks that a dropped text does not take effect when its delay ends.

## Acceptance criteria

- **AC1:** With the edits, `GoodsSearchFieldDroppedTextIsNotApplied` (both rows) and `GoodsSearchFieldClearIgnoresLateText` have no MudBlazor delay pending when the value changes and the late text is applied. Covers edits 1 to 3. Check: those tests in *Test (project)*, plus the repeated runs above.
- **AC2:** 50 runs alone and 50 beside the full project complete without a failure. Check: the runs above.
- **AC3:** The pull request states the cause, and nothing under `src/` changes. Check: the Reviewer reads the diff and the description.

These are for the review only. The tests keep their existing `TestCategory` ids, which belong to issue #317.

**Gates** (*Gates of a patch*, test code only): *Format check*, *Analyzer gate*, *Test (project)* for `tests/Censio.Server.Tests`.

**Documentation:** none. `docs/areas/web-goods.md` and record 0134 stay true, no test double is added, and the repository has no changelog.

## Options considered

- **Wait for the background validation before typing again:** no public member shows when it has finished, so it needs more reflection or polling.
- **Clear MudBlazor's private pending field by reflection:** one more dependency on MudBlazor's internals.
- **Produce the late text with a real blur:** the cancellation can finish before the drop, so it needs a new test double that holds it open.
- **Change `GoodsSearchField`:** its state is correct, and the flag belongs to MudBlazor.

## Noted, no follow-up issue

From the MudBlazor code, the same race could in principle happen in the live app: a page changes the applied text while a delay is pending, and the user types again before the cancellation finishes. I did not reproduce it there. In the probe the only effect was that leaving the field did not apply the text at once; it was applied when the 300 ms ended. No text was lost and no dropped text was applied, so I propose no issue.

RESULT: DONE
