# Spec: Final security review and Sonar quality gate before 1.0

Source: Issue #46
Status: Draft

## Problem

Operators who run the server image, players who run the Companion and external testers rely on the security
properties that `SECURITY.md` and the area documents state: the ingest token, the bounded readers of the pipe, the
game archives and the Companion's files, the folders the Companion writes, what is never logged, the non-root image,
the routes reachable without login. Each property was reviewed with the change that added it, one change at a time;
the product as a whole has not been reviewed against them in one pass. A gap between two changes (a later log line, a
new file, a new route that an earlier property did not foresee) would ship in 1.0 unnoticed.

The code analysis of `main` (SonarQube Cloud, analysis of `eca41e8`) passes its quality gate, with no vulnerability,
bug or security hotspot to review, but lists 7 open issues: `RH2009` (cognitive complexity) twice in
`src/Censio.Server.Data/HistoryStore.cs`, and `RH2008` (method length) in `src/Censio.Server/CensioTheme.cs`,
`src/Censio.Server.Data/CensioDbContext.cs`, `src/Censio.Companion/DiagnosticsWindow.xaml.cs`,
`src/Censio.Companion/TrayIconImages.cs` and `src/Censio.Companion.Core/PipeConnection.cs`.

## Scenarios

The attack surface is the list *Security areas* of `.squad/project.md`; the issue's six topics are among them. In
each scenario "documented" means what `SECURITY.md` and the area document that the security area links say today.

- S1: Given hostile or broken input to a reader — a pipe frame, a recording line, a game archive or one of its
  entries, the catalog cache, the settings file, `profiles.json`, a live buffer file, a contract message or catalog
  document at the server, an icon, a page address — when the Companion or the server reads it, then the reader
  refuses it with the documented result within the documented bounds, and the process keeps running.
- S2: Given a client of `/ingest`, when it connects without the token, with a wrong one, from a browser, or in a
  flood, then the server refuses it as `docs/areas/ingest.md` and `docs/areas/ingest-token.md` say, and a client
  with the token reaches only what they say it may (store, delete, merge).
- S3: Given any name that reaches the Companion or the server from outside (a profile name, a figure name, an island
  name, a recording, a configured path), when a file is written, pruned, opened or deleted, then it lies in the
  documented folder or file, with the documented owner-only mode where one is documented.
- S4: Given the ingest token (the server's file, the Companion's `serverToken` or `--token-file`), when the server or
  the Companion logs, shows a page or a window, answers a request, writes a buffer file or reports a failure, then
  the token appears in none of them, and external text is logged only as `docs/areas/companion-log.md` allows.
- S5: Given the released server image, when it runs, then it runs as the documented non-root user, holds the runtime
  base and the publish output only (no SDK, sources, tests or repository files), and its bases are pinned by digest.
- S6: Given the packages of every released project and the image bases, when the release is built, then none has a
  known security advisory for which a fixed version exists.
- S7: Given the routes, listeners and outbound connections (the server's routes, local mode's loopback listener,
  the replay's and live sending's WebSocket), when the review compares them with the documentation, then each one
  reachable is documented with who may reach it, and none is reachable beyond that.
- S8: Given the review of every security area, when an area holds as documented, then the working record names the
  evidence for each property (the test that pins it, or the code path that enforces it), and nothing changes in the
  product for it.
- S9: Given a finding (a property that does not hold, or a documented statement that is untrue), then it is fixed in
  this change (E1) or tracked in a linked issue (E2), and `SECURITY.md` and the affected documents state the product
  as it is after the change.
- S10: Given the pull request of this change, when its code analysis finishes, then its quality gate passes with no
  open issue and no security hotspot to review, and the 7 issues `main` lists today are gone from the changed files.

## Errors and edge cases

- E1: A finding is fixed in this change when it lets someone without the token store, change or delete data or keep
  the real Companion out beyond the risks `SECURITY.md` accepts; reads, writes or deletes a file outside the
  documented folders; shows a secret anywhere (S4); lets input crash or hang a process or grow memory or disk past
  a documented bound; or concerns the image (S5) or a dependency with a fixed version (S6).
- E2: Any other finding (hardening, defence in depth, a documentation gap that misleads no one about a risk) may be
  tracked in a linked GitHub issue instead, with its area and a severity, worded without steps to exploit it.
- E3: An exploitable finding (E1) that this change cannot fix is never filed as a public issue (`SECURITY.md`,
  *Reporting a Vulnerability*): it goes to the Product Manager, who decides on a private advisory.
- E4: A finding whose fix would weaken or change a guarantee of `.squad/project.md` or a risk an accepted record
  accepted (pages without login, plain HTTP, local mode's other users) is not changed here: it goes to the Product
  Manager.
- E5: A fix that would break a 0.5.0 installation (its database file, settings file, token file, the image's user or
  data directory) goes to the Product Manager before it is built.
- E6: A dependency with an advisory but no fixed version is tracked (E2) and, where operators must act, named in
  `SECURITY.md` with the mitigation.
- E7: The code analysis of the pull request reports an issue or hotspot this change caused, or one in a file it
  touched: it is fixed in this change; a rule no local analyzer reports is noted in `.squad/stack.md`
  (*Analyzer gate*).
- E8: A Sonar issue in code no unit test covers (`src/Censio.Companion`): the fix changes no behavior and keeps
  the Windows shell's look and texts as they are.

## Non-functional requirements

- N1: No guarantee of `.squad/project.md` is weakened and no accepted risk is widened (E4).
- N2: Compatibility: a 0.5.0 database, settings file, `profiles.json`, token file and image data directory keep
  working without a step by the user (E5).
- N3: The quality gate is the project's in SonarQube Cloud as configured (coverage on new code at least 80 %, no new
  issue of any rating above A, all hotspots reviewed, duplication on new code at most 3 %), and every open issue
  counts, of any severity.
- N4: Findings tracked in issues hold no steps to exploit and no private data (E3).
- N5: `README.md` and `docs/USER_GUIDE.md` keep their form: the full English text first, then the full German text.

## Acceptance criteria

- AC1: The review covers every security area of `.squad/project.md`; for each it lists the documented properties
  checked and, per property, the evidence (a test that pins it or the code path that enforces it) or a finding
  (S1–S8).
- AC2: Every finding of E1 is fixed in this change, each with a unit test that fails on the code before the fix, or
  for a file no unit test reaches (the Dockerfile, a workflow) with a named check that fails before it (S9, E1).
- AC3: Every other finding is a linked GitHub issue with title, area and severity and without steps to exploit it;
  an exploitable finding not fixed is escalated, never filed publicly (S9, E2, E3, E6, N4).
- AC4: The server image runs as user and group 1654, its runtime stage holds only the runtime base and the publish
  output, and both bases are pinned by digest — checked on the Dockerfile and on the built image (S5).
- AC5: No package of a released project (server, Companion and the libraries they ship) has a known advisory with a
  fixed version, direct or transitive, at the review's head (S6, E6).
- AC6: The code analysis of the pull request passes its quality gate with no open issue and no security hotspot to
  review (S10, E7, N3).
- AC7: The 7 issues of `main`'s analysis (Problem) are fixed: the *Analyzer gate* reports no `RH2008` or `RH2009` in
  those files, and the existing tests of that code pass unchanged (S10, E8).
- AC8: `SECURITY.md` (*Deployment Security Considerations*, *Scope*) is true of the code after the change and its
  *Scope* names every security area of `.squad/project.md` (S9).
- AC9: Every fix that changes what an operator or player does or sees is described in `README.md` and
  `docs/USER_GUIDE.md` (English, then German) and in its area document; a review whose fixes change nothing a user
  sees leaves both files unchanged (S9, N5).
- AC10: No guarantee of `.squad/project.md` is weakened and a 0.5.0 installation keeps working without a step by the
  user (N1, N2, E4, E5).

## Out of scope

- New security features or new permanent checks in CI beyond what a finding's fix needs.
- Changing an accepted guarantee or accepted risk (E4): pages without login, plain HTTP, local mode's other users.
- Code signing of the Companion ZIP (record 0027) and the release's publishing steps beyond reviewing them against
  their records.
- A penetration test against a running deployment, and checks on real hardware beyond what a fix needs.

## Open questions

- Is the attack surface only the six topics the issue names? Answered: no — "the attack surface is reviewed once
  more" covers every security area of `.squad/project.md`; the six topics are among them (Scenarios).
- Are the 7 open issues on `main` fixed or documented as accepted? Answered: fixed (AC7); all are small method
  splits, and the *Analyzer gate* reports them anyway in a file the change touches.
- What do `README.md` and the user guide gain when nothing user-visible changes? Answered: nothing; the issue's
  documentation line applies to the fixes that change what users do or see (AC9). `SECURITY.md` is the document
  the review keeps true (AC8).
- Where does the review's result live once the work folder leaves? Answered: the working record posted on the issue
  holds the review table (AC1); fixed findings live in the code, tests and area documents, tracked ones in their
  issues; a decision record only for a finding that touches a guarantee or the architecture
  (`docs/decisions/README.md`).

## Area documents

No new area. Each fix updates the area document of its security area (the links in `.squad/project.md`, *Security
areas*) with the behavior as built — bounds, refusals, what is never logged, file locations and modes. A finding
that only shows a statement untrue changes that statement in its area document and in `SECURITY.md`. `server.md`
(*Docker image*) changes only if the image changes.

## Challenge notes

Devil's Advocate, mode spec: specs/feature-46-final-security-review/spec.md (issue #46)

I checked the spec's factual claims and they hold:
- **Sonar state.** SonarQube Cloud project `networlddev_censio` (key from `.github/workflows/ci.yml:67`), analysis of revision `eca41e8a…` dated 2026-11-29: the quality gate is OK, there are 0 hotspots, and the 7 open issues are exactly the ones the Problem section lists. All 7 are INFO code smells: RH2009 at HistoryStore.cs:1264 and :1313, and RH2008 in CensioTheme.cs:35, CensioDbContext.cs:26, DiagnosticsWindow.xaml.cs:108, TrayIconImages.cs:70 and PipeConnection.cs:305.
- **Analyzer gate.** It reports every severity in changed files (`.squad/tools/analyzer-check.py:2,130-141`). RH2008 and RH2009 are `suggestion` (`.editorconfig:270,272`), so AC7 can be verified locally as written.
- **Dockerfile.** `src/Censio.Server/Dockerfile` pins both `FROM` lines by digest and sets `USER 1654:1654`, which matches AC4's numbers.
- **Docker** is available here (`/usr/bin/docker`), so AC4's built-image check can run.
- **Tests.** `CensioThemeTests` exists; DiagnosticsWindow and TrayIconImages are in `Censio.Companion`, which has no test project, and E8 covers that.
- **Need.** The issue is a real pre-1.0 review, not NO CHANGE. Scope (every security area of `.squad/project.md`) matches "the attack surface is reviewed once more".

Objections:

1. minor: S6 promises that no image base has a known advisory with a fixed version, but no criterion checks that. AC5 covers packages only and AC4 only digest pinning. Why it matters: a stale base digest would pass every AC. Instruction: extend AC5 (or AC4) so both base images are checked for known advisories with a fixed version at the review's head (for example, each digest is the current one for its tag, or an image scan), and record the result in the AC1 review table.

2. minor: AC2 conflicts with E3, E4 and E5. AC2 says "Every finding of E1 is fixed in this change", while E3, E4 and E5 send some E1-class findings to the Product Manager instead. Why it matters: a finding the PM defers would fail AC2 as worded. Instruction: change AC2 to "every E1 finding is fixed in this change, except those escalated under E3, E4 or E5, which the working record lists with the PM's decision".

3. minor: S1–S7 leave several security areas of `.squad/project.md` without a scenario, although AC1 claims to cover every area via "(S1–S8)". The missing areas are:
   - the data-protection key ring;
   - the server database file's owner-only modes;
   - Windows autostart (the Run value);
   - the pipe being opened read-only at identification level;
   - release publishing (`release.yml`, `notify-website.yml`, secrets in environment `release`).

   Why it matters: the reviewer may skip them. Instruction: either add one scenario per missing area, or state in AC1 that the review table has one row per *Security areas* line of `.squad/project.md` (11 lines today) in that order.

4. minor: AC4 says the runtime stage "holds only the runtime base and the publish output", but the Dockerfile's runtime stage also runs `RUN install -d -o 1654 -g 1654 -m 0755 /config`. Why it matters: taken literally, AC4 fails on the current, intended image. Instruction: reword AC4 to "only the runtime base, the publish output and the empty data directory `/config` owned by 1654".
