# Spec: Finalise the release workflow and release notes

Source: Issue #44
Status: Approved by Product Manager

## Problem

Whoever downloads a release today (the Companion ZIP, the image `networlddev/censio:<version>`) finds in its text only
the notes GitHub generated: no checksum of the ZIP, no digest of the image, so nobody can tell that what they got is
what the workflow checked, and nothing about upgrading (that is only in the user guide, *Recreate and update*).
Release `v1.0.0` is the first meant for general use, so its text has to carry these.

## Scenarios

- S1: Given the administrator published a release `vX.Y.Z` as a pre-release with generated notes
  (`docs/CONTRIBUTING.md`, *Versioning and releases*), when the run has attached the ZIP and pushed the image, then
  before the release becomes the latest full release its text ends with a section the workflow wrote that names
  `Censio-X.Y.Z-win-x64.zip` with its SHA-256 as 64 lowercase hex digits without prefix, and `networlddev/censio:X.Y.Z`
  with its digest `sha256:<64 hex digits>` and the `docker pull networlddev/censio@sha256:…` command; the
  administrator's text above it is unchanged.
- S2: Given a player downloaded the ZIP, when they compute its SHA-256 on Windows as the README and the user guide
  show (a comparison that ignores case, as Windows prints the hash in capitals), then it reports a match.
- S3: Given an operator pulled `networlddev/censio:X.Y.Z`, when they show its digest as the user guide shows, then it
  equals the one in the release text.
- S4: Given a reader opens the release, then the merged pull requests appear under *Breaking changes*, *Features*,
  *Security fixes*, *Bug fixes*, *Documentation* (label `documentation`), *Dependencies* (label `dependencies`) and
  *Other changes*, in that order, each in the first category whose label it carries (Q2); none labelled
  `ignore-for-release` or `github_actions` appears. A pull request that changes only documentation carries
  `documentation`: whoever merges it sets the label until `create-pr` does (*Out of scope*), and before drafting
  `v1.0.0` the administrator labels the documentation-only pull requests merged since `v0.5.0`.
- S5: Given an operator of the previous release reads the release text, then the section the workflow wrote has a fixed
  upgrading part (Q1): update the Companion and the server to the same release together, going back to an older image
  on the same volume is not supported, and a link to the user guide's *Recreate and update* section at the release's
  tag, where the "Updating from …" entry for the previous version stands in English and German. The administrator may
  add version-specific notes by hand above the section, also after a run wrote it.
- S6: Given a run of the release is re-run (all jobs, or only the failed ones within the 7 days), when it writes the
  section again, then the release text holds the section once, with the values of that run, and every text outside it
  is the release's text as GitHub holds it right before the write (notes the administrator added after the first run
  stay), not the text of the event that started the run.

## Errors and edge cases

- E1: Writing the release text fails: the run fails with an error naming the step, the release stays a pre-release,
  and `latest` and *Latest* stay where they were, as for every failed job today.
- E2: A checksum or digest passed between jobs is not of the form `sha256:` and 64 lowercase hex digits: the run
  refuses it before it writes anything (the existing `form digest` check), as in E1.
- E3: The SHA-256 the workflow computed for the ZIP differs from the digest GitHub records for the attached asset:
  the run fails before promotion as in E1, so the text never shows a checksum of another file. A missing or empty
  asset digest fails the same way, with an error naming it.
- E4: The administrator's text has a heading of the section's name: only the workflow's marked block is replaced. A
  text with a begin mark but no end mark (or the reverse), or with two blocks, fails the run as in E1, naming the marks.
- E5: A release published as a full release (today's warning) gets the section all the same; a tag that is not the
  highest is refused in `check` as today and its text is not touched.

## Non-functional requirements

- N1: Security area *Release publishing* (`.squad/project.md`): the release text is written only by a job that runs
  no build code, with the existing `contents: write` token; no new secret, no new third-party action; every value
  written into the section comes from a form-checked job output or the checked version, never from build output
  unchecked (record 0012); the rest of the text is the release's current text, read right before the write.
- N3: No host matrix is promised for the checks (Q4): the README and the user guide show one way to compute the
  ZIP's SHA-256 on Windows and one way to show an image's digest with Docker, for whoever downloads the release, within
  the platforms the README already names (Windows 10 22H2 or 11 x64, Docker 23 or later).
- N4: Third-party pages (Q5): `docs/CONTRIBUTING.md` names GitHub's release page by its exact labels (*Draft a
  new release*, *Release label* with its option *Pre-release*, *Generate release notes*); the Product Manager confirms them on the page before
  step 9 (*Pages the session cannot open*). The README and the user guide name Docker Hub only by the image name.
- N5: The documentation of AC6 is English first, then German, in one file each; a step nobody has run stays "Not yet
  tried" (record 0039).
- N6: The workflow runs for real only after merge; its new refusals are tested offline in `release-check-test.sh`.

## Acceptance criteria

- AC1: A release run writes, before the promotion, a section at the end of the release text with the ZIP name and the
  SHA-256 of the attached asset and the image `networlddev/censio:<version>` with its pushed digest and the
  pull-by-digest command, in the formats of S1; it reads the release's current text right before the write and
  replaces only its own marked block, so text outside it, including text that differs from the event's, is unchanged
  (S1, S2, S3, E4, E5, N1).
- AC2: A failed write, a malformed value or a ZIP checksum that differs from GitHub's asset digest fails the run before
  the promotion, with an error naming the cause; the release stays a pre-release and `latest` does not move (E1, E2,
  E3, E4, E5).
- AC3: A re-run leaves exactly one such section, with the values of that run, and keeps text the administrator added
  after the first run (S6).
- AC4: `.github/release.yml` sorts the notes into the seven categories of S4 in that order, keeping its exclusions;
  `docs/CONTRIBUTING.md` lists the two new labels wherever it lists the release-note labels inside its
  `<!-- project:… -->` blocks, states there that this list is complete, and who sets `documentation` (S4); the
  template's paragraph under *Submitting a pull request* is changed upstream.
- AC5: The workflow's section holds the fixed upgrading part of S5 with the link to *Recreate and update* at the
  release's tag, and the user guide has an "Updating from 0.5.0" entry in English and German, written against `main`
  at the change's head and marked "Not yet tried" (record 0039); the administrator's release steps include checking
  that entry against `main` before publishing (S5).
- AC6: `README.md` and `docs/USER_GUIDE.md` (English, then German) show how to check the ZIP's SHA-256 and the image's
  digest against the release text and where the upgrade notes are; `docs/CONTRIBUTING.md` (*Versioning and releases*)
  states what the run now writes and the administrator's steps, *Generate release notes* among them (S2, S3, N3, N4,
  N5).

## Out of scope

- Publishing `v1.0.0` itself (the issue's criterion): the administrator publishes it after this change and #45 are
  merged; that run is the first real run of the new steps (N6), with no interim release before it (Q6).
- A checksum file as a release asset (Q3): the SHA-256 is in the release text only.
- Signing the ZIP or the image, attestations, SBOMs (record 0012: one manifest without attestation; record 0027:
  unsigned).
- Changing the release text of `v0.1.0` to `v0.5.0`.
- `create-pr` setting `documentation` (a squad file): a `squad-upstream` issue.

## Open questions

All answered by the Product Manager:

- Q1: Upgrade notes? Answered: a fixed part the workflow writes, linking to *Recreate and update* (S5).
- Q2: Categories? Answered: today's five plus *Documentation* and *Dependencies* (S4).
- Q3: Checksum asset file? Answered: no, the release text only.
- Q4: Tester hosts? Answered: there are no testers; no host matrix (N3).
- Q5: Third-party pages? Answered: exact labels, confirmed by the Product Manager before step 9 (N4).
- Q6: An interim release first? Answered: no, `v1.0.0` is the first real run.

## Area documents

- `docs/areas/server.md` (*Docker image*): every release's text names the image's digest; `<version>` and `latest`
  resolve to that digest after the promotion.
- `docs/areas/companion.md` (*Platform*): every release's text names the SHA-256 of the ZIP, equal to the asset
  GitHub serves.

## Challenge

- 1 (major, *Documentation* stays empty): accepted, category kept (Q2). S4 names who labels (the merger until a
  `squad-upstream` issue changes `create-pr`; the administrator for pull requests since `v0.5.0`); AC4 adds the labels
  to `docs/CONTRIBUTING.md`.
- 2 (major, text taken from the event): accepted. S6, N1, AC1, AC3: the current text is read right before the write.
- 3 (minor, *Generate release notes*): accepted in N4 and AC6.
- 4 (minor, checksum format): accepted in S1 (formats) and S2 (case-insensitive comparison).
- 5 (minor, missing asset digest): accepted in E3.
- 6 (minor, "Updating from 0.5.0" may age before `v1.0.0`): accepted. AC5 marks it "Not yet tried" and adds checking it
  against `main` to the administrator's release steps.

## Amendments

| Criterion | Change | Reason | Step | Decided by |
| --------- | ------ | ------ | ---- | ---------- |
| AC4 | limited to the project blocks of `docs/CONTRIBUTING.md`, which state that their label list is complete; the template paragraph under *Submitting a pull request* is changed upstream (`squad-upstream` issue) | that paragraph is template text a product PR may not change (`scope-check.py`) | 8 (review round 1) | Product Manager |
| AC6 | via N4: the page's labels are *Draft a new release*, *Release label* / *Pre-release*, *Generate release notes* | the Product Manager's screenshot shows no *Set as a pre-release* checkbox | 9 | Product Manager |
