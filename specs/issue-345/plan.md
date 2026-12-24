# Plan: Live sending resumes after the server is updated

Source: Issue #345
Tier: standard — the reconnect behavior changes; no security control is created, changed or removed (the server's host block and its token check stay as they are)
Security areas touched: Outbound calls (`LiveSender.ForServer`: the hello with the token is repeated after a version refusal)

## Problem / root cause

`LiveSender.RetryAsync` (`src/Censio.Companion.Core/LiveSender.cs`, line 947) handles `VersionNotSupported` together
with `TokenRefused`: status `Stopped`, one log line, `return`. The run ends, so nothing ever tries again. Record 0104
decided this and overlooked that an update of the server cures the refusal.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | A version refusal ends the run | `RetryAsync`, line 947; `LiveSenderRunStopsOnUnsupportedVersion` asserts it | confirmed |
| 2 | Only `unsupportedVersion` yields `VersionNotSupported` | `IngestClient.HandleHelloReply`: the other two values of `ContractHelloRefusal` have their own kinds | confirmed |
| 3 | A refusal by an older server is read as such | `ReplaySenderVersionThreeServerReportsVersionNotSupported` (same `IngestClient`) | confirmed |
| 4 | The server counts the refusal as a failed hello, before it checks the token; 10 in 60 seconds block the host | `IngestSession` (`RecordFailedHello` before `RefuseHelloAsync`, ahead of `DecideHelloAsync`); `docs/areas/ingest.md`, *Limits per host* | confirmed |
| 5 | The buffer keeps taking messages whatever the state, and an accepted hello sends them | `Enqueue` checks only `_isDisposed`; `AttemptAsync` runs `SendLoopAsync` after every accepted hello | confirmed |
| 6 | Only `TrayMenu.FormatLiveSend` reads `LiveSendState` outside the sender | search of `src`; `App.xaml.cs` only triggers a menu update on `StatusChanged` | confirmed |
| 7 | With `Retrying`, today's menu would read `Server: not connected` for this problem | default arm of the `Retrying` switch in `FormatLiveSend` | confirmed |
| 8 | Record 0104 is released | `git tag --contains` its adding commit: v0.5.0 and later | confirmed |
| 9 | The six code and test files to edit carry no analyzer diagnostic today | *Analyzer gate* in a scratch worktree with each file touched: 0 diagnostics | confirmed |

## Acceptance criteria

- AC1: After `helloRefused` `unsupportedVersion` the run goes on: the status is `Retrying` with `VersionNotSupported`,
  and the next attempt follows 30 seconds later, after the first refusal and after each further one.
- AC2: When a later hello is accepted, the status is `Connected` and the messages taken during the refusals are sent
  oldest first, none dropped.
- AC3: A version refusal neither uses nor advances the growing delays: after one unreachable attempt (1 second) a
  version refusal waits 30 seconds, and an unreachable attempt after it waits 2 seconds.
- AC4: The log reads `Live sending failed: server does not support contract version 4; retrying` (Warning) once for
  refusals in a row, and no `not retried` line.
- AC5: The menu line for this status is `Server: does not support contract version 4, retrying`, in German `Server:
  unterstützt Vertragsversion 4 nicht, neuer Versuch`, each followed by the profile as today.
- AC6: `tokenRefused` stays final: `Stopped`, `Server: token refused`, `Live sending refused by the server: token
  refused; not retried`, no further attempt.

## Tests per criterion

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | `LiveSenderRunRetriesUnsupportedVersionEveryThirtySeconds` (three refusals; replaces `LiveSenderRunStopsOnUnsupportedVersion`) | `tests/Censio.Companion.Core.Tests/LiveSenderTests.cs` |
| AC2 | `LiveSenderRunAfterUnsupportedVersionSendsBufferedMessagesInOrder` | `tests/Censio.Companion.Core.Tests/LiveSenderTests.cs` |
| AC3 | `LiveSenderRunUnsupportedVersionKeepsGrowingDelays` | `tests/Censio.Companion.Core.Tests/LiveSenderTests.cs` |
| AC4 | `LiveSenderRunLogsUnsupportedVersionOnce` | `tests/Censio.Companion.Core.Tests/LiveSenderTests.cs` |
| AC5 | `TrayMenuFormatLiveSendFormatsEveryState`, `TrayMenuCreateServerLineEndsWithProfile` (rows changed to `Retrying` and the new texts) | `tests/Censio.Companion.Core.Tests/TrayMenuTests.cs` |
| AC6 | `LiveSenderRunStopsOnTokenRefused` (exists, passes before and after; gets the category `AC6` if it lacks it) | `tests/Censio.Companion.Core.Tests/LiveSenderTests.cs` |

Test timing: each hello creates a timer of 30 seconds of its own (`IngestClient.ReplyTimeout`), so after the n-th
refusal with no other 30-second timer before it, the retry's timer is occurrence 2n of 30 seconds
(`AdvanceRetryAsync`). Waiting for occurrence 1 would advance the clock too early. AC1 also asserts that
`timeProvider.Delays` holds no 1-second timer: that rejects the growing delays.

## Approach

- `RetryAsync`: the final branch keeps `TokenRefused` only. `VersionNotSupported` takes the common path (`Retrying`,
  `LiveSendFailed` when the reason changed). The three lines that pick the delay and count the attempt move to a private
  static helper that takes the problem and `ref int attempts`: for `VersionNotSupported` it returns `VersionRetryDelay`
  and leaves the count, otherwise it returns today's delay and raises the count. This keeps the method shorter than
  today and its cognitive complexity within the limit.
- `TrayMenu.FormatLiveSend`: the `VersionNotSupported` arm moves from the `Stopped` to the `Retrying` switch.
- `CompanionTexts`: the property is renamed like the other `…Retrying` texts and gets the texts of AC5; its XML comment
  says "retries because", not "stopped because".
- The XML comment of `RetryAsync` names the fixed pace. `CompanionLog`, `LiveSendState`, the replay (`ReplaySender`, a
  refusal ends it) and the server stay unchanged. Local mode shares the code; its server is of the same release.
- A profile switch during the wait does not shorten it, as with every other retry.

Early draft PR: no

## Options considered

Weighed in record 0141: growing delays (the block comes within reach of two Companions behind one address), a pace of a
minute or more (slower recovery without need), keeping the refusal final with a hint (the issue's defect stays) and
retrying a refused token too (its usual cure restarts the Companion). For the menu line: keeping the text without
`, retrying` saves edits, but it would then look as final as `Server: token refused`, while every other retried state
says so.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| `Censio.Companion.Core` | `LiveSender` | retry after a version refusal, `VersionRetryDelay` |
| `Censio.Companion.Core` | `TrayMenu`, `CompanionTexts` | the retried state and its texts |

## Signatures (for the Dev's skeleton)

- `LiveSender`: `public static TimeSpan VersionRetryDelay { get; }` (30 seconds, set for real in the skeleton)
- `CompanionTexts`: `public required string LiveSendVersionNotSupportedRetrying { get; init; }` (in the skeleton with today's two texts, used by `TrayMenu` in the unchanged `Stopped` arm)

Deleted: `LiveSendVersionNotSupported` of `CompanionTexts`, replaced by the renamed property.

## Test files

`LiveSenderTests.cs` and `TrayMenuTests.cs` as above. The Tester also adapts:

- `LiveSenderTests`: `_versionRefusedLines` to the line of AC4.
- `TrayMenuTests`: the three rows `Stopped` with `VersionNotSupported`, and the summary "five retryable failures, the two
  final refusals" of `TrayMenuFormatLiveSendFormatsEveryState` (now six and one).
- `CompanionTextsTests`: the entry `Stopped` with `VersionNotSupported` of `_liveSends` becomes `Retrying`.

No test calls the renamed property. Files no unit test can cover: none.

## Areas

- `docs/areas/live-sending.md` (+70 words): the retry after a version refusal.
- `docs/areas/companion-texts.md` (+3 words): the pair of texts.
- `docs/areas/README.md`: the index row of live-sending, "final refusals" becomes "the final token refusal".

`live-buffer.md` and `companion-log.md` were read and stay true: the token refusal is still final and still logged.

## Documentation updates

All by the Dev:

- `docs/areas/live-sending.md`: *Scope* ("the final refusals"); *Reconnect*: the fixed 30 seconds after a version
  refusal and that it leaves the growing delays alone, the table row (new line, retried every 30 seconds), the paragraph
  on the two final refusals (token only, with its reason; the pace stays below the host block); *Log*: the "not retried"
  row names `tokenRefused` only; *Limits and errors*: the line for release 0.3.0 gets the new text; *Related decisions*:
  record 0141.
- `docs/areas/companion-texts.md`: the row of the *Server* lines (not the replay's reason, which has no suffix).
- `docs/areas/README.md`: as above.
- `docs/ARCHITECTURE.md`: the live-sending paragraph: "a refused token or contract version is not retried" becomes a
  refused token is final, a refused contract version is retried every 30 seconds, with a link to record 0141.
- `README.md`: the troubleshooting row, English and German: the new line, and that the Companion connects by itself
  once the server is updated.
- `docs/USER_GUIDE.md`, English and German: the bullet on updating the Companion (the new line, and that the Companion
  resumes by itself after the server's update); the menu-line table (drop `(not retried)` / `(kein neuer Versuch)`, the
  new line, nothing to restart); the sentence on the retry delays (30 seconds from the start after a version refusal);
  the table of English and German texts. The replay's reasons stay.

## Architecture check

No guarantee of `.squad/project.md` changes. Buffering and order (record 0031) are kept and now also reach an updated
server without a restart. The token is still presented only to `serverAddress`.

## Security considerations

- The hello with the token now goes out every 30 seconds to a server that refuses the version. `live-sending.md`
  (*Accepted risks*) already accepts the token over `ws://` "at every start and every retry"; no new destination, no
  new data.
- At most 3 failed hellos fall into 60 seconds from version refusals alone, and with the growing delays in between
  the block of 10 stays out of reach.
- [x] Every byte or length limit on parsed input says whether it applies before or after decoding — no limits.
- [x] Every exception that can reach a user-visible failure reason or message is listed — none.

## Decision records

- `docs/decisions/0141-refused-contract-version-retried-every-30-seconds.md` (Proposed), amends the released record 0104

## Out of scope / follow-ups

- A token changed back on the server still needs a restart of the Companion (record 0141, option 5).

## Challenge notes

Mode: plan, issue #345, plan commit b10d9eb. The plan holds up: no major objection, one minor one on the wording of the decision record.

**What I checked myself**
- **Root cause:** `/home/user/Censio/src/Censio.Companion.Core/LiveSender.cs:947-955` ends the run for both refusals.
- **Facts 2 to 6 and 8:**
  - Fact 2: `IngestClient.HandleHelloReply` maps only the remaining enum value to `VersionNotSupported`.
  - Fact 3: a test for the version 3 server reply exists (`ReplaySenderTests.cs:271`).
  - Fact 4: `IngestSession.cs:370` counts the failed hello before the token check.
  - Fact 5: `AttemptAsync` runs `SendLoopAsync` after every accepted hello. I did not open the body of `Enqueue`.
  - Fact 6: in `src`, outside `LiveSender`, only `TrayMenu.FormatLiveSend` formats this state.
  - Fact 8: record 0104 is in v0.5.0.
- **Host block:** a fixed 30 seconds gives at most 3 failed hellos in 60 seconds, against the block at 10. The "about six in the first minute" for growing delays (record 0141, option 2) is also right (0, 1, 3, 7, 15, 31 s).
- **Test timing:** the hello creates exactly one 30-second timer (`IngestClient.cs:473`). An unreachable attempt returns before it. So "occurrence 2n" holds for AC1, and occurrence 2 for the version refusal in AC3.
- **`ref int attempts`:** a synchronous helper called from the async method is legal, and private `ref` helpers already exist (`CompanionCommandLine.cs:181`).
- **Documentation:** a search of README, user guide, ARCHITECTURE and the area documents found no live-sending passage the plan misses. `live-buffer.md:81-85` and `companion-log.md` stay true.
- **Scope and tier:** `standard` fits, because no security control changes. Leaving `tokenRefused` final matches the issue.

I did not re-run the *Analyzer gate* baseline (fact 9).

**Objections**

1. **minor: record 0141 uses the server's log against option 5 but not against the chosen option 1, which has the same cost.**
   - **Evidence:** option 5 is rejected partly because "a wrong token would fill the server's log with refusals". A version refusal also writes one server `Warning` per hello (`/home/user/Censio/src/Censio.Server/IngestSession.cs:308`, `Companion refused: unsupported contract version {Version}.`; `docs/areas/ingest.md`, *The hello*, step 2). At 30 seconds that is about 2,880 lines a day for as long as the versions differ.
   - **Why minor:** the rate is far below the 16 lines per host and minute that `ingest.md` already accepts (*Limits per host*, *Accepted risks*, *Log volume*). The decision stands and no code or criterion changes.
   - **Instruction (Lead, `/home/user/Censio/docs/decisions/0141-refused-contract-version-retried-every-30-seconds.md`):**
     - In *Consequences*, replace "A Companion newer than its server keeps asking for as long as it runs; the menu line says that it retries." with "A Companion newer than its server keeps asking for as long as it runs; the menu line says that it retries, and the server logs one refusal every 30 seconds, within the log volume `ingest.md` accepts."
     - In option 5, replace "the usual cure is a changed setting, which restarts the Companion, and a wrong token would fill the server's log with refusals." with "the usual cure is a changed setting, which restarts the Companion, so retrying would only add refusals to the server's log."

## Security notes

Security plan review of issue #345, plan commit b10d9eb5582436bc21ec01a98a7b3940b72a1c45. I reviewed by reading only and ran no tests or probes. The plan is sound: no blocking findings, one non-blocking.

### What I checked

- **Tier `standard` is right.** The plan changes when the Companion reconnects. It changes no security control:
  - The server's token check, host block and pending-hello limit (`IngestSession`, `IngestAdmission`, `IngestHosts`) stay unchanged.
  - `tokenRefused` stays final (AC6).
- **Security areas touched is complete.** "Outbound calls" is the only area the behavior change touches. The new log line uses the existing `LiveSendFailed` with a fixed reason text, so no external data, address or token reaches the log. The menu texts are constants.
- **Token exposure.**
  - The destination stays `_target.Address` and the hello is the same.
  - `SECURITY.md` and `docs/areas/live-sending.md` (*Accepted risks*) already accept the token over `ws://` "at every start and every retry, unattended", and both sentences stay true.
  - A host posing as the server could already get the token repeatedly by answering with an invalid reply or closing the connection. A version refusal gives it nothing new.
- **Host block.**
  - `IngestHosts.RecordFailedHello` drops entries once `now - time >= 60 s` and blocks at 10. A 30-second pace therefore leaves 2 failed hellos in the window, so the plan's "at most 3" is conservative.
  - An unsupported version is counted before the token check (`IngestSession.cs`, lines 367-374), as fact 4 says.
  - Five or more outdated Companions behind one address could still reach 10. `docs/areas/ingest.md` (*Hosts that look alike*) already accepts that clients behind one address share a block.
- **No fast retry path.**
  - `TryContinueSwitchAsync` repeats without a delay step only for a profile switch or `CompanionConnected`, so a version refusal always reaches the 30-second wait.
  - A refused attempt returns `Duration` zero, so it does not reset the growing delays.
- **Resource bounds.** The buffer keeps its existing limits during the refusals. The Companion's log is de-duplicated by `lastLogged`.
- **Client mapping.** `IngestClient.HandleHelloReply` gives `TokenRefused` and `CompanionConnected` their own kinds, so a token refusal cannot slip into the retried path.

### Findings

**1. [NON-BLOCKING, verbatim] The record leaves out the server log lines that its chosen option causes.** File: `docs/decisions/0141-refused-contract-version-retried-every-30-seconds.md`, *Options considered*, option 1.

- **Defect:** Option 5 is rejected partly because a wrong token "would fill the server's log with refusals". The chosen option has the same effect, and the record does not say so.
- **Evidence:** `IngestSession.cs` calls `LogUnsupportedVersion` (Warning, `Companion refused: unsupported contract version {Version}.`) on every such hello. That is about two lines a minute, or about 2,900 a day, for as long as the server stays outdated. `docs/areas/ingest.md` (*Log volume*) says Docker's default log driver does not rotate.
- **Why it does not block:** The rate is far below the accepted 16 lines per host and minute. A second Companion refused with `companionConnected` already logs at this pace.
- **Smallest fix:** replace option 1 with:

```
1. **Retry a version refusal at a fixed pace of 30 seconds** (chosen) — an updated server is found within about 30
   seconds, with two or three failed hellos a minute, also when the refusals go on for days. Against: the hello, with
   the token, goes to a server that refuses it, as it does at every other retry, and each refusal writes one line to
   the server's log, about two a minute until the server is updated.
```

Recommendation: fix now
