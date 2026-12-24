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

## Challenge

1. **Minor: record 0141 holds the server's log against option 5 but not against the chosen option 1.** Accepted. Option
   1 now names the warning the server writes per refusal, about two a minute, *Consequences* names it with the accepted
   log volume of `ingest.md`, and option 5 is rejected because its usual cure restarts the Companion anyway. The choice,
   the criteria and the code are unchanged.

## Security review

1. **Non-blocking: the record leaves out the server log lines its option causes.** Fixed now, in the record, with the
   edits above. No issue is filed: the rate stays below the 16 lines per host and minute `ingest.md` accepts, and the
   server is not changed.

## Out of scope / follow-ups

- A token changed back on the server still needs a restart of the Companion (record 0141, option 5).
