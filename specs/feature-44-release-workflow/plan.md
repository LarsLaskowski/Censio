# Plan: Finalise the release workflow and release notes

Source: Issue #44 | [spec.md](spec.md)
Tier: security — adds a job with `contents: write` to the release workflow and changes what the jobs that hold write
credentials read and write (trust of the release, `.squad/routing.md`, *Tiers*).
Security areas touched: Release publishing (`.squad/project.md`); CI workflow `.github/workflows/release.yml` and its
script `.github/scripts/release-check.sh`

## Problem / root cause

See [spec.md](spec.md), *Problem*.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | The workflow never writes the release text; `promote` only runs `gh release edit --prerelease=false --latest` | `.github/workflows/release.yml`, last step | confirmed |
| 2 | `image-publish` outputs the pushed manifest digest after `form digest`; `promote` receives it as `DIGEST` | `release.yml` jobs `image-publish` (step `push`) and `promote` | confirmed |
| 3 | GitHub records `assets[].digest` (`sha256:<hex>`) for a release asset | `gh api repos/LarsLaskowski/Censio/releases/tags/v0.5.0` returns `sha256:0909abf7…` for `Censio-0.5.0-win-x64.zip` | confirmed |
| 4 | The digest is set immediately after `gh release upload` | to verify: the first real run, `v1.0.0`, by the administrator after merge; the design fails closed (E3) | unverified |
| 5 | A release body saved by GitHub's web form has CRLF line ends | the `v0.5.0` body through the API holds 21 CR characters | confirmed |
| 6 | `.github/release.yml` has five categories and excludes `ignore-for-release` and `github_actions` | file read | confirmed |
| 7 | Dependabot's NuGet, SDK and Docker pull requests carry `dependencies`; Actions updates also carry `github_actions` | labels of #260 and #229; the exclusion comment in `.github/release.yml` | confirmed |
| 8 | `create-pr` gives a documentation-only pull request no label | `.claude/skills/create-pr/SKILL.md` lines 50–56 | confirmed |
| 9 | Since `v0.5.0` the contract version is still 3 and no file under `src/Censio.Server.Data/Migrations` has changed | `git show v0.5.0:src/Censio.Contracts/ContractReader.cs`; `git diff --stat v0.5.0 origin/main -- src/Censio.Server.Data`, at d46feba; the Dev checks again at head | confirmed |
| 10 | The user guide's headings `#### Recreate and update` and `#### Neu erstellen und aktualisieren` give the anchors `#recreate-and-update` and `#neu-erstellen-und-aktualisieren` | `docs/USER_GUIDE.md` lines 87 and 754 | confirmed |
| 11 | `gh release edit <tag> --notes-file <file>` replaces only the body | to verify: the Dev reads `gh release edit --help` (gh 2.89.0 here), step 6 | unverified |
| 12 | The session has no running Docker daemon, so `release-check-test.sh` cannot run in full here | `docker info` fails | confirmed |
| 13 | Outputs of jobs that succeeded stay available to a *Re-run failed jobs* | `promote` already relies on this for `DIGEST` (record 0012); not measured on its own | confirmed |
| 14 | GitHub's release-page labels *Draft a new release*, *Set as a pre-release*, *Generate release notes* | to verify: the Product Manager, before step 9 (spec N4) | unverified |

## Tests per criterion

This change has no production or test code (`COVERAGE_PATHSPECS`: `src/*.cs`, `src/*.razor`). The Dev writes the cases
in `.github/scripts/release-check-test.sh`; CI job `release-check` runs them.

| AC | Test(s) | Test file |
| -- | ------- | --------- |
| AC1 | CI: cases `AC1 notes empty body`, `AC1 notes admin text`, `AC1 notes CRLF`, `AC1 notes same heading`, `AC1 zip-digest match` | `.github/scripts/release-check-test.sh` |
| AC2 | CI: cases `AC2 no asset`, `AC2 no digest` (null, empty, missing key), `AC2 digest form`, `AC2 mismatch`, `AC2 unreadable json`, `AC2 notes form` (version, repository, zip-digest, digest), `AC2 notes asset changed`, `AC2 broken block` (begin only, end only, two blocks) | `.github/scripts/release-check-test.sh` |
| AC3 | CI: case `AC3 notes replace` (block in the middle, administrator text after it) | `.github/scripts/release-check-test.sh` |
| AC4 | check: Reviewer reads `.github/release.yml` | — |
| AC5 | CI: the upgrading lines in the expected output of `AC1 notes empty body`; the Reviewer reads the "Updating from 0.5.0" entry in English and German | `.github/scripts/release-check-test.sh` |
| AC6 | check: Reviewer reads `README.md`, `docs/USER_GUIDE.md`, `docs/CONTRIBUTING.md`; the Product Manager confirms the GitHub labels before step 9 | — |

## Verification without tests

Steps 4 (*Skeleton*), 5 (*Tests first*) and the *Coverage gate* are not applicable: the change touches only a workflow,
a shell script, `.github/release.yml` and documentation.

- AC1: CI: job `release-check` (`release-check-test.sh`) on the draft pull request, the cases of its row. The new cases
  run before any Docker step; where Docker is missing the Dev runs the script up to its first Docker step and quotes the
  cases that passed. *Analyzer gate* `--lint-only` (shellcheck, actionlint) on the changed script and workflow.
- AC2: CI: as AC1, the cases of its row.
- AC3: CI: as AC1, the case of its row.
- AC4: check: Reviewer, `.github/release.yml` against spec S4.
- AC5: CI: as AC1 (the block's upgrading lines); the Reviewer reads the "Updating from 0.5.0" entry in both languages.
- AC6: check: Reviewer, the documents against the spec; the Product Manager confirms the labels of fact 14 before
  step 9.

After merge, the `v1.0.0` run is the first real run (spec, *Out of scope*): the administrator checks the block, the
categories and the promotion; a failure leaves the release a pre-release (E1).

## Approach

**Script.** Two new commands in `.github/scripts/release-check.sh`. Both use `python3 -I`, read only files, call no
network, and report errors the existing way (`error`, `::error::`, exit 1).

- `zip-digest <release-json> <zip>`
  - It looks up the asset whose `name` is the ZIP's base name in the release JSON (the API's object). It checks
    that the asset's `digest` exists and has the `sha256:` form, computes the file's SHA-256, compares the two and
    prints `sha256:<hex>`.
  - Error texts, in this order:
    - `The release JSON could not be read.`
    - `The release has no asset <name>.`
    - `GitHub records no digest for <name>.` (missing key, `null` or empty)
    - `GitHub's digest of <name> is not of the expected form.`
    - `<name> has SHA-256 sha256:<computed>, but GitHub records <recorded>.` (both values form-checked first)
- `notes <release-json> <repository> <image-repo> <version> <zip-digest> <image-digest> <out-file>`
  - It checks every value's form, then requires that the JSON's asset digest for `Censio-<version>-win-x64.zip`
    still equals `<zip-digest>`. If not: `GitHub records <recorded> for <name>, expected <zip-digest>.`
  - It takes the `body` (`null` counts as empty) and removes the one block from its begin mark line to its end mark
    line. A mark line is matched as the whole line once a trailing `\r` is removed.
  - A begin mark without an end mark, an end mark without a begin mark, or more than one block fails with
    `The release text holds a broken Censio block: keep one pair of the lines <!-- censio-release:begin --> and <!-- censio-release:end -->, or none.`
  - It removes trailing whitespace from the end of what remains. If the remaining text is not empty, it appends one
    empty line, then the new block. It writes the file as UTF-8. The block's line ends are CRLF if the body holds a
    CR, otherwise LF. Every byte of the remaining text is otherwise unchanged.
  - Nothing is written on any error.
  - `form` gets a third kind, `repository` (`^[A-Za-z0-9-]+/[A-Za-z0-9._-]+$`); `<zip-digest>` uses the existing
    `digest` kind.

**Block layout** (fixed, English like everything written to GitHub; `<hex>` is the 64 lowercase hex digits, `<v>`
the version):

~~~~text
<!-- censio-release:begin -->
## Downloads and upgrading

- Companion: `Censio-<v>-win-x64.zip`, SHA-256 `<zip hex>`
- Server image: `networlddev/censio:<v>`, digest `sha256:<image hex>`

```text
docker pull networlddev/censio@sha256:<image hex>
```

### Upgrading

- Update the Companion and the server to this release together.
- Going back to an older image on the same volume is not supported.
- What to do from your version: [Recreate and update](https://github.com/<repository>/blob/v<v>/docs/USER_GUIDE.md#recreate-and-update) ([Deutsch](https://github.com/<repository>/blob/v<v>/docs/USER_GUIDE.md#neu-erstellen-und-aktualisieren))
<!-- censio-release:end -->
~~~~

**Workflow** (`.github/workflows/release.yml`):

- **`companion-publish`.** After `Attach the ZIP` comes the step `Check the attached ZIP`.
  - It runs `gh api "repos/${GH_REPO}/releases/tags/${TAG}" > "$RUNNER_TEMP/release.json"`, then `zip-digest`.
  - It form-checks the result again and sets it as the job output `zip-digest`. The `TAG` and `GH_*` env are those
    of the upload step.
- **New job `notes`.**
  - Setup: `needs: [check, companion-publish, image-publish]`, `permissions: contents: write`, no `environment`. It
    references no secret but `github.token`.
  - Env: `VERSION`, `DIGEST` (from `image-publish`) and `ZIP_DIGEST`.
  - Steps:
    - checkout of `github.sha` without credentials;
    - `form` checks of the three values;
    - `gh api … > "$RUNNER_TEMP/release.json"`;
    - `notes … "$GH_REPO" networlddev/censio …` into `"$RUNNER_TEMP/release-notes.md"`;
    - `gh release edit "$TAG" --notes-file "$RUNNER_TEMP/release-notes.md"`.
  - It runs no build and executes nothing from an artifact.
- **`promote`.** It `needs` `notes` as well, so `latest` and *Latest* move only after the block is written (AC2).
- **Header comment.** It names the new job.

**Categories** (`.github/release.yml`): insert `Documentation` (`documentation`) and `Dependencies` (`dependencies`)
between `Bug fixes` and `Other changes`. Update the header comment to match.

**Test cases** (`release-check-test.sh`, Dev). They go into a section after the `form` cases, before any build or
Docker step, and use JSON and body fixtures generated in `$work` by the script. Each case asserts the exit code and the
exact last line, or for `notes` the whole output file with `cmp`:

- `zip-digest`: the cases of the AC2 row, and a match on a small file whose SHA-256 the case computes with
  `sha256sum`.
- `notes`:
  - an empty or `null` body (block only, the full expected block of the layout above);
  - LF text;
  - CRLF text with a block (CRLF kept, block replaced);
  - a block in the middle with text after it (AC3: that text stays, one block at the end);
  - a `## Downloads and upgrading` heading outside the marks (kept);
  - the broken-block cases;
  - form errors for each value, including a value with a line break;
  - the asset digest changed;
  - the out-file absent after every error.

Early draft PR: yes

## Options considered

From record 0120 (where each is argued):

1. Separate job `notes` (chosen).
2. A step in `promote`, which holds the Docker Hub secrets.
3. Text from the event payload, which drops later edits on a re-run.
4. A checksum asset file (Product Manager: no).
5. Rely on GitHub's own asset digest.
6. Per-version or handwritten upgrading notes (Product Manager: no).

The categories follow the Product Manager's Q2. For *Documentation*, the alternative was dropping it (spec
*Challenge* 1).

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| CI | `.github/workflows/release.yml` | `companion-publish` output and step, job `notes`, `promote` needs it |
| CI | `.github/scripts/release-check.sh` | commands `zip-digest`, `notes`; `form` kind `repository`; usage comment |
| CI | `.github/scripts/release-check-test.sh` | new cases; header comment names feature 44 |
| Repo | `.github/release.yml` | two categories |

## Signatures (for the Dev's skeleton)

None: no .NET API. The two new script commands and the new form kind are described in *Approach*.

## Test files

`.github/scripts/release-check-test.sh` (Dev; outside the Tester's paths). Existing call sites: none change. The
existing `form` cases stay, and the `form` usage error text gains `repository`. Files no unit test can cover: the
workflow file itself (runs only on a real release: after merge, `v1.0.0`); no coverage exclusion, since it is not in
`COVERAGE_PATHSPECS`.

## Areas

- `docs/areas/companion.md (+40 words)` (*Platform*, 4659 words now): every release's text names the ZIP's SHA-256, equal to
  GitHub's asset digest.
- `docs/areas/server.md (+40 words)` (*Docker image*, 2269 words now): every release's text names the image digest and the
  pull-by-digest command; `<version>` and `latest` resolve to it after the promotion.

## Documentation updates

All by the Dev, once the cases pass:

- `docs/CONTRIBUTING.md`:
  - lines 184–190 and 327–329: the two new categories and their labels, and who sets `documentation` (the person
    who merges, until `create-pr` does; spec S4);
  - *Versioning and releases*:
    - administrator steps: *Generate release notes* as an explicit step; before drafting `v1.0.0`, label the
      documentation-only pull requests merged since `v0.5.0`; before publishing, check the user guide's
      "Updating from …" entry against `main`;
    - the job `notes` and its block;
    - the failures of E1–E5 (the release stays a pre-release);
    - re-run behavior: the block is replaced, text edited during the seconds of the job may be lost (record
      0120).
- `README.md`, English and German (*Getting Censio* / *Censio beziehen*, *Server (Docker)*, *Companion*):
  - the release text names the checksum and the digest;
  - for the ZIP, `(Get-FileHash .\Censio-<version>-win-x64.zip -Algorithm SHA256).Hash -eq '<SHA-256 from the release text>'`,
    which prints `True` (`-eq` ignores case);
  - for the image, `docker image inspect --format '{{index .RepoDigests 0}}' networlddev/censio:<version>`, which
    shows `networlddev/censio@sha256:…`;
  - each marked "Not yet tried" (record 0039).
- `docs/USER_GUIDE.md`, English and German:
  - the same two checks under *Pull* / *Image laden* and *Companion*;
  - an "Updating from 0.5.0" / "Aktualisieren von 0.5.0" entry under *Recreate and update* / *Neu erstellen und
    aktualisieren*: the volume keeps everything; whether the database is opened or updated, and whether a Companion
    of 0.5.0 still connects, as the code at head says (fact 9); "Not yet tried".
- `docs/ARCHITECTURE.md` lines 114–117: the run writes the checksum, the digest and the upgrading part into the release
  text before it promotes (record 0120).
- `docs/areas/companion.md`, `docs/areas/server.md`: as *Areas*, each linking record 0120.
- `SECURITY.md` and `.squad/project.md`: no change; their release-publishing scope already names `release.yml`.

## Architecture check

Record 0012's guarantees hold:

- No build code runs in a job with a write credential: `notes` runs only the checked-out script and `gh`.
- The Docker Hub secrets stay in `image-publish` and `promote`.
- `latest` moves only after every check. `notes` is one more check before it.
- Values between jobs are form-checked in each receiving job.

## Security considerations

- [x] Limits: no new limit on parsed input. The release JSON comes from GitHub's API and is read whole. The body size
  is GitHub's own limit; an edit over it fails (E1).
- [x] Exceptions: Python errors while reading the JSON become `The release JSON could not be read.` A failing `gh`
  call fails its step with gh's own message (E1). No raw exception text reaches the release text.
- The administrator's text is data. It is never interpolated into a shell command (file in, file out), and the values
  written into the block are only form-checked versions, digests and the repository name. A writer who edits the
  release text can break the block (E4: the run fails closed), not inject into the block.
- `GH_TOKEN` (`contents: write`) is held by `notes` as by `companion-publish`: an unreviewed workflow cannot reach it,
  and the job runs the tag's reviewed workflow (record 0012).

## Decision records

- `docs/decisions/0120-release-text-gets-checksum-digest-and-upgrading-from-a-secret-free-job.md` (Proposed; amends
  0012 without editing it).

## Out of scope / follow-ups

- Publishing `v1.0.0` (administrator, after merge and #45).
- A `squad-upstream` issue for the orchestrator:
  - title: "create-pr: label documentation-only pull requests `documentation`"
  - body: the release notes of this repository gain a *Documentation* category (feature #44), and `create-pr` sets
    no label on a documentation-only pull request, so it lands under *Other changes*; the label rule should set
    `documentation` for a pull request that changes only documentation.

## Challenge notes

Devil's Advocate, mode plan: feature 44 (specs/feature-44-release-workflow/)

The plan holds up. I checked its facts against the code and found nothing refuted:
- Fact 1 and fact 2: `/home/user/Censio/.github/workflows/release.yml` lines 163, 197–199, 213 and 256.
- Fact 6: `/home/user/Censio/.github/release.yml` lines 9–29.
- Fact 3: the REST API returns `sha256:0909abf7…` for `Censio-0.5.0-win-x64.zip`.
- Fact 9: since `v0.5.0`, `git diff --stat v0.5.0 origin/main` shows no migration change, and the only changes in `Censio.Contracts` are collection-expression rewrites in `CatalogDocumentWriter.cs` and `ContractRules.cs`.
- Fact 10: the anchors are at `docs/USER_GUIDE.md` lines 87 and 754.
- The new cases can run before any Docker step: in `release-check-test.sh` the pure cases (lines 150–240) come before the first build or Docker step, and `cleanup` tolerates a missing Docker.

Fact 11 (`gh release edit --notes-file` changes only the body) is still unverified. The guard denied me `gh release edit --help`, so the Dev's check in step 6 stands.

All four objections are minor. Each is an instruction the Dev can follow without a plan change.

1. **minor: the asset digest may not be set yet when `Check the attached ZIP` reads it (fact 4, unverified).** Why it matters: the step runs right after `gh release upload` (`release.yml:151`) and fails closed. A *Re-run failed jobs* re-uploads with `--clobber` and hits the same race. GitHub runs the workflow of the tagged commit (`docs/CONTRIBUTING.md`, *Limits and rules*), so if the delay happens every time, `v1.0.0` can only be finished by deleting and re-creating the tag after a fix.
   - Instruction (Dev, `release.yml` step `Check the attached ZIP`): when the only failure is "GitHub records no digest", re-read the release JSON a few times with a short sleep (for example 5 × 5 s) before failing.
   - A digest that is present but differs from the file still fails at once.
   - Record 0120 *Consequences* says the read is retried.

2. **minor: the fixed upgrading part links only to the Docker section *Recreate and update* (`docs/USER_GUIDE.md:87`).** Why it matters: the block also tells Companion users to update. A Companion-only user (local mode, no Docker) finds no Companion guidance there, and `USER_GUIDE.md:203` shows that starting a new version from another folder leaves the *Start with Windows* entry pointing to the old exe.
   - Instruction (Dev, the "Updating from 0.5.0" / "Aktualisieren von 0.5.0" entry, English and German): also say what a Companion update keeps under `%LOCALAPPDATA%\Censio`:
     - `settings.json` and `profiles.json`;
     - the `Buffer` folder;
     - the local-mode database in `Server`, which the hosted server opens or updates like the image does.
   - Also tell the user to extract the new ZIP into the same folder, so *Start with Windows* keeps pointing to it. Mark these lines "Not yet tried".

3. **minor: E5 says a tag that is not the highest is refused in `check` and its text is never touched. That is not true for *Re-run failed jobs*.** Why it matters: `check` is not re-run in that case, and `docs/CONTRIBUTING.md` (*Who can do what*) states that a re-run of only `image-publish` or `companion-publish` goes on and "stops at `promote` unless the tag is the highest". The `notes` job (`needs: [check, companion-publish, image-publish]`, no `newest` check) then rewrites the block of that older release. Doing so is harmless, because the values are that run's checked ones.
   - Instruction (Dev): in that CONTRIBUTING bullet, state that such a re-run also rewrites the release's Censio block before `promote` refuses.
   - Do not add a claim that the text stays untouched.

4. **minor: the plan does not mention `notify-website.yml`, a sibling path in the same security area.** Why it matters: it dispatches the website rebuild on `release: published` (`/home/user/Censio/.github/workflows/notify-website.yml:7-9, 27-32`). That is before `notes` writes the block, and before the ZIP and image exist. If the website shows the release text, it shows it without the checksum, digest and upgrading part until its next rebuild.
   - Instruction (Dev, `docs/CONTRIBUTING.md` *Versioning and releases*, where the job `notes` is described): add one sentence saying that the website rebuild of `notify-website.yml` starts at publication, before the run writes the block.
   - Workflow unchanged.

## Security notes

I've reviewed the plan for the Release publishing area. It passes, with two non-blocking findings and one measurement.

Files reviewed:
- /home/user/Censio/specs/feature-44-release-workflow/spec.md
- /home/user/Censio/specs/feature-44-release-workflow/plan.md
- /home/user/Censio/docs/decisions/0120-release-text-gets-checksum-digest-and-upgrading-from-a-secret-free-job.md

These were checked against /home/user/Censio/.github/workflows/release.yml, /home/user/Censio/.github/scripts/release-check.sh, record 0012 and .squad/project.md (*Security areas*, Release publishing).

### Tier and areas
- **Tier `security` is right.** The plan adds a job with `contents: write` and changes what the jobs holding write credentials read and write. That is "trust of the build and release" in the `security` row of *Tiers*.
- **Areas touched are listed completely.** They are Release publishing, `release.yml` and `release-check.sh`. `.github/release.yml` (the note categories) and the documentation are not security areas.

### Architecture check
Record 0012's guarantees hold:
- **New `notes` job has no secrets:**
  - It has no `environment`, so it cannot reach the Docker Hub secrets.
  - It holds the same `github.token` as `companion-publish`.
  - It checks out `github.sha` without credentials and runs only the tag's reviewed script and `gh`.
  - It executes no build output.
- **Admin text stays data.** The release body goes file in, file out and is never put into a shell command.
- **Every value written into the block is form-checked or fixed in the workflow:**
  - the version and the two digests;
  - `github.repository`;
  - the image repository, which is a literal.
- **Upload to promote is re-checked.** `zip-digest` binds the checksum in the text to the asset GitHub serves. `notes` checks the asset digest again right before the write. `promote` waits for `notes`, so `latest` moves only after the block is written.
- **Outputs passed between jobs are form-checked before they reach `$GITHUB_OUTPUT`.** That rules out output injection.
- **Unverified facts fail closed.** If fact 4 (asset digest present right after upload) or fact 13 (outputs kept on a re-run) is wrong, the run stops at a missing or malformed value and the release stays a pre-release. Neither blocks approval.

### Measurement: fact 11 (`gh release edit --notes-file` changes only the body)
E1 ("the release stays a pre-release") depends on this. I couldn't run `gh release edit --help`: the squad hook denies every `gh release edit` call to members. So I read gh's own source for the installed version.

Command:
```
gh --version   ->  gh version 2.89.0 (2026-03-26)
curl -sS -o edit.go https://raw.githubusercontent.com/cli/cli/v2.89.0/pkg/cmd/release/edit/edit.go
```

What the source shows:
- **Lines 60–66:** `--notes-file` only sets `opts.Body` from the file's bytes.
- **Lines 76–79:** `--draft`, `--prerelease` and `--latest` are optional flags (`NilBoolFlag`). Lines 147–169 add `draft`, `prerelease` and `make_latest` to the request only when those flags are given.
- **Lines 110–113:** the one other field sent is `tag_name`, set to the release's current tag ("If we don't provide any tag name, the API will remove the current tag").

So the `notes` edit sends only `body` and the unchanged `tag_name`, and the release stays a pre-release. Fact 11 can be marked confirmed with this evidence (source at /tmp/claude-0/-home-user-Censio/929676f3-ffc6-5889-9a75-48822422e642/scratchpad/gh/edit.go). The Dev's step 6 check is then no longer needed.

### Findings

**[NON-BLOCKING] 1. Form checks done in Python let a trailing newline through** (plan, *Approach*: "Both use `python3 -I`", "It checks every value's form", "`<recorded>` … form-checked first"; *Test cases*: "including a value with a line break").

The plan doesn't say whether `zip-digest` and `notes` form-check in bash or in Python. Python's `$` also matches just before a final `\n`; bash `=~` does not. I ran:
```
python3 -I -c '... re.match(r"^sha256:[0-9a-f]{64}$", v + "\n") ...'
  match trailing LF: True
  search trailing LF: True
  fullmatch trailing LF: False
  version match trailing LF: True
  repo match trailing LF: True
bash .github/scripts/release-check.sh form digest x "$v"$'\n'
  ::error::The value x passed from an earlier job is not of the expected form.
  bash exit: 1
```
- **Why it matters:** a `notes` argument checked this way could write a line break into the block. Today every value is checked again in bash or comes from the workflow, so no exploit path exists.
- **Risk to the tests:** a case "with a line break" that puts the newline in the middle would pass even with the weak Python check.
- **Smallest fix:** in *Approach*, state that both commands check forms through the existing bash `check_form`, or in Python with `re.fullmatch(..., flags=re.ASCII)`, never `^…$`. This covers `<image-repo>` too, with the `repository` kind. Add a case with only a trailing LF to *Test cases* ("form errors for each value").

Recommendation: fix now

**[NON-BLOCKING] 2. Near-miss marks are not detected, so a stale block can stay next to the new one** (plan, *Approach*: "A mark line is matched as the whole line once a trailing `\r` is removed"; spec E4, AC3).

I enumerated what the matcher consumes: the API body, a `str` from Python `json`, with LF or CRLF line ends (fact 5). These variants are not recognized as a mark:
- leading or trailing spaces, tabs or NBSP, e.g. from an editor;
- different case;
- different spacing inside the comment, e.g. `<!--censio-release:begin-->`;
- a BOM or zero-width character at the start of the body;
- a mark inside a blockquote or list (`> <!-- censio-release:begin -->`);
- a bare `\r` line end;
- line splitting with Python `splitlines()`, which also breaks on `\x0b \x0c \x1c-\x1e \x85 U+2028 U+2029`. That breaks the promise that "every byte of the remaining text is otherwise unchanged".

An exact mark inside a fenced code block, by contrast, is counted as a mark. That fails closed or removes the administrator's example.

What happens with an unrecognized mark: the old block counts as administrator text and a second block is appended. A *Re-run all jobs* rebuilds and re-attaches the ZIP with `--clobber`. So the text could show a stale SHA-256 above the current one. AC3 ("exactly one section") then fails silently instead of failing the run as E4 intends.

Smallest fix, in *Approach*:
- Split the body only on `\n` and join it back byte-exact.
- Treat any line that contains `censio-release:` but is not exactly a mark (after removing a trailing `\r`) as a broken block, with the existing error.
- In *Test cases*, add `AC2 broken block (mark with trailing space)` and `AC2 broken block (mark in a blockquote)`, each expecting that error and no out-file.

Recommendation: fix now
