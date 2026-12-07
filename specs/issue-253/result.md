## What #253 and #278 ask for
Both issues have the `OWNER` author association. They ask for the same edit: rewrite the *Outbound calls* entry under *Security areas* in `/home/user/Censio/.squad/project.md` (line 28) as a pointer, so that `python3 .squad/tools/config-check.py` stops warning. Today it warns with 51 prose words against `PROJECT_ENTRY_MAX_PROSE` 50. The two issues name different links: #253 names replay-sending, live-sending and game-installation; #278 adds game-catalog. The current entry already carries all four links, so one edit closes both.

**Grouping confirmed:** one shared run, because both issues change the same line and the same edit settles both.

## Tier
**Tier:** `patch/security`. *Tiers* in `.squad/routing.md` says an edit to *Security areas* in `.squad/project.md` is `patch/security` when it fits that tier's budget. This one fits: 1 changed line out of `PATCH_MAX_LINES` 30, with no logic, dependency or permission change.

**Security areas touched:** `.squad/project.md` (*Security areas*, *Outbound calls*). The edit only takes out prose. It keeps every type, flag, endpoint, link and section pointer, and it keeps the rule "any other call to a server is a new security area". So the area is not removed or narrowed, which would have made the tier `security`.

## Verified facts
- **Current word count (verified):** the entry has 51 prose words. I counted with `prose_words()` from `config-check.py`, and `config-check.py` reports the same warning. That warning is the script's only finding.
- **Count after the edit (verified):** the replacement line below has 38 prose words, counted with the same function.
- **Linked sections exist (verified):** *Folders from outside* is at line 46 of `docs/areas/game-installation.md`, and *Limits and errors* is at line 163 of `docs/areas/game-catalog.md`.
- **Behavior is in the area documents (verified):** live-sending.md and replay-sending.md mention `serverAddress` or `127.0.0.1`. game-installation.md, game-catalog.md and replay-sending.md describe the UNC/SMB reads.

## Exact edit (owner: orchestrator)
In `.squad/project.md`, replace the whole line that starts with `- Outbound calls:` with this line, keeping the file's CRLF line ending:

```
- Outbound calls: the replay's WebSocket (`ReplaySender`, `IngestClient`, `ClientWebSocketConnector`, `--server`, `ReplayTokenFile`), live sending (`LiveSender.ForServer`, `ForwardServerSetting`, `serverAddress`, `serverToken`) and local mode's calls to `127.0.0.1` (`ReplaySender.ForLocalServer`, `LiveSender.ForLocalServer`); any other call to a server is a new security area. UNC paths (`--replay`, `--token-file`, the installation folder, `SettingsWindowSession`, `CompanionSettingsValidator`) are read over SMB (`GameInstallation`, `GameArchiveStateReader`, `GameCatalogReader.Load`, `GameIconReader.Load`) — [replay-sending](../docs/areas/replay-sending.md), [live-sending](../docs/areas/live-sending.md), [game-installation](../docs/areas/game-installation.md), *Folders from outside*, [game-catalog](../docs/areas/game-catalog.md), *Limits and errors*.
```

**Size:** +0 words of growth (about 13 fewer prose words), well within `PROJECT_MAX_GROWTH`. No area document, decision record or changelog changes. This is squad-facing documentation, not a user-visible change.

## Acceptance criteria and the check that covers each
- **AC1:** `python3 .squad/tools/config-check.py` reports no warning for `.squad/project.md` (*Outbound calls*). Check: run it, and also `config-check.py --project` right after the edit.
- **AC2:** the entry names the same set as before, so the area is not narrowed. The set is:
  - Types: `ReplaySender`, `IngestClient`, `ClientWebSocketConnector`, `ReplayTokenFile`, `LiveSender.ForServer`, `ForwardServerSetting`, `ReplaySender.ForLocalServer`, `LiveSender.ForLocalServer`, `SettingsWindowSession`, `CompanionSettingsValidator`, `GameInstallation`, `GameArchiveStateReader`, `GameCatalogReader.Load`, `GameIconReader.Load`.
  - Flags, settings and address: `--server`, `--replay`, `--token-file`, `serverAddress`, `serverToken`, `127.0.0.1`.
  - The four area links and both section pointers.
  - The "any other call to a server is a new security area" rule.

  Check: Security's diff review (mode `diff`) compares the old and new line.
- **AC3:** the diff is limited to that one line outside `specs/`. Check: `scope-check.py --tier patch`, then *Format check* (the documentation-only row of *Gates of a patch*).

No test launch: no production code changes. No plan challenge, Security plan review or step 9 (*Tiers*, `patch` row). The review round is `squad-security`, mode `diff`.

Files: `/home/user/Censio/.squad/project.md` (edit target), `/home/user/Censio/specs/issue-253/` (work folder; `result.md` is written from this result).

RESULT: DONE
