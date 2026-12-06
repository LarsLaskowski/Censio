# Plan: image-check.sh reads a log line before the logger wrote it

Source: Issue #269
Tier: standard — the CI check script gains a retry loop (control flow, so not `patch`), no security control changes.
Security areas touched: CI configuration (`.github/scripts/image-check.sh`, run by the `image` job of `.github/workflows/ci.yml`; the workflow itself is unchanged)

## Problem / root cause

`.github/scripts/image-check.sh` reads `docker logs` exactly once right after the effect a log line reports became
visible: AC2 log (`Now listening on:` after `/health` answered), I29-AC1 log (after `test -f /config/censio.db`),
F33-AC1 log (after `test -f /config/ingest-token`), I29-AC2 log and F33-AC2 log (after the reused container's
`/health` answered). The server runs with `WebApplication.CreateBuilder` defaults (`CensioServer.RunAsync`,
`src/Censio.Server/CensioServer.cs:29`), whose console logger writes from a background queue, so the file or the
listener can be observable before the line is in the container's stdout. A second cause of the same message: each
check is `docker logs … | grep -q` under `set -o pipefail`; `grep -q` exits at the first match and a `docker logs`
still writing then dies of SIGPIPE, so a found line fails the pipeline.

## Verified facts

| # | Claim | Evidence | Status |
| - | ----- | -------- | ------ |
| 1 | I29-AC1 failed with `line missing` on run 46306825079 and passed on its rerun | attempt 1, job 141483991936: `image-check: I29-AC1 log: log line 'The database '/config/censio.db' was created.' / line missing` 0.1 s after `== I29-AC1`; attempt 2, job 141485540825: success | confirmed |
| 2 | The cases AC2 log, I29-AC1, F33-AC1, I29-AC2, F33-AC2 read the log once right after the effect | `image-check.sh`, AC2 block, I29-AC1, F33-AC1, I29-AC2, F33-AC2 blocks | confirmed |
| 3 | The container's server logs through the default console provider (queued writer) | `CensioServer.RunAsync` uses `WebApplication.CreateBuilder(args)` without `ClearProviders` (that is only in local mode, line 178); `ConsoleLoggerProcessor` of Microsoft.Extensions.Logging.Console writes from a queue | confirmed |
| 4 | The script runs with `set -euo pipefail` | `image-check.sh` line 9 | confirmed |
| 5 | Under `pipefail`, `docker logs … \| grep -q` fails when grep exits at a match while `docker logs` still writes (SIGPIPE, status 141) | bash pipeline semantics; `grep -q` exits on the first match. Whether this or fact 3 caused run 46306825079 is not decidable from the log and not needed: the fix removes both | confirmed |
| 6 | I64-AC7d reads the log of an exited container whose host was disposed, so its log is complete | `RunAsync` returns 1 inside `await using var appDisposal`, which flushes the logger | confirmed |
| 7 | A reused container logs either the token-read or the token-generated line, never both | `IngestTokenSetup.cs`: `LogTokenRead` (line 204) on the path of an existing file, `LogTokenGenerated` (line 292) only on creation | confirmed |

## Acceptance criteria

- AC1: Each of the cases AC2 log, I29-AC1 log, F33-AC1 log, I29-AC2 log and F33-AC2 log (the line must be present)
  passes when its line reaches the container log within 10 s of the first read: the log is read up to 20 times, 0.5 s
  apart. When the line never appears, the case fails with its message unchanged (for example
  `image-check: I29-AC1 log: log line 'The database '/config/censio.db' was created.' / line missing`).
- AC2: No log check pipes `docker logs` into `grep`: the log is read whole into a variable and `grep` reads that, so a
  match is never turned into a failure by SIGPIPE under `pipefail`; a `docker logs` that fails (container gone) counts
  as no match and ends in the case's labelled failure, not in an unlabelled `set -e` exit.
- AC3: F33-AC2's check that `An ingest token was generated …` is absent reads a log captured after the read line was
  found.
- AC4: The changed script passes the *Analyzer gate* with `--lint-only` (shellcheck, `shelldre:S7679`, `S7688`) and
  `bash -n`.

## Tests per criterion

None: every criterion is verified under *Verification without tests*.

## Verification without tests

Steps 4 (*Skeleton*), 5 (*Tests first*) and the *Coverage gate* are not applicable: no production or test code.

- AC1: check: the Dev, step 6, runs `poll_log` in a scratch harness (scratchpad, not committed) that defines a
  `docker` function: (a) prints the line from its 3rd call on → returns 0 after about 1 s; (b) never prints it →
  returns 1 after about 10 s; and CI: the `image` job of the draft pull request is green.
- AC2: check: the Dev's harness, case (c) the stub prints 200 KiB of other lines before the line → returns 0; case
  (d) the stub exits 1 with no output → returns 1, the script does not abort; the Reviewer confirms no
  `docker logs … |` remains in the script.
- AC3: check: the Reviewer reads the F33-AC2 block order in the diff.
- AC4: check: *Analyzer gate* `--lint-only` and `bash -n .github/scripts/image-check.sh`, step 7.

## Approach

One helper next to `poll_http`, after `wait_http`, in the style of the script (positional parameters assigned to
locals first, `[[ ]]`, explicit `return`):

```bash
# Returns 1 when no line of the container's log matches the grep arguments within 20 tries 0.5 s apart. The log is
# read whole first: piped into grep -q, a match would end docker logs with SIGPIPE and fail the pipeline (pipefail).
poll_log()
{
    local name="$1"
    shift
    local log
    local try

    for ((try = 0; try < 20; try++)); do
        log="$(docker logs "$name" 2>&1 || true)"
        if grep -q "$@" <<< "$log"; then
            return 0
        fi
        sleep 0.5
    done
    return 1
}
```

Call sites (failure messages, case names and the regex of AC2 unchanged):

- AC2 log: `if ! poll_log "$main" -E 'Now listening on:.*8080'; then fail "AC2 log" … "$missing"; fi`.
- I29-AC1 log, F33-AC1 log on `"$main"`, I29-AC2 log on `"$reuse_container"`: `poll_log <container> -F -- "<text>"`.
- F33-AC2: first `poll_log "$reuse_container" -F -- "$read_text"` (fail as today), then
  `reuse_log="$(docker logs "$reuse_container" 2>&1)"` and the unchanged absence check on `reuse_log`.
- I64-AC7d and the AC13 log print stay as they are (fact 6; AC13 only prints).

The wait costs nothing on success; on a real failure each case takes 10 s longer. Fails closed: a missing line still
fails the case.

Early draft PR: no

## Options considered

- The issue's literal fix, polling `docker logs | grep -Fq`: lost, it keeps the SIGPIPE-under-`pipefail` hazard
  (fact 5) on every try.
- One fixed `sleep` before the log checks: lost, slower on every run and still a race.
- Make the server's logging synchronous or flush after the start lines: lost, a production change for a CI timing
  issue, and the console provider has no synchronous mode.

## Affected projects and types

| Project | Type / file | Change |
| ------- | ----------- | ------ |
| CI | `.github/scripts/image-check.sh` | `poll_log` added; five log checks use it |

## Signatures (for the Dev's skeleton)

None: a private shell function, described in *Approach*.

## Test files

None. Existing test code calling a changed signature: none. Files no unit test can cover: `.github/scripts/image-check.sh`,
a CI script verified as *Verification without tests* says.

## Areas

none (no change in behavior of the product).

## Documentation updates

none: `docs/CONTRIBUTING.md` (*Image check*) lists what the job checks, which does not change.

## Architecture check

No guarantee of `docs/ARCHITECTURE.md` or `.squad/project.md` is touched; the image check keeps every case and still
fails closed.

## Security considerations

- [x] no limits.
- [x] none.

## Decision records

- none: no decision beyond the obvious fix

## Out of scope / follow-ups

- Other scripts with `docker logs | grep -q` under `pipefail`: none found in `.github/scripts/` beyond this file.
