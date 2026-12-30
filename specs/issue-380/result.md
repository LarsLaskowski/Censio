# Lead result: issue #380

**Tier:** `docs`. The change edits only `.squad/stack.md` and `docs/UNIT_TESTS.md`. Both are on the `docs` list, and `.squad/stack.md` counts as documentation because no command and no security area changes. It is a squad-maintenance PR for lessons the squad raised, and both files are seeded, so they are fixed here. No `plan.md`, decision record or area document is needed.
**Security areas touched:** none

## Verified claims

1. **CA1065 on a throwing getter: true.**
   - `.editorconfig` line 202 sets CA1065 to `warning`, and `TreatWarningsAsErrors` makes it an error.
   - I built a scratch project with SDK `net11.0`, `latest-recommended` and the same severity. A property getter (expression or block body) and an indexer getter with `throw new NotImplementedException()` each raise CA1065. A setter and an ordinary method do not.
   - `Dispose` and `ToString` raise it too. The *Skeleton* section already gives such a member an empty body, so the new entry must cover getters only. Otherwise the two paragraphs contradict each other.
   - The #355 working record confirms the case: "CA1065 added to two skeleton pragmas".
   - The list of allowed ids exists only in `.squad/stack.md`. My searches for CA1065, CS0067 and S3264 under `.squad`, `.claude` and `docs` found no tool, hook or agent file that repeats it.
2. **`ServerState.Notify` uses the thread pool: true.**
   - `Notify` starts `Task.Run(() => Tell(handler, arguments))` per follower and does not await it. `DataPageBase.OnStateChanged` only then queues its work with `InvokeAsync`. An empty `InvokeAsync` after a store can therefore run before the page's work is queued.
   - `docs/areas/server-state.md` already states the product behavior, so it needs no change.
   - Tests already wait the proposed way: `GoodTrendTests` and `MainLayoutTests` on `RenderCount`, `RegionBalanceTests` and others with `FakeProfileStateSource.WaitForReadAsync`.
   - `WaitForReadAsync` takes one started read per call from a semaphore, the page's first read included. The rule has to say so, or a test could take the first read for the reaction.

## Exact edits (owner: orchestrator; both files are CRLF, keep the line endings)

**Edit 1: `.squad/stack.md`, *Skeleton***

Replace

```
CS0067 and S3264 (an event never raised yet), CS0649 (a field never assigned yet) and RH2003
(`NotImplementedException`). Wrap exactly the members that raise one in `#pragma warning disable <the ids the
```

with

```
CS0067 and S3264 (an event never raised yet), CS0649 (a field never assigned yet), CA1065 (a property or indexer
getter that throws; no other member) and RH2003
(`NotImplementedException`). Wrap exactly the members that raise one in `#pragma warning disable <the ids the
```

and replace

```
A member that must not throw (`Dispose`, a finalizer: CA1065 rejects the throw) has an empty body as its skeleton; the Dev
```

with

```
A member other than a getter that must not throw (`Dispose`, a finalizer: CA1065 rejects the throw) has an empty body as its skeleton; the Dev
```

**Edit 2: `docs/UNIT_TESTS.md`, *Where tests live***

Insert directly after the `PageTestHost` bullet (it ends with the line `  trust.`) and before the `CENSIO_FIXTURE_DENY_LIST` bullet:

```
- `ServerState` tells its followers of a change on the thread pool (`ServerState.Notify`), so an empty `InvokeAsync`
  after a store does not prove that a page took the notice. Wait for the page's own reaction, at most
  `PageTestHost.WaitBound`: a new render (`WaitForStateAsync` on a `RenderCount` taken before the store, once the page
  has settled) or a further read (`FakeProfileStateSource.WaitForReadAsync`, which also counts the page's first read).
```

This is outside *Test doubles*, so `TEST_DOUBLES_MAX_GROWTH` does not apply.

## Acceptance criteria

- **AC1:** The allowed pragma ids in *Skeleton* of `.squad/stack.md` include CA1065, limited to property and indexer getters. Check: the Reviewer reads the diff.
- **AC2:** The *Skeleton* section does not contradict itself: `Dispose` and a finalizer keep the empty body, and a getter throws under the pragma. Check: the Reviewer reads the section.
- **AC3:** `docs/UNIT_TESTS.md` says why an empty `InvokeAsync` after a store proves nothing and names the two reactions to wait for. Every member it names exists. Check: the Reviewer compares it with `ServerState.Notify`, `PageTestHost.WaitBound` and `FakeProfileStateSource.WaitForReadAsync`.
- **AC4:** `scope-check.py --tier docs`, *Format check* and `config-check.py` pass. Check: the orchestrator runs them. `config-check.py` passed on the unedited head.

## Documentation updates

Only the two edits above. No changelog or user guide entry, because nothing changes for users.

## Options considered

- **Where the test rule goes:** *Structure* lost because it holds rules that apply to every test. The new rule needs `PageTestHost` and `ServerState`, which the project block of *Where tests live* already describes.
- **CA1065 without a restriction:** this is the issue's literal wording. It lost because it would allow a throwing `Dispose`, which the same section forbids.

## Related observation (not part of this change)

`DataStatusTests.DataStatusProfileNoticeDoesNotRender` stores a profile, sends a Companion notice and asserts exactly one new render. Notices have no order across changes (`docs/areas/server-state.md`), so a render wrongly caused by the profile notice could arrive after the assertion and go unnoticed. The test can miss a regression, but correct code does not make it fail. I propose no follow-up issue.

RESULT: DONE
