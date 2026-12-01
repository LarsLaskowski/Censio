# Plan: Final review of README and user guide

Source: Issue #45
Tier: trivial — documentation only, but with image files (not Markdown), a decision record and a Product Manager dry run, which the `docs` tier cannot carry.
Security areas touched: none
Plan size: a review of both files in two languages with two dry-run setups needs the README layout, the troubleshooting rows and the dry-run statements spelled out.

## Problem / root cause

The README (about 7,800 words per language) is no longer record 0013's quick start: neither 1.0 setup is one path,
its steps spread over four sections; neither file has troubleshooting or an image; many statements say "Not yet tried".

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The README's tray menu list matches the code's order | `TrayMenu.cs:241-282` | confirmed |
| 2 | Buffer: 24 h and 100 MB by default, 1–168 h, 1–10240 MB | `LiveBufferLimits.cs:13-28` | confirmed |
| 3 | Ticks are kept as received for 7 days, then folded hourly | `HistoryStore.cs:310` (`FullResolution`) | confirmed |
| 4 | `main` = `v0.5.0` plus #266, #267, #270 (hardening) and #272 (release text) | `git log v0.5.0..HEAD` | confirmed |
| 5 | #270 changes no user-visible text, so `v0.5.0` stands in for 1.0 in the dry run | to verify: the Dev, `git show d46feba`, step 6 | unverified |
| 6 | `v0.5.0`'s release text lacks *Downloads and upgrading*: the checksum commands wait for `v1.0.0` | #272 after the tag | confirmed |
| 7 | The release text links `USER_GUIDE.md#recreate-and-update` and `#neu-erstellen-und-aktualisieren` | `.github/scripts/release-check.sh:583` | confirmed |
| 8 | Other files link `README.md#getting-censio`, `#censio-beziehen`, `#configuration`, `#konfiguration`, `#censio-deutsch` and guide anchors | `grep -r` | confirmed |
| 9 | EN and DE share their heading structure; fenced blocks differ only in translated `<…>` placeholders | scratch script | confirmed |
| 10 | The DE *Sprache* section has an English–German text table the EN *Language* section lacks | `USER_GUIDE.md:968-1032` vs `286-288` | confirmed |
| 11 | Neither file has a troubleshooting section or an image | `grep -i troubleshoot`, `*.png` search | confirmed |
| 12 | The *Status* version bump is a separate release-preparation PR | #237, #265 | confirmed |
| 13 | `docs/` is outside the Docker build context | `.dockerignore` | confirmed |
| 14 | Setup 1 as AC1 says | to verify: dry run, Product Manager | unverified |
| 15 | SmartScreen's dialog texts and the file properties' *Unblock* label on an English Windows | to verify: dry run, Product Manager | unverified |
| 16 | `docker pull`/`run` of `networlddev/censio:0.5.0`, `/health`, the token command, and `curl` in Windows PowerShell 5.1 | to verify: dry run, Product Manager | unverified |
| 17 | Setup 2 as AC2 says | to verify: dry run, Product Manager | unverified |
| 18 | `/pipe` in Steam's *Launch Options* reaches the game | to verify: dry run with a Steam copy, else it stays "Not yet tried" | unverified |

## Acceptance criteria

- AC1: Following only the README, a fresh installation of setup 1 (Windows 11 x64 without .NET, no
  `%LOCALAPPDATA%\Censio`, release `v0.5.0`) ends with the pages showing the live game with region and good names.
- AC2: Following only the README, a fresh installation of setup 2 (new volume, `networlddev/censio:0.5.0`, the
  Companion in forward mode from the settings window) ends with the server's pages showing the live game with names
  and icons.
- AC3: The README has *Approach*'s layout, every configuration key `.squad/project.md` lists, and an English part
  of at most 4,500 words.
- AC4: Every value, text, path, menu entry and limit in both files matches the area documents and the code.
- AC5: English and German agree in content: same headings in order, fenced blocks equal but for translated `<…>`
  placeholders, every paragraph and row with its counterpart; the DE *Sprache* table is the one deliberate difference.
- AC6: Every relative link and anchor in both files resolves, and the anchors of facts 7 and 8 are unchanged.
- AC7: The screenshots of *Approach* are in `docs/images/`, shown in both parts with alt text in the part's
  language and a caption naming `v0.5.0`, each at most 400 KB, and pass record 0121's privacy check.
- AC8: Each "Not yet tried" statement the dry run covered states its result; the others are unchanged; every
  statement removed from the README stands in the guide in both languages.
- AC9: The guide has a *Troubleshooting* section (DE *Fehlerbehebung*) as *Approach* says.

## Verification without tests

Steps 4, 5 and the *Coverage gate* are not applicable: no production or test code changes.

- AC1: manual: the Product Manager, dry run of setup 1 on the stamped head's README with the `v0.5.0` ZIP.
- AC2: manual: the Product Manager, dry run of setup 2 on the stamped head's README with the `v0.5.0` image.
- AC3: check: the Reviewer against *Approach*; the word count splits the README at `# Censio (Deutsch)`.
- AC4: check: the Dev against the area documents; `figure-check.py`; the Reviewer samples the tables against the code.
- AC5: check: the Reviewer, by fact 9's comparison and side-by-side reading.
- AC6: check: the Reviewer resolves every link and anchor by GitHub's heading slugs.
- AC7: check: the Reviewer opens each image, checks size and PNG text chunks, and applies record 0121's check.
- AC8: check: the Dev's report lists each removed README paragraph with its guide section and each changed "Not yet
  tried" with its result; the Reviewer checks the list.
- AC9: check: the Reviewer.

## Approach

**README layout** (the German part mirrors it, keeping `#censio-beziehen` and `#konfiguration`), `##` unless stated:

1. `# Censio`: the intro, the language link, the screenshot of a good's charts.
2. *Status*: the facts of `v0.5.0` as now, the "New in" paragraphs folded into one list of one sentence per feature
   with its guide link; *cannot do* kept; no 1.0 version bump (fact 12).
3. *Getting Censio*: releases with the SHA-256 and digest checks, no edge builds, source; supported systems; the
   SmartScreen note with *Unblock*.
4. *Choose a setup*: a table — setup, what you need, where the data lives.
5. *Setup 1: Windows, local mode* — numbered: download, extract, start, the tray icon with the menu list,
   `Settings…`, `Local`, `Save`, `/pipe`, game, `Open Censio`; the accepted risk; the tray-menu screenshot.
6. *Setup 2: Docker server and Companion in forward mode* — numbered: pull, run (loopback variant), `/health`, the
   token, setup 1's steps 1–4, `Settings…`, `Forward`, address, token, `Save`, `/pipe`, game, `http://<host>:8080/`;
   the `ws://` and token warnings; updating as one linked sentence; the settings-window screenshot.
7. *Adding `/pipe`*: Ubisoft Connect and Steam, the next-start rule.
8. *Troubleshooting*: table *Symptom | Cause | What to do*, in this order: tooltip stays `Waiting for game`;
   `Game: not found`; `Server: port <port> in use`; `Server: failed`; `Server: settings invalid`; `Server: token
   refused`; `Server: does not support contract version 3`; `Server: unreachable, retrying`; pages show `No data
   yet.`; `Region <number>` and `Good <number>` without icons; "port is already allocated"; the container name in
   use; `Delete history` refused; then one line linking the guide's *Troubleshooting*.
9. *Buffer and history retention*: the Companion's buffer (limits of fact 2, oldest dropped, gaps never zeros,
   `%LOCALAPPDATA%\Censio\Buffer`) and the server's retention (fact 3, hourly sums kept, the file never shrinks).
10. *Configuration*: both tables as now, checked; the `Game: …` texts as a list.
11. *Build from source* (server and Companion commands), *User guide* (with recording, replay, profiles, start with
    Windows and the anonymiser as links), *Licence*.

**Guide:** keep its structure. Add `## Troubleshooting` / `## Fehlerbehebung` before *Reporting problems*: one line
per existing table or list (tooltip states, `Server:` lines, `Game:` texts, replay errors, server start failures)
linking it, plus the Docker rows of the README table — no copy of the README table. Place the island-goods and
settings-window screenshots in *Web interface* and *Settings window*. One sentence in EN *Language* points to the
German text table.

**Screenshots** (record 0121), PNG, English UI, light theme, cropped: `docs/images/web-good-charts.png`, `web-island-goods.png`,
`companion-tray-menu.png` (local mode), `companion-settings-window.png` (`Forward`, `ws://nas:8080/ingest`). The
orchestrator asks the Product Manager for them after step 2, with the dry-run questions (Steam copy, English Windows,
Docker host); the Dev copies them in.

**Dry run** (`7 Manual test`, stamped head, before step 8): the Product Manager follows only the README for both
setups and reports each differing step, which goes to the Lead (mode `decide`).

Early draft PR: no

## Options considered

- Tier `docs`: lost — images, a record and a dry run need a plan.
- Only correcting the README's layout: lost — fails record 0013 and "only the README".
- Screenshots: record 0121.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| — | `README.md`, `docs/USER_GUIDE.md`, `docs/images/*.png` | documentation |

## Signatures (for the Dev's skeleton)

None: no code changes.

## Test files

None. Existing test call sites: none. Files no unit test can cover: none (no code).

## Areas

None. A document contradicting code that matches its area document is fixed; otherwise the Dev reports it (bug issue).

## Documentation updates

- `README.md` — Dev: as *Approach*, both languages.
- `docs/USER_GUIDE.md` — Dev: Troubleshooting, screenshots, the *Language* pointer, corrections under AC4/AC5/AC8,
  text moved from the README, both languages.
- `docs/images/` — Dev: the four PNGs as supplied.
- `docs/ARCHITECTURE.md`, area documents, `.squad/project.md`: none.

## Architecture check

No guarantee changes; the tables `.squad/project.md` names and the release text's anchors stay.

## Security considerations

- [ ] No limits: no parsed input changes.
- [ ] No exception reaches a user: no code changes.

The README keeps every security warning (token, `ws://`, local mode's risk, `AllowedHosts`) in at least one sentence.

## Decision records

- `docs/decisions/0121-screenshots-of-one-release-taken-by-the-product-manager.md` (Proposed)

## Out of scope / follow-ups

- The bump of *Status* to `v1.0.0`, the SHA-256 and digest checks against a real release text (fact 6): the
  release-preparation pull request.
- A German screenshot set; a restructure of the guide beyond *Troubleshooting*.
