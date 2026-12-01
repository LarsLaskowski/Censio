# 0120: The release text gets the ZIP's checksum, the image digest and upgrading notes from a job without Docker Hub secrets, before the promotion

- **Status:** Proposed
- **Date:** 2026-12-01
- **Area:** —
- **Source:** Issue #44
- **Supersedes:** 0012 (amends it only by adding the job `notes` before `promote`; 0012 stays unedited)

## Context

Up to `v0.5.0` a release's text was only the notes GitHub generated when the administrator drafted it. It named no
checksum of the ZIP, no image digest and nothing about upgrading. The job `image-publish` already outputs the pushed
digest, which it has checked. GitHub records a SHA-256 digest for each release asset (API `assets[].digest`). Record
0012 keeps build code away from every job that holds a write credential, and keeps the Docker Hub secrets to
`image-publish` and `promote`. The text the administrator writes, and edits after a run, has to survive a re-run,
which replays the original event payload.

## Options considered

1. **A job `notes` (`contents: write`, no environment, no build code) between the publish jobs and `promote`.** It
   reads the release's current text through the API and replaces only its own marked block. `companion-publish`
   checks the attached ZIP's SHA-256 against GitHub's asset digest and passes it on. One more job; the Docker Hub
   secrets stay out of the job that handles the administrator's text.
2. **A step in `promote`.** No new job, but the administrator's text would then be handled in a job that holds the
   Docker Hub secrets. Rejected.
3. **Build the text from `github.event.release.body`.** No API read, but a re-run writes back the text as it was at
   publication and drops notes added since. Rejected.
4. **A checksum file as an asset.** Rejected by the Product Manager: the checksum goes in the release text only.
5. **Rely on GitHub's own asset digest on the release page.** No change at all, but it is not in the text, and the page
   was never confirmed to show it. Rejected.
6. **Upgrading notes as a per-version file, or written by hand each time.** Rejected by the Product Manager for a fixed
   part that links to the user guide's *Recreate and update* at the tag.

## Decision

Option 1. A release run writes one marked block at the end of the release text before `promote`. The block holds the
ZIP's SHA-256, the image digest and a fixed upgrading part. Any failure, a malformed value, a checksum that differs
from GitHub's asset digest or a broken block stops the run before the promotion. What the block says is in
[`areas/companion.md`](../areas/companion.md) (*Platform*) and [`areas/server.md`](../areas/server.md)
(*Docker image*); the steps are in `docs/CONTRIBUTING.md` (*Versioning and releases*).

## Consequences

- An edit the administrator saves in the seconds between the job's read and its write is lost. A re-run of `notes`
  restores the block, not that edit.
- The block is rewritten by every run, so a hand edit inside the marks does not last.
- That GitHub sets the asset digest right after the upload is unmeasured. Until `v1.0.0` runs, a missing digest fails
  the run, and the release stays a pre-release that can be re-run.
- The categories *Documentation* and *Dependencies* only fill when pull requests carry those labels. Dependabot sets
  `dependencies`; whoever merges a pull request sets `documentation` until `create-pr` does.
