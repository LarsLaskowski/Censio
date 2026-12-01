# Spec: Finalise the release workflow and release notes

Source: Issue #44
Status: Draft

## Problem

Whoever downloads a release today (the Companion ZIP, the image `networlddev/censio:<version>`) finds in its text only
the notes GitHub generated: no checksum of the ZIP, no digest of the image, so nobody can tell that what they got is
what the workflow checked, and nothing about upgrading (that is only in the user guide, *Recreate and update*).
Release `v1.0.0` is the first meant for general use, so its text has to carry these.

What exists today (checked against `main` at d46feba and the published releases):

- Categories: `.github/release.yml` already has five (used by `v0.1.0` to `v0.5.0`); documentation and Dependabot
  NuGet pull requests land in *Other changes*.
- The workflow (`.github/workflows/release.yml`, record 0012) never writes the release text; its job `image-publish`
  already outputs the pushed digest, checked by `release-check.sh form digest`, which `promote` uses to move `latest`.
- GitHub itself records a SHA-256 digest per release asset (the API's `assets[].digest`, set for
  `Censio-0.5.0-win-x64.zip`); whether and where the release page shows it is unverified (a page the session cannot open).

## Scenarios

- S1: Given the administrator published a release `vX.Y.Z` as a pre-release with generated notes
  (`docs/CONTRIBUTING.md`, *Versioning and releases*), when the run has attached the ZIP and pushed the image, then
  before the release becomes the latest full release its text ends with a section the workflow wrote that names
  `Censio-X.Y.Z-win-x64.zip` with its SHA-256, and `networlddev/censio:X.Y.Z` with its digest `sha256:…` and the
  `docker pull networlddev/censio@sha256:…` command; the administrator's text above it is unchanged.
- S2: Given a player downloaded the ZIP, when they compute its SHA-256 on Windows as the README and the user guide
  show, then the value equals the one in the release text.
- S3: Given an operator pulled `networlddev/censio:X.Y.Z` (or `latest` right after the release), when they show the
  image's digest as the user guide shows, then it equals the one in the release text, and a pull by that digest
  fetches the same image.
- S4: Given a reader opens the release, then the merged pull requests appear under *Breaking changes*, *Features*,
  *Security fixes*, *Bug fixes*, *Documentation* (label `documentation`), *Dependencies* (label `dependencies`) and
  *Other changes*, in that order, each in the first category whose label it carries (Q2); none labelled
  `ignore-for-release` or `github_actions` appears.
- S5: Given an operator of the previous release reads the release text, then the section the workflow wrote has a fixed
  upgrading part (Q1): update the Companion and the server to the same release together, going back to an older image
  on the same volume is not supported, and a link to the user guide's *Recreate and update* section at the release's
  tag, where the "Updating from …" entry for the previous version stands in English and German. The administrator may
  add version-specific notes by hand above the section.
- S6: Given a run of the release is re-run (all jobs, or only the failed ones within the 7 days), when it writes the
  section again, then the release text holds the section once, with the values of that run.

## Errors and edge cases

- E1: Writing the release text fails (GitHub API error, release deleted meanwhile): the run fails with an error that
  names the step, the release stays a pre-release, and Docker Hub `latest` and GitHub's *Latest* stay where they were
  (as for every failed job today, `docs/CONTRIBUTING.md`).
- E2: A checksum or digest passed between jobs is not of the form `sha256:` and 64 lowercase hex digits: the run
  refuses it before it writes anything (the existing `form digest` check), as in E1.
- E3: The SHA-256 the workflow computed for the ZIP differs from the digest GitHub records for the attached asset:
  the run fails before promotion as in E1, so the text never shows a checksum of another file.
- E4: The administrator's own text contains a heading of the same name as the workflow's section: only the block the
  workflow marked as its own is replaced; the administrator's text is never edited.
- E5: A release published as a full release (today's warning) gets the section all the same; a tag that is not the
  highest is refused in `check` as today and its text is not touched.

## Non-functional requirements

- N1: Security area *Release publishing* (`.squad/project.md`): the release text is written only by a job that runs
  no build code, with the existing `contents: write` token; no new secret, no new third-party action; every value
  written into the text comes from a form-checked job output or from the event, never from build output unchecked
  (record 0012).
- N3: No host matrix is promised for the checks (Q4): the README and the user guide show one way to compute the
  ZIP's SHA-256 on Windows and one way to show an image's digest with Docker, for whoever downloads the release, within
  the platforms the README already names (Windows 10 22H2 or 11 x64, Docker 23 or later).
- N4: Third-party pages (Q5): `docs/CONTRIBUTING.md` keeps naming GitHub's release page by its exact labels (*Draft a
  new release*, *Set as a pre-release*, *Generate release notes*); the Product Manager confirms them on the page before
  step 9 (*Pages the session cannot open*). The README and the user guide name Docker Hub only by the image name.
- N5: `README.md` and `docs/USER_GUIDE.md` describe checking the checksum and the digest and where the upgrade notes
  are, English first, then German, in one file each (issue #44, *Documentation*); a step nobody has run stays marked
  "Not yet tried" (record 0039).
- N6: The workflow runs for real only after it is merged (`docs/CONTRIBUTING.md`); its new refusals are tested offline
  like the existing ones (`release-check-test.sh`, every pull request).

## Acceptance criteria

- AC1: A release run writes, before the promotion, a section at the end of the release text with the ZIP name and the
  SHA-256 of the attached asset and the image `networlddev/censio:<version>` with its pushed digest and the
  pull-by-digest command; the administrator's text is unchanged (S1, S2, S3, E4, E5, N1).
- AC2: A failed write, a malformed value or a ZIP checksum that differs from GitHub's asset digest fails the run before
  the promotion, with an error naming the cause; the release stays a pre-release and `latest` does not move (E1, E2,
  E3, E5).
- AC3: A re-run leaves exactly one such section, with the values of that run (S6).
- AC4: `.github/release.yml` sorts the notes into the seven categories of S4 in that order, keeping its exclusions
  (S4).
- AC5: The workflow's section holds the fixed upgrading part of S5 with the link to *Recreate and update* at the
  release's tag, and the user guide has an "Updating from 0.5.0" entry in English and German (S5).
- AC6: `README.md` and `docs/USER_GUIDE.md` (English, then German) show how to check the ZIP's SHA-256 and the image's
  digest against the release text and where the upgrade notes are; `docs/CONTRIBUTING.md` (*Versioning and releases*)
  states what the run now writes and the administrator's steps (S2, S3, N3, N4, N5).

## Out of scope

- Publishing `v1.0.0` itself (the issue's criterion): the administrator publishes it after this change and #45 are
  merged; that run is the first real run of the new steps (N6), with no interim release before it (Q6). Recording the published release in the README's
  *Status* is the documentation change after it, as for the earlier releases.
- A checksum file as a release asset (Q3): the SHA-256 is in the release text only.
- Signing the ZIP or the image, attestations, SBOMs (record 0012: one manifest without attestation; record 0027:
  unsigned).
- Changing the release text of `v0.1.0` to `v0.5.0`.

## Open questions

- Q1: Where do the upgrade notes come from? Answered: the Product Manager — a fixed upgrading part the workflow writes,
  linking to the user guide's *Recreate and update* at the tag (S5, AC5).
- Q2: Which categories? Answered: the Product Manager — the five of today plus *Documentation* and *Dependencies* (S4,
  AC4).
- Q3: Checksum file as an asset as well, or only in the text? Answered: the Product Manager — only in the release text.
- Q4: Which host does a tester check on? Answered: the Product Manager — there are no testers; no host matrix is
  promised (N3).
- Q5: How far may the documentation rest on GitHub's release page and Docker Hub? Answered: the Product Manager — exact
  labels; the Product Manager confirms them before step 9 (N4).
- Q6: A release before `v1.0.0` to run the new steps for real first? Answered: the Product Manager — no, `v1.0.0` is the
  first real run (*Out of scope*).

## Area documents

- `docs/areas/server.md` (*Docker image*): every release's text names the image's digest; `<version>` and `latest`
  resolve to that digest after the promotion.
- `docs/areas/companion.md` (*Platform*): every release's text names the SHA-256 of the ZIP, equal to the asset
  GitHub serves.
- The release process is no area: its steps stay in `docs/CONTRIBUTING.md` (*Versioning and releases*).
